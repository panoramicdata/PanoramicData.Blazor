// The keystroke grammar of writing with flow: the JavaScript twin of PanoramicData.Screenplay's FlowGrammar, which runs
// the same conformance fixtures. A pure state machine over keys, the Fountain text, the caret, the cast and the
// abbreviation list, whose output is text changes. It touches no page: the editors in PDScreenplayStudio drive it.
import { characterKey } from "./flow-lines.js";
import { itemsAt, rank, structureItems } from "./flow-speakers.js";
import {
	DEFAULT_ABBREVIATIONS,
	find,
	get,
	normalize,
	withEntry,
} from "./flow-abbreviations.js";
import {
	BLOCK_PROMPT,
	key,
	at,
	insert,
	same,
	replace,
	erased,
	done,
	restore,
	begin,
	separate,
	title,
	announce,
	rest,
	step,
	contextOf,
} from "./flow-state.js";
import {
	nameAtCaret,
	textMode,
	directionMode,
	speakers,
	blockMode,
	cycleOrNarrow,
	typedMode,
	newCharacterMode,
	speechMode,
	wording,
	writeDirection,
} from "./flow-modes.js";

export { DEFAULT_ABBREVIATIONS, normalize, withEntry, structureItems };
export {
	key,
	parseKeys,
	changes,
	applyChanges,
	isBlockPosition,
	begin,
	BLOCK_PROMPT,
} from "./flow-state.js";

// ---- Who

function whoCandidates(s, entry) {
	return rank(s.reading.speakers, s.state.prefix, entry.whoFirst).filter(
		(candidate) => !s.state.chosen.includes(candidate.name),
	);
}

function currentWho(s, entry, index) {
	const candidates = whoCandidates(s, entry);
	if (candidates.length > 0) {
		return candidates[index % candidates.length].name;
	}

	return s.state.prefix.length > 0 ? characterKey(s.state.prefix) : null;
}

// Shows the characters chosen so far where the direction will go.
function showChosen(state, chosen) {
	const text = chosen.length === 0 ? "" : chosen.join(", ") + ", ";
	return done(
		state,
		{
			...state,
			text: replace(state, state.start, text, "Who").text,
			caret: state.start + text.length,
			chosen,
			prefix: "",
			cycle: 0,
		},
		true,
	);
}

function addWho(s, entry, index) {
	const pick = currentWho(s, entry, index);
	return pick === null
		? s.swallow()
		: showChosen(s.state, [...s.state.chosen, pick]);
}

function finishWho(s, entry) {
	const state = s.state;
	const pick =
		state.prefix.length > 0 || state.chosen.length === 0
			? currentWho(s, entry, state.cycle)
			: null;
	const names = pick === null ? state.chosen : [...state.chosen, pick];
	return writeDirection(state, s.context, entry, names, names.length === 0);
}

function whoBack(s) {
	const state = s.state;
	if (state.prefix.length > 0) {
		const after = erased(state);
		return done(
			state,
			{
				...state,
				text: after.text,
				caret: after.caret,
				prefix: state.prefix.slice(0, -1),
				cycle: 0,
			},
			false,
		);
	}

	if (state.chosen.length > 0) {
		return showChosen(state, state.chosen.slice(0, -1));
	}

	return state.before === null ? s.switchTo("Block") : restore(state);
}

function whoCharacter(s, entry) {
	if (s.isLetter) {
		return cycleOrNarrow(s, whoCandidates(s, entry).length);
	}

	if (s.is(",") || s.is("&") || s.is(" ")) {
		return addWho(s, entry, s.state.cycle);
	}

	return s.is("*")
		? writeDirection(s.state, s.context, entry, [], true)
		: s.swallow();
}

function chooseWho(s, entry) {
	const count = whoCandidates(s, entry).length;
	if (s.index === count) {
		return writeDirection(s.state, s.context, entry, [], true);
	}

	return s.index >= 0 && s.index < count
		? addWho(s, entry, s.index)
		: s.swallow();
}

const WHO = {
	Character: whoCharacter,
	Enter: finishWho,
	Tab: finishWho,
	Backspace: (s) => whoBack(s),
	Escape: (s) => s.switchTo("Text"),
};

function whoMode(s) {
	const entry = get(s.context.abbreviations, s.state.abbreviation ?? "");
	if (entry === null) {
		return s.switchTo("Text");
	}

	return (WHO[s.key.kind] ?? chooseWho)(s, entry);
}

// ---- The structure menu

function writeItem(state, item) {
	if (!item.reopens) {
		return done(
			state,
			{ ...insert(state, item.text, "Text"), before: state },
			true,
		);
	}

	const caret = state.caret + item.text.length + 2;
	const text = separate(
		state.text.slice(0, state.caret) +
			item.text +
			"\n\n" +
			state.text.slice(state.caret),
		caret,
	);
	const mode = structureItems(text, caret).length > 0 ? "Structure" : "Block";
	return done(state, { ...at(text, caret, mode), before: state }, true);
}

function structureCharacter(s, items, index) {
	if (s.is(" ")) {
		return writeItem(s.state, items[index]);
	}

	const item = items.find(
		(entry) => entry.letter.toUpperCase() === s.key.text.toUpperCase(),
	);
	return item
		? writeItem(s.state, item)
		: blockMode(step(same(s.state, "Block"), s.key, s.context));
}

const STRUCTURE = {
	Enter: (s, items, index) =>
		done(s.state, { ...s.state, menuIndex: (index + 1) % items.length }, true),
	Character: structureCharacter,
	Tab: (s, items, index) => writeItem(s.state, items[index]),
	Choose: (s, items) =>
		s.index >= 0 && s.index < items.length
			? writeItem(s.state, items[s.index])
			: s.swallow(),
};

function structureMode(s) {
	const items = itemsAt(s.reading.position);
	if (items.length === 0) {
		return s.switchTo("Block");
	}

	const handler = STRUCTURE[s.key.kind] ?? ((x) => x.switchTo("Block"));
	return handler(s, items, s.state.menuIndex % items.length);
}

// ---- Pressing keys

const MODES = {
	Text: textMode,
	Block: blockMode,
	Typed: typedMode,
	NewCharacter: newCharacterMode,
	Speech: speechMode,
	Direction: directionMode,
	Who: whoMode,
	Structure: structureMode,
};

// Applies one key, giving { state, changes, handled, addedCharacter }. handled is false when the changes are what an
// editor does anyway with the key, so a host may let its editor apply it.
export function press(state, input, context) {
	if (input.kind === "Undo") {
		return state.before === null
			? { state, changes: [], handled: false, addedCharacter: null }
			: restore(state);
	}

	if (input.kind === "Paste") {
		return done(
			state,
			begin(
				state.text.slice(0, state.caret) +
					input.text +
					state.text.slice(state.caret),
				state.caret + input.text.length,
			),
			false,
		);
	}

	return MODES[state.mode](step(state, input, contextOf(context)));
}

// ---- Suggestions

function newCharacterSuggestion(prefix, tab) {
	const option = `New character: ${characterKey(prefix)}`;
	return suggestion({
		options: [option],
		selected: 0,
		prompt: `Return: new character.${tab}`,
		announcement: option,
	});
}

function suggestion(values) {
	return {
		options: [],
		selected: -1,
		ghost: "",
		prompt: "",
		announcement: "",
		...values,
	};
}

function suggestText(s) {
	const found = nameAtCaret(s);
	return found === null
		? suggestion({})
		: suggestion({
				ghost: rest(
					found.match.name,
					s.state.text.slice(found.start, s.state.caret),
				),
				prompt: `Tab: ${found.match.name}.`,
			});
}

function suggestTyped(s) {
	const state = s.state;
	const entry = find(s.context.abbreviations, state.prefix);
	const tab = entry === null ? "" : ` Tab: ${entry.name}.`;
	const candidates = speakers(s);
	if (candidates.length === 0) {
		return newCharacterSuggestion(state.prefix, tab);
	}

	const index = state.cycle % candidates.length;
	const name = candidates[index].name;
	return suggestion({
		options: candidates.map((candidate) => candidate.name),
		selected: index,
		ghost: rest(name, state.prefix),
		prompt: `Space: ${name}.${tab}`,
		announcement: announce(title(name), index, candidates.length),
	});
}

function suggestWho(s) {
	const state = s.state;
	const entry = get(s.context.abbreviations, state.abbreviation ?? "");
	if (entry === null) {
		return suggestion({});
	}

	const candidates = whoCandidates(s, entry);
	const index = candidates.length === 0 ? -1 : state.cycle % candidates.length;
	const pick = currentWho(s, entry, state.cycle);
	const names = pick === null ? state.chosen : [...state.chosen, pick];
	return suggestion({
		options: [...candidates.map((candidate) => candidate.name), "Everyone"],
		selected: index,
		ghost: index < 0 ? "" : rest(candidates[index].name, state.prefix),
		prompt: wording(entry, s.context.convention, names, names.length === 0)
			.text,
		announcement:
			index < 0
				? ""
				: announce(title(candidates[index].name), index, candidates.length),
	});
}

function suggestStructure(s) {
	const items = itemsAt(s.reading.position);
	if (items.length === 0) {
		return suggestion({});
	}

	const index = s.state.menuIndex % items.length;
	return suggestion({
		options: items.map((item) => item.label),
		selected: index,
		prompt:
			"Return: next. Space or the item's letter: write it. Escape: close.",
		announcement: announce(items[index].label, index, items.length),
	});
}

const SUGGESTERS = {
	Text: suggestText,
	Block: () => suggestion({ prompt: BLOCK_PROMPT }),
	Typed: suggestTyped,
	NewCharacter: (s) => newCharacterSuggestion(s.state.prefix, ""),
	Speech: () => suggestion({ prompt: "Backspace: choose again." }),
	Direction: () => suggestion({ prompt: "Stage direction." }),
	Who: suggestWho,
	Structure: suggestStructure,
};

// What an editor shows for a state: { options, selected, ghost, prompt, announcement }.
export function suggest(state, context) {
	return SUGGESTERS[state.mode](
		step(state, key("Character"), contextOf(context)),
	);
}

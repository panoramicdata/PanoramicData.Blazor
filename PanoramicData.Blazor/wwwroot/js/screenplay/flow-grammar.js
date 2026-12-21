// The keystroke grammar of writing with flow: the JavaScript twin of PanoramicData.Screenplay's FlowGrammar, which runs
// the same conformance fixtures. A pure state machine over keys, the Fountain text, the caret, the cast and the
// abbreviation list, whose output is text changes. It touches no page: the editors in PDScreenplayStudio drive it.
import {
	characterKey,
	isLetter,
	isStructural,
	startsWithIgnoringCase,
} from "./flow-lines.js";
import { itemsAt, rank, read, structureItems } from "./flow-speakers.js";
import {
	DEFAULT_ABBREVIATIONS,
	find,
	get,
	normalize,
	withEntry,
	wordingFor,
} from "./flow-abbreviations.js";

export { DEFAULT_ABBREVIATIONS, normalize, withEntry, structureItems };

export const BLOCK_PROMPT =
	"Letter, then Space: speaker. Letter, then Tab: direction. Return: end of scene, act or interval.";

const NAMED_KEYS = new Set(["Enter", "Tab", "Backspace", "Escape", "Undo"]);

// ---- Keys

export const key = (kind, text = "") => ({ kind, text });

function namedKey(name) {
	const colon = name.indexOf(":");
	const head = colon < 0 ? name : name.slice(0, colon);
	const argument = colon < 0 ? "" : name.slice(colon + 1);
	if (NAMED_KEYS.has(head)) {
		return key(head);
	}

	return head === "Paste" || head === "Choose" ? key(head, argument) : null;
}

// Reads keys as the fixtures write them: each character is typed, except {Enter}, {Tab}, {Backspace}, {Escape}, {Undo},
// {Paste:text} and {Choose:n}.
export function parseKeys(keys) {
	const result = [];
	let index = 0;
	while (index < keys.length) {
		const close = keys[index] === "{" ? keys.indexOf("}", index) : -1;
		const named = close > index ? namedKey(keys.slice(index + 1, close)) : null;
		result.push(named ?? key("Character", keys[index]));
		index = named === null ? index + 1 : close + 1;
	}

	return result;
}

// ---- States and results

const at = (text, caret, mode) => ({
	text,
	caret,
	mode,
	start: 0,
	prefix: "",
	cycle: 0,
	abbreviation: null,
	chosen: [],
	menuIndex: 0,
	before: null,
});
const same = (state, mode) => at(state.text, state.caret, mode);
const insert = (state, text, mode) =>
	at(
		state.text.slice(0, state.caret) + text + state.text.slice(state.caret),
		state.caret + text.length,
		mode,
	);
const replace = (state, start, text, mode) =>
	at(
		state.text.slice(0, start) + text + state.text.slice(state.caret),
		start + text.length,
		mode,
	);
const erased = (state) =>
	state.caret === 0
		? same(state, "Text")
		: at(
				state.text.slice(0, state.caret - 1) + state.text.slice(state.caret),
				state.caret - 1,
				"Text",
			);

// The one change, found from the common start and end, that turns one text into the other.
export function changes(before, after) {
	if (before === after) {
		return [];
	}

	const shorter = Math.min(before.length, after.length);
	let prefix = 0;
	while (prefix < shorter && before[prefix] === after[prefix]) {
		prefix++;
	}

	let suffix = 0;
	while (
		suffix < shorter - prefix &&
		before[before.length - 1 - suffix] === after[after.length - 1 - suffix]
	) {
		suffix++;
	}

	return [
		{
			start: prefix,
			length: before.length - prefix - suffix,
			text: after.slice(prefix, after.length - suffix),
		},
	];
}

export function applyChanges(text, list) {
	return list.reduce(
		(current, change) =>
			current.slice(0, change.start) +
			change.text +
			current.slice(change.start + change.length),
		text,
	);
}

const done = (from, to, handled, added = null) => ({
	state: to,
	changes: changes(from.text, to.text),
	handled,
	addedCharacter: added,
});
const restore = (state) => done(state, state.before, true);

// Whether a caret is at a new block: on an empty line at the start, or after an empty line.
export function isBlockPosition(text, caret) {
	const lineStart = caret === 0 ? 0 : text.lastIndexOf("\n", caret - 1) + 1;
	const empty =
		lineStart === caret && (caret === text.length || text[caret] === "\n");
	return empty && (lineStart < 2 || text[lineStart - 2] === "\n");
}

// The state at a caret: a new block on an empty line after a blank one, otherwise writing.
export function begin(text, caret) {
	return at(text, caret, isBlockPosition(text, caret) ? "Block" : "Text");
}

// Keeps a blank line between a new block at the caret and any text after it.
function separate(text, caret) {
	let newlines = 0;
	while (
		newlines < 2 &&
		caret + newlines < text.length &&
		text[caret + newlines] === "\n"
	) {
		newlines++;
	}

	return newlines < 2 && caret + newlines < text.length
		? text.slice(0, caret) + "\n".repeat(2 - newlines) + text.slice(caret)
		: text;
}

function lineAt(text, caret) {
	const start = caret === 0 ? 0 : text.lastIndexOf("\n", caret - 1) + 1;
	const end = text.indexOf("\n", caret);
	return { start, end: end < 0 ? text.length : end };
}

const title = (name) =>
	name
		.split(" ")
		.map((word) =>
			word.length === 0
				? word
				: word[0].toUpperCase() + word.slice(1).toLowerCase(),
		)
		.join(" ");
const announce = (label, index, count) => `${label}, ${index + 1} of ${count}`;
const rest = (name, prefix) =>
	startsWithIgnoringCase(name, prefix) ? name.slice(prefix.length) : "";

// ---- One key being applied

function step(state, input, context) {
	let reading = null;
	const self = {
		state,
		key: input,
		context,
		get reading() {
			reading ??= read(state.text, state.caret, context.cast);
			return reading;
		},
		isLetter: input.kind === "Character" && isLetter(input.text[0]),
		index: /^-?\d+$/.test(input.text) ? Number(input.text) : -1,
		is: (character) => input.kind === "Character" && input.text === character,
		typing: (mode) => done(state, insert(state, input.text, mode), false),
		erase: () => {
			const after = erased(state);
			return done(
				state,
				{
					...after,
					mode: isBlockPosition(after.text, after.caret) ? "Block" : "Text",
				},
				false,
			);
		},
		ignore: () => ({
			state,
			changes: [],
			handled: false,
			addedCharacter: null,
		}),
		swallow: () => ({
			state,
			changes: [],
			handled: true,
			addedCharacter: null,
		}),
		switchTo: (mode) => done(state, same(state, mode), true),
	};
	return self;
}

function contextOf(context) {
	return {
		cast: context?.cast ?? [],
		abbreviations: context?.abbreviations ?? DEFAULT_ABBREVIATIONS,
		convention: context?.convention === "Classic" ? "Classic" : "Modern",
	};
}

// ---- Writing

function openBlock(state, text, caret, handled) {
	const separated = separate(text, caret);
	return done(
		state,
		at(separated, caret, "Block"),
		handled || separated.length !== text.length,
	);
}

function textReturn(state) {
	const { start, end } = lineAt(state.text, state.caret);
	const line = state.text.slice(start, end);
	if (line.length === 0) {
		return openBlock(
			state,
			state.text.slice(0, state.caret) + "\n" + state.text.slice(state.caret),
			state.caret + 1,
			false,
		);
	}

	const atEnd = state.caret === end;
	if (line === "~" && atEnd) {
		return openBlock(
			state,
			state.text.slice(0, start) + "\n" + state.text.slice(end),
			start + 1,
			true,
		);
	}

	if (line.startsWith("~")) {
		return done(state, insert(state, "\n~", "Text"), true);
	}

	return atEnd && isStructural(line.trim())
		? openBlock(
				state,
				state.text.slice(0, state.caret) +
					"\n\n" +
					state.text.slice(state.caret),
				state.caret + 2,
				true,
			)
		: done(state, insert(state, "\n", "Text"), false);
}

// The character whose name the word before the caret, two letters or more, starts.
function nameAtCaret(s) {
	const { text, caret } = s.state;
	let start = caret;
	while (start > 0 && isLetter(text[start - 1])) {
		start--;
	}

	if (caret - start < 2 || (caret < text.length && isLetter(text[caret]))) {
		return null;
	}

	const match = rank(
		s.reading.speakers,
		text.slice(start, caret),
		"RecentSpeaker",
	)[0];
	return match ? { match, start } : null;
}

function completeName(s) {
	const found = nameAtCaret(s);
	return found === null
		? s.ignore()
		: done(
				s.state,
				{
					...replace(s.state, found.start, found.match.name, "Text"),
					before: s.state,
				},
				true,
			);
}

const TEXT = {
	Character: (s) => s.typing("Text"),
	Enter: (s) => textReturn(s.state),
	Backspace: (s) => s.erase(),
	Tab: completeName,
};

function textMode(s) {
	return (TEXT[s.key.kind] ?? ((x) => x.ignore()))(s);
}

function directionMode(s) {
	if (s.key.kind === "Character") {
		return s.typing("Text");
	}

	return ["Enter", "Escape", "Backspace"].includes(s.key.kind)
		? s.switchTo("Block")
		: s.swallow();
}

// ---- Speakers

const speakers = (s) => rank(s.reading.speakers, s.state.prefix);

function writeCue(before, start, name, added = null) {
	return done(
		before,
		{ ...replace(before, start, name + "\n", "Speech"), start, before },
		true,
		added,
	);
}

function blockCharacter(s) {
	const state = s.state;
	if (s.isLetter) {
		return done(
			state,
			{
				...insert(state, s.key.text, "Typed"),
				start: state.caret,
				prefix: s.key.text,
			},
			false,
		);
	}

	if (s.is(" ")) {
		const top = rank(s.reading.speakers, "")[0];
		return top ? writeCue(state, state.caret, top.name) : s.swallow();
	}

	return s.typing("Text");
}

function openMenu(s) {
	return itemsAt(s.reading.position).length === 0
		? s.swallow()
		: s.switchTo("Structure");
}

const BLOCK = {
	Character: blockCharacter,
	Tab: (s) => s.switchTo("Direction"),
	Enter: openMenu,
	Backspace: (s) => s.erase(),
	Choose: (s) => s.swallow(),
};

function blockMode(s) {
	return (BLOCK[s.key.kind] ?? ((x) => x.ignore()))(s);
}

// The same single letter again cycles the pick; any other letter narrows it.
function cycleOrNarrow(s, candidates) {
	const state = s.state;
	if (
		state.prefix.length === 1 &&
		candidates > 0 &&
		state.prefix.toUpperCase() === s.key.text.toUpperCase()
	) {
		return done(state, { ...state, cycle: state.cycle + 1 }, true);
	}

	const inserted = insert(state, s.key.text, state.mode);
	return done(
		state,
		{
			...state,
			text: inserted.text,
			caret: inserted.caret,
			prefix: state.prefix + s.key.text,
			cycle: 0,
		},
		false,
	);
}

function acceptOrAdd(s, index) {
	const state = s.state;
	const candidates = speakers(s);
	if (candidates.length > 0) {
		return writeCue(
			state,
			state.start,
			candidates[index % candidates.length].name,
		);
	}

	const name = characterKey(state.prefix);
	return writeCue(state, state.start, name, name);
}

function typedCharacter(s) {
	const state = s.state;
	if (s.isLetter) {
		return cycleOrNarrow(s, speakers(s).length);
	}

	if (!s.is(" ")) {
		return s.typing("Text");
	}

	return speakers(s).length > 0
		? acceptOrAdd(s, state.cycle)
		: done(
				state,
				{
					...insert(state, " ", "NewCharacter"),
					start: state.start,
					prefix: state.prefix + " ",
				},
				false,
			);
}

function shortenPick(s, mode) {
	const state = s.state;
	const prefix = state.prefix.slice(0, -1);
	return done(
		state,
		{
			...erased(state),
			mode: prefix.length === 0 ? "Block" : mode,
			start: state.start,
			prefix,
		},
		false,
	);
}

function chooseSpeaker(s) {
	const count = Math.max(speakers(s).length, 1);
	return s.index >= 0 && s.index < count
		? acceptOrAdd(s, s.index)
		: s.swallow();
}

function completeDirection(s) {
	const state = s.state;
	const entry = find(s.context.abbreviations, state.prefix);
	if (entry === null) {
		return s.switchTo("Text");
	}

	return entry.asksWho
		? done(
				state,
				{
					...replace(state, state.start, "", "Who"),
					start: state.start,
					abbreviation: entry.abbreviation,
					before: state,
				},
				true,
			)
		: writeDirection(state, s.context, entry, [], false);
}

const TYPED = {
	Character: typedCharacter,
	Enter: (s) => acceptOrAdd(s, s.state.cycle),
	Tab: completeDirection,
	Backspace: (s) => shortenPick(s, "Typed"),
	Escape: (s) => s.switchTo("Text"),
	Choose: chooseSpeaker,
};

function typedMode(s) {
	return (TYPED[s.key.kind] ?? ((x) => x.ignore()))(s);
}

function addCharacter(s) {
	const state = s.state;
	const name = characterKey(state.prefix);
	return name.length === 0
		? done(state, replace(state, state.start, "", "Block"), true)
		: writeCue(state, state.start, name, name);
}

const NEW_CHARACTER = {
	Character: (s) =>
		done(
			s.state,
			{
				...insert(s.state, s.key.text, "NewCharacter"),
				start: s.state.start,
				prefix: s.state.prefix + s.key.text,
			},
			false,
		),
	Enter: addCharacter,
	Choose: addCharacter,
	Backspace: (s) => shortenPick(s, "NewCharacter"),
	Tab: (s) => s.switchTo("Text"),
	Escape: (s) => s.switchTo("Text"),
};

function newCharacterMode(s) {
	return (NEW_CHARACTER[s.key.kind] ?? ((x) => x.ignore()))(s);
}

const SPEECH = {
	Character: (s) => s.typing("Text"),
	Backspace: (s) => (s.state.before === null ? s.erase() : restore(s.state)),
	Escape: (s) => s.switchTo("Text"),
};

function speechMode(s) {
	return (SPEECH[s.key.kind] ?? ((x) => x.swallow()))(s);
}

// ---- Who

const joinNames = (names) =>
	names.length < 2
		? names.join("")
		: `${names.slice(0, -1).join(", ")} and ${names[names.length - 1]}`;

// A direction in a convention, with the caret's offset in it.
function wording(entry, convention, names, everyone) {
	let text = wordingFor(entry, convention, names.length, everyone).replaceAll(
		"{who}",
		joinNames(names),
	);
	const caret = text.indexOf("{caret}");
	text = text.replaceAll("{caret}", "");
	return { text, caret: caret < 0 ? text.length : caret };
}

function writeDirection(state, context, entry, names, everyone) {
	const words = wording(entry, context.convention, names, everyone);
	const written = replace(state, state.start, words.text, "Text");
	return done(
		state,
		{ ...written, caret: state.start + words.caret, before: state },
		true,
	);
}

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

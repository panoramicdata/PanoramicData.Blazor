// The flow grammar's writing, speaker and direction modes. See flow-grammar.js.
import { characterKey, isLetter, isStructural } from "./flow-lines.js";
import { itemsAt, rank } from "./flow-speakers.js";
import { find, wordingFor } from "./flow-abbreviations.js";
import {
	at,
	insert,
	erased,
	replace,
	done,
	restore,
	separate,
	lineAt,
} from "./flow-state.js";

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
	const bounds = lineAt(state.text, state.caret);
	const start = bounds.start;
	const end = bounds.end;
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
export function nameAtCaret(s) {
	const text = s.state.text;
	const caret = s.state.caret;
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

export function textMode(s) {
	return (TEXT[s.key.kind] ?? ((x) => x.ignore()))(s);
}

export function directionMode(s) {
	if (s.key.kind === "Character") {
		return s.typing("Text");
	}

	return ["Enter", "Escape", "Backspace"].includes(s.key.kind)
		? s.switchTo("Block")
		: s.swallow();
}

// ---- Speakers

export const speakers = (s) => rank(s.reading.speakers, s.state.prefix);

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

export function blockMode(s) {
	return (BLOCK[s.key.kind] ?? ((x) => x.ignore()))(s);
}

// The same single letter again cycles the pick; any other letter narrows it.
export function cycleOrNarrow(s, candidates) {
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

export function typedMode(s) {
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

export function newCharacterMode(s) {
	return (NEW_CHARACTER[s.key.kind] ?? ((x) => x.ignore()))(s);
}

const SPEECH = {
	Character: (s) => s.typing("Text"),
	Backspace: (s) => (s.state.before === null ? s.erase() : restore(s.state)),
	Escape: (s) => s.switchTo("Text"),
};

export function speechMode(s) {
	return (SPEECH[s.key.kind] ?? ((x) => x.swallow()))(s);
}

// ---- Directions

const joinNames = (names) =>
	names.length < 2
		? names.join("")
		: `${names.slice(0, -1).join(", ")} and ${names[names.length - 1]}`;

// A direction in a convention, with the caret's offset in it.
export function wording(entry, convention, names, everyone) {
	let text = wordingFor(entry, convention, names.length, everyone).replaceAll(
		"{who}",
		joinNames(names),
	);
	const caret = text.indexOf("{caret}");
	text = text.replaceAll("{caret}", "");
	return { text, caret: caret < 0 ? text.length : caret };
}

export function writeDirection(state, context, entry, names, everyone) {
	const words = wording(entry, context.convention, names, everyone);
	const written = replace(state, state.start, words.text, "Text");
	return done(
		state,
		{ ...written, caret: state.start + words.caret, before: state },
		true,
	);
}

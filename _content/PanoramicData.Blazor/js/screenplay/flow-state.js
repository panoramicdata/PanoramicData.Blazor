// The keys, states and results of the flow grammar, and the start of applying a key. See flow-grammar.js.
import { isLetter, startsWithIgnoringCase } from "./flow-lines.js";
import { read } from "./flow-speakers.js";
import { DEFAULT_ABBREVIATIONS } from "./flow-abbreviations.js";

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

export const at = (text, caret, mode) => ({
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
export const same = (state, mode) => at(state.text, state.caret, mode);
export const insert = (state, text, mode) =>
	at(
		state.text.slice(0, state.caret) + text + state.text.slice(state.caret),
		state.caret + text.length,
		mode,
	);
export const replace = (state, start, text, mode) =>
	at(
		state.text.slice(0, start) + text + state.text.slice(state.caret),
		start + text.length,
		mode,
	);
export const erased = (state) =>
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

export const done = (from, to, handled, added = null) => ({
	state: to,
	changes: changes(from.text, to.text),
	handled,
	addedCharacter: added,
});
export const restore = (state) => done(state, state.before, true);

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
export function separate(text, caret) {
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

export function lineAt(text, caret) {
	const start = caret === 0 ? 0 : text.lastIndexOf("\n", caret - 1) + 1;
	const end = text.indexOf("\n", caret);
	return { start, end: end < 0 ? text.length : end };
}

export const title = (name) =>
	name
		.split(" ")
		.map((word) =>
			word.length === 0
				? word
				: word[0].toUpperCase() + word.slice(1).toLowerCase(),
		)
		.join(" ");
export const announce = (label, index, count) =>
	`${label}, ${index + 1} of ${count}`;
export const rest = (name, prefix) =>
	startsWithIgnoringCase(name, prefix) ? name.slice(prefix.length) : "";

// ---- One key being applied

export function step(state, input, context) {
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

export function contextOf(context) {
	return {
		cast: context?.cast ?? [],
		abbreviations: context?.abbreviations ?? DEFAULT_ABBREVIATIONS,
		convention: context?.convention === "Classic" ? "Classic" : "Modern",
	};
}

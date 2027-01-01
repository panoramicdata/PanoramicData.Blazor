// The commands a host's menu or toolbar can run on the script, such as New character or Add scene. Each is a pure function
// of the text, the caret, the cast and an optional argument, and gives the whole result at once, so an editor applies it as
// one change and one undo removes it. It touches no page.
import { characterKey } from "./flow-lines.js";
import { itemsAt, read } from "./flow-speakers.js";

// The text before and after a new block at the caret's line: the line ends the head, and the blank lines around the block
// are made one each, so that a block never glues to the text beside it.
function around(text, caret) {
	const end = text.indexOf("\n", caret);
	const lineEnd = end < 0 ? text.length : end;
	return {
		head: text.slice(0, lineEnd).replace(/\n+$/, ""),
		tail: text.slice(lineEnd).replace(/^\n+/, ""),
	};
}

// Writes at a new block after the caret's line.
function writeBlock(text, caret, written, mode, addedCharacter = null) {
	const { head, tail } = around(text, caret);
	const before = head.length > 0 ? `${head}\n\n` : "";
	return {
		text: `${before}${written}${tail.length > 0 ? `\n\n${tail}` : ""}`,
		caret: before.length + written.length,
		mode,
		addedCharacter,
	};
}

// The text and caret at a new block after the caret's line.
function toBlock(text, caret) {
	const block = writeBlock(text, caret, "", "Block");
	return { text: block.text, caret: block.caret };
}

const known = (context, name) =>
	context.cast.some((member) => characterKey(member.name) === name);

function cue(text, caret, context, name) {
	return writeBlock(
		text,
		caret,
		`${name}\n`,
		"Speech",
		known(context, name) ? null : name,
	);
}

function newCharacter({ text, caret, context, argument }) {
	const name = characterKey(argument ?? "");
	if (name.length > 0) {
		return cue(text, caret, context, name);
	}

	// Without a name, the writer types it into the script, as the grammar's new character mode takes it.
	const block = toBlock(text, caret);
	return { ...block, mode: "NewCharacter", addedCharacter: null };
}

// The speaker other than the last one, as the page's Alt+Enter did.
function switchCharacter({ text, caret, context }) {
	const block = toBlock(text, caret);
	const speakers = read(block.text, block.caret, context.cast).speakers;
	const last = speakers.previousSpeaker;
	const other =
		speakers.recentSpeaker ??
		context.cast
			.map((member) => characterKey(member.name))
			.find((name) => name !== last);
	return other ? cue(text, caret, context, other) : null;
}

// The structure menu's next scene or act, wherever the caret is.
function structure(kind) {
	return ({ text, caret, context }) => {
		const block = toBlock(text, caret);
		const position = read(block.text, block.caret, context.cast).position;
		const item = itemsAt({ ...position, last: "Other" }).find(
			(entry) => entry.kind === kind,
		);
		return writeBlock(text, caret, `${item.text}\n\n`, "Block");
	};
}

function stageDirection({ text, caret }) {
	return { ...toBlock(text, caret), mode: "Direction", addedCharacter: null };
}

// An empty parenthetical on its own line, the caret inside it.
function parenthetical({ text, caret }) {
	const end = text.indexOf("\n", caret);
	const lineStart = caret === 0 ? 0 : text.lastIndexOf("\n", caret - 1) + 1;
	const lineEnd = end < 0 ? text.length : end;
	const empty = text.slice(lineStart, lineEnd).trim().length === 0;
	const at = empty ? lineStart : lineEnd;
	const written = empty ? "()" : "\n()";
	const result = `${text.slice(0, at)}${written}${text.slice(at + (empty ? lineEnd - lineStart : 0))}`;
	return {
		text: result,
		caret: at + written.length - 1,
		mode: "Text",
		addedCharacter: null,
	};
}

const COMMANDS = {
	NewCharacter: newCharacter,
	SwitchCharacter: switchCharacter,
	AddScene: structure("NextScene"),
	AddAct: structure("NextAct"),
	StageDirection: stageDirection,
	Parenthetical: parenthetical,
};

export const COMMAND_NAMES = Object.keys(COMMANDS);

// Runs a command, giving { text, caret, mode, addedCharacter }, or null when it has nothing to do, such as Switch
// character in a script with one character.
export function runCommand(name, text, caret, context, argument = null) {
	const command = COMMANDS[name];
	return command ? command({ text, caret, context, argument }) : null;
}

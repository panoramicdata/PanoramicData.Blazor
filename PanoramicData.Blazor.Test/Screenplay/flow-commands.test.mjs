// Runs the commands a host's menu or toolbar can run on a script, such as New character and Add scene, as PDScreenplayStudio
// does. Run with: node --test PanoramicData.Blazor.Test/Screenplay/flow-commands.test.mjs
import { test } from "node:test";
import assert from "node:assert/strict";
import {
	applyChanges,
	changes,
} from "../../PanoramicData.Blazor/wwwroot/js/screenplay/flow-grammar.js";
import {
	COMMAND_NAMES,
	runCommand,
} from "../../PanoramicData.Blazor/wwwroot/js/screenplay/flow-commands.js";

const context = {
	cast: [{ name: "ANNA" }, { name: "BEN" }],
	abbreviations: undefined,
	convention: "Modern",
};
const play =
	">ACT ONE<\n\n.SCENE 1\n\nA kitchen.\n\nANNA\nIs it raining?\n\nBEN\nNo.\n";

// Each case: the command, the text before (| is the caret), its argument, the text after and the grammar mode left in.
const CASES = [
	["SwitchCharacter", `${play}|`, null, `${play}\nANNA\n|`, "Speech"],
	[
		"SwitchCharacter",
		`${play}\nANNA\nGood.\n|`,
		null,
		`${play}\nANNA\nGood.\n\nBEN\n|`,
		"Speech",
	],
	["AddScene", `${play}|`, null, `${play}\n.SCENE 2\n\n|`, "Block"],
	["AddAct", `${play}|`, null, `${play}\n>ACT TWO<\n\n|`, "Block"],
	["NewCharacter", `${play}|`, "carl", `${play}\nCARL\n|`, "Speech"],
	["NewCharacter", `${play}|`, "Anna", `${play}\nANNA\n|`, "Speech"],
	["NewCharacter", `${play}|`, null, `${play}\n|`, "NewCharacter"],
	["StageDirection", `${play}|`, null, `${play}\n|`, "Direction"],
	["Parenthetical", `${play}\nANNA\n|`, null, `${play}\nANNA\n(|)`, "Text"],
	["Parenthetical", `${play}\nANNA|`, null, `${play}\nANNA\n(|)`, "Text"],
	["AddScene", "|", null, ".SCENE 1\n\n|", "Block"],
	["SwitchCharacter", "|", null, "ANNA\n|", "Speech"],
];

const split = (marked) => {
	const caret = marked.indexOf("|");
	return { text: marked.slice(0, caret) + marked.slice(caret + 1), caret };
};

for (const [name, before, argument, after, mode] of CASES) {
	test(`${name} on ${JSON.stringify(before.slice(-14))}`, () => {
		const start = split(before);
		const expected = split(after);
		const result = runCommand(name, start.text, start.caret, context, argument);
		assert.equal(result.text, expected.text);
		assert.equal(result.caret, expected.caret);
		assert.equal(result.mode, mode);
	});
}

test("A new name is added to the cast, and a known one is not", () => {
	const added = runCommand("NewCharacter", play, play.length, context, "carl");
	const known = runCommand("NewCharacter", play, play.length, context, "anna");
	assert.equal(added.addedCharacter, "CARL");
	assert.equal(known.addedCharacter, null);
});

test("A scene added in the middle keeps a blank line either side of its heading and the caret on its own line", () => {
	const result = runCommand(
		"AddScene",
		play,
		play.indexOf("A kitchen."),
		context,
	);
	assert.equal(
		result.text,
		">ACT ONE<\n\n.SCENE 1\n\nA kitchen.\n\n.SCENE 2\n\n\n\nANNA\nIs it raining?\n\nBEN\nNo.\n",
	);
});

test("Switch character has nothing to do when the cast has one character", () => {
	const alone = { ...context, cast: [{ name: "ANNA" }] };
	assert.equal(runCommand("SwitchCharacter", "ANNA\nHi.\n", 9, alone), null);
});

test("A command's result is one change, so one undo removes it", () => {
	for (const name of COMMAND_NAMES) {
		const result = runCommand(name, play, play.length, context, null);
		const list = changes(play, result.text);
		assert.ok(list.length <= 1, `${name} is ${list.length} changes`);
		assert.equal(applyChanges(play, list), result.text);
	}
});

test("An unknown command does nothing", () => {
	assert.equal(runCommand("Nope", play, 0, context), null);
});

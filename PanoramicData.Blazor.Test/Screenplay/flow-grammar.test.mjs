// Runs PanoramicData.Screenplay's flow grammar conformance fixtures against the JavaScript grammar PDScreenplayStudio
// uses. Run with: node --test PanoramicData.Blazor.Test/Screenplay/flow-grammar.test.mjs
import { test } from "node:test";
import assert from "node:assert/strict";
import { readdirSync, readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import * as flow from "../../PanoramicData.Blazor/wwwroot/js/screenplay/flow-grammar.js";

const folder = join(dirname(fileURLToPath(import.meta.url)), "Fixtures");

function withCaret(marked) {
	const caret = marked.indexOf("|");
	return caret < 0
		? { text: marked, caret: marked.length }
		: { text: marked.slice(0, caret) + marked.slice(caret + 1), caret };
}

function contextOf(item, defaults) {
	const added = item.addAbbreviations ?? defaults.addAbbreviations ?? [];
	return {
		cast: (item.cast ?? defaults.cast ?? []).map((member) => ({
			name: member.name,
			shortName: member.shortName ?? null,
		})),
		abbreviations: added
			.map(flow.normalize)
			.reduce(flow.withEntry, flow.DEFAULT_ABBREVIATIONS),
		convention: item.convention ?? defaults.convention ?? "Modern",
	};
}

function fixtures() {
	return readdirSync(folder)
		.filter((name) => name.endsWith(".json"))
		.sort()
		.flatMap((file) => {
			const root = JSON.parse(readFileSync(join(folder, file), "utf8"));
			const defaults = root.defaults ?? {};
			return root.cases.map((item) => ({ file, item, defaults }));
		});
}

function checkSuggestion(expect, suggestion) {
	for (const field of [
		"options",
		"selected",
		"ghost",
		"prompt",
		"announcement",
	]) {
		if (expect[field] !== undefined) {
			assert.deepEqual(suggestion[field], expect[field], field);
		}
	}
}

const all = fixtures();

test("the fixtures are there", () => {
	assert.ok(all.length > 100, `only ${all.length} fixtures`);
});

for (const { file, item, defaults } of all) {
	test(`${file}: ${item.name}`, () => {
		const context = contextOf(item, defaults);
		const start = withCaret(item.text ?? defaults.text ?? "");
		let state = flow.begin(start.text, start.caret);
		let added = null;
		for (const input of flow.parseKeys(item.keys)) {
			const result = flow.press(state, input, context);
			assert.equal(
				flow.applyChanges(state.text, result.changes),
				result.state.text,
				"the changes must turn the text before a key into the text after it",
			);
			added = result.addedCharacter ?? added;
			state = result.state;
		}

		const expect = item.expect;
		assert.equal(
			state.text.slice(0, state.caret) + "|" + state.text.slice(state.caret),
			expect.text,
		);
		if (expect.mode !== undefined) {
			assert.equal(state.mode, expect.mode, "mode");
		}

		if (expect.added !== undefined) {
			assert.equal(added, expect.added, "added");
		}

		checkSuggestion(expect, flow.suggest(state, context));
	});
}

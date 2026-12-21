// The fountain language for the code editor: its tokens and folding, and what the caret is in, read out as it moves.
let _languageRegistered = false;

// ---- The fountain language

const HEADINGS =
	/^(?:>\s*ACT\b|\.(?!\.)|#|(?:INT|EXT|EST|INT\.\/EXT|I\/E)[ .])/i;

export function registerFountain(monaco) {
	if (_languageRegistered) {
		return;
	}

	_languageRegistered = true;
	monaco.languages.register({ id: "fountain" });
	monaco.languages.setMonarchTokensProvider("fountain", {
		tokenizer: {
			root: [
				[/\/\*/, "comment", "@boneyard"],
				[/\[\[.*?\]\]/, "comment"],
				[/^\s*#.*$/, "keyword"],
				[/^\.(?!\.).*$/, "keyword"],
				[/^(INT|EXT|EST|I\/E)[ .].*$/, "keyword"],
				[/^>.*<\s*$/, "tag"],
				[/^>.*$/, "tag"],
				[/^\s*~.*$/, "string"],
				[/^\s*\(.*\)\s*$/, "variable"],
				[/^@.*$/, "type"],
				[/^[A-Z][A-Z0-9 .'-]*(?:\(.*\))?$/, "type"],
			],
			boneyard: [
				[/\*\//, "comment", "@pop"],
				[/./, "comment"],
			],
		},
	});
	monaco.languages.registerFoldingRangeProvider("fountain", {
		provideFoldingRanges: (model) => foldingRanges(model.getLinesContent()),
	});
}

const level = (line) => {
	if (/^>\s*ACT\b/i.test(line)) {
		return 1;
	}

	return HEADINGS.test(line) ? 2 : 0;
};

// Each act folds to the next act; each scene to the next scene or act.
export function foldingRanges(lines) {
	const ranges = [];
	const open = [];
	const close = (depth, end) => {
		while (open.length > 0 && open[open.length - 1].depth >= depth) {
			const start = open.pop().line;
			if (end > start) {
				ranges.push({ start: start + 1, end: end + 1 });
			}
		}
	};
	lines.forEach((line, index) => {
		const depth = level(line);
		if (depth > 0) {
			close(depth, index - 1);
			open.push({ depth, line: index });
		}
	});
	close(1, lines.length - 1);
	return ranges;
}

// ---- What the caret is in, read out as it moves between blocks

const isCue = (line) =>
	/^@\S/.test(line) || /^[A-Z][A-Z0-9 .'-]*(?:\(.*\))?$/.test(line.trim());

export function describeBlock(text, caret) {
	const start = text.lastIndexOf("\n\n", caret - 1);
	const from = start < 0 ? 0 : start + 2;
	const end = text.indexOf("\n\n", caret);
	const lines = text.slice(from, end < 0 ? text.length : end).split("\n");
	return describeLines(lines);
}

function describeLines(lines) {
	const first = lines[0].trim();
	if (first.length === 0) {
		return "New block.";
	}

	if (level(first) > 0) {
		return `Heading: ${first.replace(/^[>.#]+\s*/, "").replace(/<$/, "")}.`;
	}

	if (first.startsWith(">")) {
		return `Centred: ${first.replace(/^>\s*/, "").replace(/\s*<$/, "")}.`;
	}

	return lines.length > 1 && isCue(first)
		? `${first.replace(/^@/, "")} speaks.`
		: "Stage direction.";
}

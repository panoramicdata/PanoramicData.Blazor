// The line tests of the flow grammar, as PanoramicData.Screenplay's FlowLines does them: each paragraph is read from its
// own lines only.

const EVERYONE = ["THEY", "THEY ALL", "ALL", "EVERYONE", "OMNES"];
const ACT_HEADING = /^ACT\s+(?:\d+|[A-Z]+(?:[ -][A-Z]+)?)$/;
const SCENE_HEADING = /^(?:INT|EXT|EST|INT\.?\/EXT|I\/E)[.\s]/i;
const CLASSIC =
	/^(?:(?<enter>Enter)|Exit|Exeunt)(?:\s+(?<names>[^.\s][^.]*))?\.?$/i;
const MODERN = /^(?<names>[^.]*[^.\s])\s+(?:(?<enter>enters?)|exits?)\.?$/;
const SEPARATOR = /\s*,\s*(?:and\s+)?|\s+and\s+|\s*&\s*/;
const EMPHASIS = /[*_\\]/g;

export const isLetter = (ch) => ch !== undefined && /^\p{L}$/u.test(ch);
const hasUpper = (text) => /\p{Lu}/u.test(text);
const hasLower = (text) => /\p{Ll}/u.test(text);
const isLetterOrDigit = (ch) => /^[\p{L}\p{Nd}]$/u.test(ch);

// The key of a character's name: upper case, with runs of white space made single spaces and the ends trimmed.
export function characterKey(name) {
	return name.trim().replace(/\s+/g, " ").toUpperCase();
}

export function startsWithIgnoringCase(text, prefix) {
	return text.toUpperCase().startsWith(prefix.toUpperCase());
}

function isCentred(line) {
	return line.length >= 2 && line.startsWith(">") && line.endsWith("<");
}

function isHeading(line) {
	return (
		(line.length > 1 && line.startsWith(".") && line[1] !== ".") ||
		SCENE_HEADING.test(line)
	);
}

// Whether a trimmed line is one element on its own: a heading, centred text, a section or a page break.
export function isStructural(line) {
	return (
		isHeading(line) ||
		isCentred(line) ||
		line.startsWith("#") ||
		(line.length >= 3 && /^=+$/.test(line))
	);
}

function centredKind(words) {
	if (words === "INTERVAL" || words === "INTERMISSION") {
		return "Interval";
	}

	if (words === "CURTAIN") {
		return "Curtain";
	}

	if (words === "THE END") {
		return "End";
	}

	if (ACT_HEADING.test(words)) {
		return "Act";
	}

	if (words.startsWith("END OF ACT")) {
		return "ActEnd";
	}

	return words.startsWith("END OF ") ? "SceneEnd" : "Other";
}

function structureKind(line) {
	if (isCentred(line)) {
		return centredKind(
			line.slice(1, -1).replace(EMPHASIS, "").trim().toUpperCase(),
		);
	}

	if (line.startsWith("##") || isHeading(line)) {
		return "Scene";
	}

	return line.startsWith("#") ? "Act" : "Other";
}

function isUpperCue(name, line) {
	return (
		hasUpper(name) &&
		!hasLower(name) &&
		isLetterOrDigit(name[0]) &&
		!isStructural(line) &&
		!line.endsWith("TO:")
	);
}

// A cue in capitals, or forced with @, with any extension and dual-dialogue mark taken off.
function cue(line) {
	let text = line.endsWith("^") ? line.slice(0, -1).trimEnd() : line;
	const forced = text.startsWith("@");
	text = forced ? text.slice(1) : text;
	const bracket = text.indexOf("(");
	const name = (bracket >= 0 ? text.slice(0, bracket) : text).trim();
	if (name.length === 0 || (!forced && !isUpperCue(name, line))) {
		return null;
	}

	return name;
}

function paragraph(start, kind, name = null, names = [], lineCount = 0) {
	return {
		start,
		kind,
		name,
		names,
		lineCount,
		isHeading: kind === "Act" || kind === "Scene",
	};
}

function movement(start, line) {
	const match = CLASSIC.exec(line) ?? MODERN.exec(line);
	if (!match) {
		return paragraph(start, "Other");
	}

	const names = match.groups.names;
	const everyone =
		names === undefined || EVERYONE.includes(characterKey(names));
	const list = everyone ? [] : names.trim().split(SEPARATOR);
	if (list.some((name) => hasLower(name))) {
		return paragraph(start, "Other");
	}

	return paragraph(
		start,
		match.groups.enter === undefined ? "Exit" : "Entrance",
		null,
		list,
	);
}

function classify(start, lines) {
	const structure = structureKind(lines[0]);
	if (structure !== "Other") {
		return paragraph(start, structure);
	}

	const name = lines.length > 1 ? cue(lines[0]) : null;
	if (name !== null) {
		const spoken = lines
			.slice(1)
			.filter((line) => !(line.startsWith("(") && line.endsWith(")"))).length;
		return paragraph(start, "Speech", name, [], spoken);
	}

	return lines.length === 1
		? movement(start, lines[0])
		: paragraph(start, "Other");
}

// The paragraphs of a text: runs of lines that are not blank.
export function paragraphs(text) {
	const result = [];
	let lines = [];
	let start = 0;
	let offset = 0;
	for (const line of text.split("\n")) {
		if (line.trim().length === 0) {
			if (lines.length > 0) {
				result.push(classify(start, lines));
				lines = [];
			}
		} else {
			start = lines.length === 0 ? offset : start;
			lines.push(line.trim());
		}

		offset += line.length + 1;
	}

	if (lines.length > 0) {
		result.push(classify(start, lines));
	}

	return result;
}

// Speaker ranking, the structure menu and what the grammar reads from the text, as PanoramicData.Screenplay's
// SpeakerRanking, StructureMenu and FlowReading do them.
import {
	characterKey,
	paragraphs,
	startsWithIgnoringCase,
} from "./flow-lines.js";

const NUMBERS = [
	"ONE",
	"TWO",
	"THREE",
	"FOUR",
	"FIVE",
	"SIX",
	"SEVEN",
	"EIGHT",
	"NINE",
	"TEN",
	"ELEVEN",
	"TWELVE",
	"THIRTEEN",
	"FOURTEEN",
	"FIFTEEN",
	"SIXTEEN",
	"SEVENTEEN",
	"EIGHTEEN",
	"NINETEEN",
	"TWENTY",
];

export function matches(candidate, prefix) {
	return (
		startsWithIgnoringCase(candidate.name, prefix) ||
		(candidate.shortName !== null &&
			startsWithIgnoringCase(candidate.shortName, prefix))
	);
}

// On stage, then the scene's cast, then everyone else.
function stageTier(context, key) {
	if (context.onStage.has(key)) {
		return 0;
	}

	return context.sceneCast.has(key) ? 1 : 2;
}

function speechTier(context, key) {
	if (key === context.previousSpeaker) {
		return 4;
	}

	if (key === context.recentSpeaker && context.onStage.has(key)) {
		return 0;
	}

	return stageTier(context, key) + 1;
}

function recentTier(context, key) {
	const onStage = context.onStage.has(key);
	if (onStage && key === context.previousSpeaker) {
		return 0;
	}

	if (onStage && key === context.recentSpeaker) {
		return 1;
	}

	return stageTier(context, key) + 2;
}

function enteringTier(context, key) {
	if (context.onStage.has(key)) {
		return 2;
	}

	return context.sceneCast.has(key) ? 0 : 1;
}

function compareKeys(a, b) {
	if (a === b) {
		return 0;
	}

	return a < b ? -1 : 1;
}

// Ranks the candidates: by tier, then by the lines they speak, most first, then by key. order is "Speech" (the default),
// "RecentSpeaker" or "OffStage".
export function rank(context, prefix, order = "Speech") {
	const tiers = {
		Speech: speechTier,
		RecentSpeaker: recentTier,
		OffStage: enteringTier,
	};
	const tier = tiers[order];
	return context.characters
		.filter((candidate) => matches(candidate, prefix))
		.map((candidate) => ({ candidate, tier: tier(context, candidate.key) }))
		.sort(
			(a, b) =>
				a.tier - b.tier ||
				b.candidate.lineCount - a.candidate.lineCount ||
				compareKeys(a.candidate.key, b.candidate.key),
		)
		.map((item) => item.candidate);
}

function named(paragraph) {
	return paragraph.name === null ? paragraph.names : [paragraph.name];
}

const upperOrNull = (text) => (text ? text.trim().toUpperCase() : null);

// The host's cast by key, first come first kept.
function castNames(cast) {
	const names = new Map();
	for (const member of cast) {
		const key = characterKey(member.name);
		if (!names.has(key)) {
			names.set(key, {
				name: member.name.trim().toUpperCase(),
				shortName: upperOrNull(member.shortName),
			});
		}
	}

	return names;
}

function characters(all, cast) {
	const counts = new Map();
	const names = castNames(cast);
	for (const paragraph of all) {
		for (const name of named(paragraph)) {
			const key = characterKey(name);
			if (!names.has(key)) {
				names.set(key, { name: name.toUpperCase(), shortName: null });
			}
		}

		if (paragraph.kind === "Speech") {
			const key = characterKey(paragraph.name);
			counts.set(key, (counts.get(key) ?? 0) + paragraph.lineCount);
		}
	}

	return [...names].map(([key, value]) => ({
		key,
		name: value.name,
		shortName: value.shortName,
		lineCount: counts.get(key) ?? 0,
	}));
}

// Speaking, or an entrance, brings a character on; an exit takes them off, and an exit of everyone clears the stage.
function onStageIn(sceneBefore) {
	const onStage = new Set();
	for (const paragraph of sceneBefore) {
		const keys = named(paragraph).map(characterKey);
		if (paragraph.kind !== "Exit") {
			keys.forEach((key) => onStage.add(key));
		} else if (paragraph.names.length === 0) {
			onStage.clear();
		} else {
			keys.forEach((key) => onStage.delete(key));
		}
	}

	return onStage;
}

const ENDINGS = new Set(["SceneEnd", "Interval", "Curtain", "End"]);

const POSITION_AFTER = {
	Act: (position) => ({
		acts: position.acts + 1,
		scenes: 0,
		last: "Act",
		sceneHasContent: false,
		actEnded: false,
	}),
	Scene: (position) => ({
		...position,
		scenes: position.scenes + 1,
		last: "Scene",
		sceneHasContent: false,
	}),
	ActEnd: (position) => ({ ...position, last: "ActEnd", actEnded: true }),
};

function positionAfter(position, paragraph) {
	const after = POSITION_AFTER[paragraph.kind];
	if (after) {
		return after(position);
	}

	if (ENDINGS.has(paragraph.kind)) {
		return { ...position, last: paragraph.kind };
	}

	return position.last === "Scene"
		? { ...position, sceneHasContent: true }
		: position;
}

export function structurePosition(before) {
	return before.reduce(positionAfter, {
		acts: 0,
		scenes: 0,
		last: "Other",
		sceneHasContent: false,
		actEnded: false,
	});
}

// What the grammar reads from the text at the caret: the speakers and where the caret is in the structure.
export function read(text, caret, cast) {
	const all = paragraphs(text);
	const before = all.filter((paragraph) => paragraph.start < caret);
	const sceneStart = before.findLastIndex((paragraph) => paragraph.isHeading);
	const after = all
		.slice(before.length)
		.findIndex((paragraph) => paragraph.isHeading);
	const sceneEnd = after < 0 ? all.length : before.length + after;
	const scene = all.slice(sceneStart + 1, sceneEnd);
	const sceneBefore = before.slice(sceneStart + 1);
	const speeches = sceneBefore
		.filter((paragraph) => paragraph.kind === "Speech")
		.map((paragraph) => characterKey(paragraph.name));
	const previous = speeches.length > 0 ? speeches[speeches.length - 1] : null;
	const recent = speeches.findLast((key) => key !== previous) ?? null;
	const speakers = {
		characters: characters(all, cast),
		onStage: onStageIn(sceneBefore),
		sceneCast: new Set(scene.flatMap(named).map(characterKey)),
		previousSpeaker: previous,
		recentSpeaker: recent,
	};
	const reading = { speakers, position: structurePosition(before) };
	return reading;
}

function numberWord(value) {
	return value <= NUMBERS.length ? NUMBERS[value - 1] : String(value);
}

const item = (kind, letter, label, text, reopens) => ({
	kind,
	letter,
	label,
	text,
	reopens,
});
const INTERVAL = item("Interval", "i", "Interval", ">INTERVAL<", true);
const SONG = item("Song", "o", "Song", "~", false);
const CURTAIN = item("Curtain", "c", "Curtain", ">CURTAIN<", true);
const THE_END = item("TheEnd", "t", "The end", ">THE END<", false);

function nextScene(position) {
	const number = position.scenes + 1;
	return item("NextScene", "s", `Scene ${number}`, `.SCENE ${number}`, false);
}

function nextAct(position) {
	const number = numberWord(position.acts + 1);
	return item(
		"NextAct",
		"a",
		`Act ${number.toLowerCase()}`,
		`>ACT ${number}<`,
		true,
	);
}

function actEnding(position) {
	return position.acts > 0
		? item(
				"EndOfAct",
				"a",
				"End of act",
				`>END OF ACT ${numberWord(position.acts)}<`,
				true,
			)
		: null;
}

const present = (...items) => items.filter((entry) => entry !== null);

function inScene(position) {
	return position.sceneHasContent
		? present(
				item("EndOfScene", "s", "End of scene", ">END OF SCENE<", true),
				actEnding(position),
				SONG,
				CURTAIN,
				THE_END,
			)
		: [SONG];
}

// The items of the structure menu that fit at a position, in menu order.
const ITEMS_AT = {
	Other: (position) => [nextScene(position), nextAct(position)],
	Act: (position) => [nextScene(position)],
	Scene: inScene,
	SceneEnd: (position) =>
		present(
			nextScene(position),
			INTERVAL,
			actEnding(position),
			CURTAIN,
			THE_END,
		),
	ActEnd: (position) => [INTERVAL, nextAct(position), CURTAIN, THE_END],
	Interval: (position) => [
		position.actEnded ? nextAct(position) : nextScene(position),
	],
	Curtain: (position) =>
		present(INTERVAL, position.acts > 0 ? nextAct(position) : null, THE_END),
};

export function itemsAt(position) {
	const items = ITEMS_AT[position.last];
	return items ? items(position) : [];
}

// The items of the structure menu that fit at a caret.
export function structureItems(text, caret) {
	return itemsAt(
		structurePosition(
			paragraphs(text).filter((paragraph) => paragraph.start < caret),
		),
	);
}

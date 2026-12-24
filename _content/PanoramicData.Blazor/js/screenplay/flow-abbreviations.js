// The default direction abbreviations, and finding the one typed letters complete into, as PanoramicData.Screenplay's
// AbbreviationList does.

const wording = (one, several = null, everyone = null) => ({
	one,
	several,
	everyone,
});

function movement(abbreviation, name, modern, classic, whoFirst) {
	return { abbreviation, name, modern, classic, asksWho: true, whoFirst };
}

function plain(abbreviation, name, text) {
	return {
		abbreviation,
		name,
		modern: wording(text),
		classic: wording(text),
		asksWho: false,
		whoFirst: "RecentSpeaker",
	};
}

const enter = movement(
	"e",
	"Enter",
	wording("{who} enters.", "{who} enter.", "They all enter."),
	wording("Enter {who}.", "Enter {who}.", "Enter all."),
	"OffStage",
);
const exit = movement(
	"x",
	"Exit",
	wording("{who} exits.", "{who} exit.", "They all exit."),
	wording("Exit {who}.", "Exeunt {who}.", "Exeunt."),
	"RecentSpeaker",
);
const crosses = wording(
	"{who} crosses {caret}",
	"{who} cross {caret}",
	"They all cross {caret}",
);
const sits = wording("{who} sits.", "{who} sit.", "They all sit.");
const stands = wording("{who} stands.", "{who} stand.", "They all stand.");

export const DEFAULT_ABBREVIATIONS = Object.freeze([
	enter,
	{ ...enter, abbreviation: "en" },
	exit,
	{ ...exit, abbreviation: "ex" },
	plain("b", "Blackout", "Blackout."),
	plain("l", "Lights", "Lights {caret}"),
	plain("s", "Sound", "Sound {caret}"),
	plain("p", "Pause", "Pause."),
	movement("c", "Crosses", crosses, crosses, "RecentSpeaker"),
	movement("si", "Sits", sits, sits, "RecentSpeaker"),
	movement("st", "Stands", stands, stands, "RecentSpeaker"),
]);

// An entry as JSON gives it, with what it leaves out filled in.
export function normalize(entry) {
	const words = (value) =>
		wording(value.one, value.several ?? null, value.everyone ?? null);
	const normalized = {
		abbreviation: entry.abbreviation,
		name: entry.name,
		modern: words(entry.modern),
		classic: words(entry.classic),
		asksWho: entry.asksWho === true,
		whoFirst: entry.whoFirst ?? "RecentSpeaker",
	};
	return normalized;
}

const same = (a, b) => a.toUpperCase() === b.toUpperCase();

// A list with an entry added, or replacing the entry with the same abbreviation.
export function withEntry(list, entry) {
	const index = list.findIndex((existing) =>
		same(existing.abbreviation, entry.abbreviation),
	);
	return index < 0
		? [...list, entry]
		: list.map((existing, at) => (at === index ? entry : existing));
}

// The entry typed letters complete into: the longest abbreviation they start with, ignoring case.
export function find(list, typed) {
	let best = null;
	for (const entry of list) {
		if (
			typed.toUpperCase().startsWith(entry.abbreviation.toUpperCase()) &&
			entry.abbreviation.length > (best === null ? 0 : best.abbreviation.length)
		) {
			best = entry;
		}
	}

	return best;
}

// The entry with exactly an abbreviation, ignoring case.
export function get(list, abbreviation) {
	return list.find((entry) => same(entry.abbreviation, abbreviation)) ?? null;
}

// The wording for a number of characters.
export function wordingFor(entry, convention, count, everyone) {
	const words = convention === "Classic" ? entry.classic : entry.modern;
	if (everyone) {
		return words.everyone ?? words.several ?? words.one;
	}

	return count > 1 ? (words.several ?? words.one) : words.one;
}

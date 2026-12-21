namespace PanoramicData.Blazor.Screenplay;

/// <summary>What PDScreenplayStudio's panels show of a script: its outline and its cast with their counts.</summary>
internal static class ScreenplayReading
{
	public static List<ScreenplayOutlineItem> Outline(IEnumerable<ScreenplayParagraph> paragraphs) =>
	[
		.. paragraphs
			.Where(static paragraph => paragraph.Kind is ScreenplayParagraphKind.Act or ScreenplayParagraphKind.Scene)
			.Select(static paragraph => new ScreenplayOutlineItem(paragraph.Line, ScreenplayText.Words(paragraph.Lines[0]), paragraph.Kind == ScreenplayParagraphKind.Act))
	];

	// The host's characters in its order, then any others who speak, in the order they first speak.
	public static List<ScreenplayCastLine> Cast(IEnumerable<ScreenplayParagraph> paragraphs, IReadOnlyList<ScreenplayCharacter> characters)
	{
		var speeches = paragraphs.Where(static paragraph => paragraph.Speaker is not null).ToList();
		var known = characters.Select(static character => ScreenplayText.Key(character.Name)).ToHashSet(StringComparer.Ordinal);
		var others = speeches
			.Select(static paragraph => paragraph.Speaker!.ToUpperInvariant())
			.Where(name => !known.Contains(ScreenplayText.Key(name)))
			.Distinct(StringComparer.Ordinal);
		return
		[
			.. characters.Select(character => Line(character.Name.ToUpperInvariant(), character, speeches)),
			.. others.Select(name => Line(name, null, speeches))
		];
	}

	private static ScreenplayCastLine Line(string name, ScreenplayCharacter? character, List<ScreenplayParagraph> speeches)
	{
		var key = ScreenplayText.Key(name);
		var theirs = speeches.Where(paragraph => ScreenplayText.Key(paragraph.Speaker!) == key).ToList();
		return new ScreenplayCastLine(name, character, theirs.Count, theirs.Sum(static paragraph => paragraph.SpokenLines));
	}

	/// <summary>The changes that rewrite every cue of one character as another's, keeping any extension.</summary>
	public static List<ScreenplayTextChange> RenameCues(string text, string name, string newName)
	{
		var key = ScreenplayText.Key(name);
		var changes = new List<ScreenplayTextChange>();
		foreach (var paragraph in ScreenplayText.Paragraphs(text).Where(paragraph => paragraph.Speaker is not null && ScreenplayText.Key(paragraph.Speaker) == key))
		{
			var lineEnd = text.IndexOf('\n', paragraph.Start);
			var cueLine = text[paragraph.Start..(lineEnd < 0 ? text.Length : lineEnd)];
			var at = cueLine.IndexOf(paragraph.Speaker!, StringComparison.Ordinal);
			changes.Add(new ScreenplayTextChange(paragraph.Start + at, paragraph.Speaker!.Length, newName.Trim().ToUpperInvariant()));
		}

		// From the end, so that each change's offsets hold in the text the one before leaves
		changes.Reverse();
		return changes;
	}
}
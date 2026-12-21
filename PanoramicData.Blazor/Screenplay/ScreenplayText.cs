namespace PanoramicData.Blazor.Screenplay;

/// <summary>
/// Reads a Fountain script's paragraphs for PDScreenplayStudio's outline, cast counts and preview. The writing itself is
/// read by the flow grammar in the browser.
/// </summary>
internal static partial class ScreenplayText
{
	public static List<ScreenplayParagraph> Paragraphs(string text)
	{
		var paragraphs = new List<ScreenplayParagraph>();
		var lines = new List<string>();
		var (start, first, offset, number) = (0, 1, 0, 0);
		foreach (var line in text.Split('\n'))
		{
			number++;
			if (line.Trim().Length == 0)
			{
				Flush(paragraphs, lines, first, start);
			}
			else
			{
				(start, first) = lines.Count == 0 ? (offset, number) : (start, first);
				lines.Add(line.Trim());
			}

			offset += line.Length + 1;
		}

		Flush(paragraphs, lines, first, start);
		return paragraphs;
	}

	/// <summary>The key of a character's name: upper case, with runs of white space made single spaces.</summary>
	public static string Key(string name) => Spaces().Replace(name.Trim(), " ").ToUpperInvariant();

	/// <summary>A heading's or centred line's words, without its Fountain marks.</summary>
	public static string Words(string line) => line switch
	{
		['>', .. var inner, '<'] => inner.Trim(),
		['#', ..] => line.TrimStart('#').Trim(),
		['.', ..] => line[1..].Trim(),
		_ => line
	};

	private static void Flush(List<ScreenplayParagraph> paragraphs, List<string> lines, int first, int start)
	{
		if (lines.Count > 0)
		{
			paragraphs.Add(Classify(first, start, [.. lines]));
			lines.Clear();
		}
	}

	private static ScreenplayParagraph Classify(int line, int start, string[] lines)
	{
		var kind = KindOf(lines[0]);
		if (kind == ScreenplayParagraphKind.Direction && lines.Length > 1 && Cue(lines[0]) is { } speaker)
		{
			return new ScreenplayParagraph(line, start, ScreenplayParagraphKind.Speech, lines) { Speaker = speaker };
		}

		return new ScreenplayParagraph(line, start, kind, lines);
	}

	private static ScreenplayParagraphKind KindOf(string line) => line switch
	{
		_ when line.Length >= 2 && line.StartsWith('>') && line.EndsWith('<') => IsAct(Words(line)) ? ScreenplayParagraphKind.Act : ScreenplayParagraphKind.Centred,
		['#', '#', ..] => ScreenplayParagraphKind.Scene,
		['#', ..] => ScreenplayParagraphKind.Act,
		['.', var second, ..] when second != '.' => ScreenplayParagraphKind.Scene,
		['~', ..] => ScreenplayParagraphKind.Lyric,
		['=', ..] when line.All(static c => c == '=') && line.Length >= 3 => ScreenplayParagraphKind.PageBreak,
		['=', ..] or ['[', '[', ..] => ScreenplayParagraphKind.Note,
		['>', ..] => ScreenplayParagraphKind.Transition,
		_ when SceneHeading().IsMatch(line) => ScreenplayParagraphKind.Scene,
		_ when line.EndsWith("TO:", StringComparison.Ordinal) && !line.Any(char.IsLower) => ScreenplayParagraphKind.Transition,
		_ => ScreenplayParagraphKind.Direction
	};

	private static bool IsAct(string words) => ActHeading().IsMatch(words.ToUpperInvariant());

	// A cue in capitals, or forced with @, with any extension and dual-dialogue mark taken off.
	private static string? Cue(string line)
	{
		var cue = line.TrimEnd('^').TrimEnd();
		var forced = cue.StartsWith('@');
		cue = forced ? cue[1..] : cue;
		var bracket = cue.IndexOf('(', StringComparison.Ordinal);
		var name = (bracket >= 0 ? cue[..bracket] : cue).Trim();
		if (name.Length == 0)
		{
			return null;
		}

		return forced || (name.Any(char.IsUpper) && !name.Any(char.IsLower) && char.IsLetterOrDigit(name[0])) ? name : null;
	}

	[GeneratedRegex(@"^(?:ACT\s+(?:\d+|[IVXLCDM]+|[A-Z]+(?:[ -][A-Z]+)?))$", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex ActHeading();

	[GeneratedRegex(@"^(?:INT|EXT|EST|INT\.?/EXT|I/E)[.\s]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex SceneHeading();

	[GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Spaces();
}
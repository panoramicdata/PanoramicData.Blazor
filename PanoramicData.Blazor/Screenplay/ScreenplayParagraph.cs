namespace PanoramicData.Blazor.Screenplay;

/// <summary>A run of non-blank lines of a script.</summary>
/// <param name="Line">The number of its first line, from 1.</param>
/// <param name="Start">The offset of its first character.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Lines">Its lines, trimmed.</param>
internal sealed record ScreenplayParagraph(int Line, int Start, ScreenplayParagraphKind Kind, IReadOnlyList<string> Lines)
{
	/// <summary>Gets a speech's speaker, as written in the cue, without an extension.</summary>
	public string? Speaker { get; init; }

	/// <summary>Gets the lines a speech speaks, not counting parentheticals.</summary>
	public int SpokenLines => Kind == ScreenplayParagraphKind.Speech ? Lines.Skip(1).Count(static line => !IsParenthetical(line)) : 0;

	public static bool IsParenthetical(string line) => line.StartsWith('(') && line.EndsWith(')');
}
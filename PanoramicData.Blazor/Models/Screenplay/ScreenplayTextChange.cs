namespace PanoramicData.Blazor.Models;

/// <summary>A change to a script's text: the characters in a range are replaced with new text.</summary>
/// <param name="Start">The offset of the first character replaced.</param>
/// <param name="Length">The number of characters replaced; zero for an insertion.</param>
/// <param name="Text">The new text; empty for a deletion.</param>
public sealed record ScreenplayTextChange(int Start, int Length, string Text)
{
	/// <summary>Applies the change to a text.</summary>
	/// <param name="text">The text before the change.</param>
	/// <returns>The text after the change.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The range does not lie within the text.</exception>
	public string Apply(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		if (Start < 0 || Length < 0 || Start + Length > text.Length)
		{
			throw new ArgumentOutOfRangeException(nameof(text), $"The change at {Start} for {Length} characters lies beyond the text's {text.Length}.");
		}

		return string.Concat(text.AsSpan(0, Start), Text, text.AsSpan(Start + Length));
	}
}
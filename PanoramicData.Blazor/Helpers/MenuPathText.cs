namespace PanoramicData.Blazor.Helpers;

/// <summary>
/// The three parts a menu shows of a path it trims: the first folder and the last folder with the file name stay whole,
/// and the folders between are cut.
/// </summary>
internal readonly record struct MenuPathTextParts(string Start, string Middle, string End);

/// <summary>
/// Splits a path for <see cref="MenuTextTrimming.Path"/>.
/// </summary>
internal static class MenuPathText
{
	private static readonly char[] _separators = ['\\', '/'];

	/// <summary>
	/// Splits a path such as "D:\Source\App\Pages\Report.razor" into "D:\", "Source\App\" and "Pages\Report.razor"; null
	/// when it has no folders between its first and its last, or ends in a separator.
	/// </summary>
	internal static MenuPathTextParts? Split(string text)
	{
		if (string.IsNullOrEmpty(text) || _separators.Contains(text[^1]))
		{
			return null;
		}

		var firstName = text.AsSpan().IndexOfAnyExcept(_separators);
		var startEnd = firstName < 0 ? -1 : text.IndexOfAny(_separators, firstName);
		var last = text.LastIndexOfAny(_separators);
		var endStart = last > 0 ? text.LastIndexOfAny(_separators, last - 1) : -1;
		if (startEnd < 0 || endStart <= startEnd)
		{
			return null;
		}

		return new(text[..(startEnd + 1)], text[(startEnd + 1)..(endStart + 1)], text[(endStart + 1)..]);
	}
}

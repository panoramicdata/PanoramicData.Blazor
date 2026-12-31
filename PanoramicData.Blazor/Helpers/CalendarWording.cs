namespace PanoramicData.Blazor.Helpers;

/// <summary>
/// Fills in the wording of a <see cref="PDCalendar{TItem}"/>.
/// </summary>
internal static class CalendarWording
{
	/// <summary>
	/// Puts values into wording. Wording that is missing, or whose placeholders cannot be filled in, gives the fallback.
	/// </summary>
	/// <param name="wording">The wording the host gave, with placeholders such as "{0}".</param>
	/// <param name="fallback">The built-in wording.</param>
	/// <param name="values">The values. With none, the wording is used as it is written.</param>
	/// <returns>The text to show.</returns>
	public static string Fill(string? wording, string fallback, params object[] values)
	{
		if (wording is null || values.Length == 0)
		{
			return wording ?? Format(fallback, values);
		}

		try
		{
			return Format(wording, values);
		}
		catch (FormatException)
		{
			return Format(fallback, values);
		}
	}

	private static string Format(string wording, object[] values)
		=> values.Length == 0 ? wording : string.Format(CultureInfo.CurrentCulture, wording, values);
}

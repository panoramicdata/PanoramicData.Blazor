namespace PanoramicData.Blazor.Helpers;

/// <summary>
/// Shared default values for <see cref="PDCalendar{TItem}"/>, kept outside the generic type so that one copy
/// serves every item type.
/// </summary>
internal static class CalendarDefaults
{
	/// <summary>
	/// Gets the days treated as the weekend unless the host says otherwise.
	/// </summary>
	public static IReadOnlyCollection<DayOfWeek> WeekendDays { get; } = [DayOfWeek.Saturday, DayOfWeek.Sunday];

	/// <summary>
	/// Gets every view, in the order the view switcher offers them.
	/// </summary>
	public static IReadOnlyList<CalendarView> AllViews { get; } = [CalendarView.Month, CalendarView.Week, CalendarView.Agenda];

	/// <summary>
	/// Gets the look and wording of a calendar whose host sets none. Only ever read.
	/// </summary>
	public static PDCalendarOptions Options { get; } = new();

	/// <summary>
	/// Gets the keys the calendar acts on. The browser is told of them in advance: by the time one reaches the server it has scrolled.
	/// </summary>
	public static IReadOnlyList<string> HandledKeys { get; } = ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown", "PageUp", "PageDown", "Home", "Enter", " "];

	/// <summary>
	/// Gets the length of a day with no daylight saving change.
	/// </summary>
	public static TimeSpan StandardDay { get; } = TimeSpan.FromHours(24);

	/// <summary>
	/// Gets the first date shown. A year is left before it for the days of its week and month, and for the time zone.
	/// </summary>
	public static DateOnly FirstDate { get; } = new(2, 1, 1);

	/// <summary>
	/// Gets the last date shown, with a year left after it for the same reasons.
	/// </summary>
	public static DateOnly LastDate { get; } = new(9998, 12, 31);

	/// <summary>
	/// Gets the most days an agenda shows, about ten years.
	/// </summary>
	public static int MaxAgendaDays { get; } = 3660;

	/// <summary>
	/// Gets the .NET format of a time of day.
	/// </summary>
	public static string TimeFormat { get; } = "HH:mm";

	/// <summary>
	/// Gets the height of an hour in the week view, in pixels.
	/// </summary>
	public static double SlotHeight { get; } = 48;

	/// <summary>
	/// Gets the least height of an item in the week view, in pixels.
	/// </summary>
	public static double MinItemHeight { get; } = 22;

	/// <summary>
	/// Gets a height that can be drawn: the one given, or the fallback when it is negative or not a number.
	/// </summary>
	public static double GetUsableHeight(double height, double fallback)
		=> double.IsFinite(height) && height >= 0 ? height : fallback;

	/// <summary>
	/// Gets a time format .NET accepts. It reads a single letter as a standard format, so "H" needs a % to mean the hour.
	/// </summary>
	public static string GetUsableTimeFormat(string? format)
	{
		if (string.IsNullOrWhiteSpace(format))
		{
			return TimeFormat;
		}

		string[] candidates = [format, $"%{format}"];
		return Array.Find(candidates, IsUsableTimeFormat) ?? TimeFormat;
	}

	private static bool IsUsableTimeFormat(string format)
	{
		try
		{
			_ = DateTimeOffset.UnixEpoch.ToString(format, CultureInfo.CurrentCulture);
			return true;
		}
		catch (FormatException)
		{
			return false;
		}
	}
}

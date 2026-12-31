using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// The settings as they are used: one the host leaves null, or sets to a value that cannot be used, gives the default.
/// </summary>
public partial class PDCalendar<TItem>
{
	private string? _lastTimeFormat;
	private string _timeFormat = CalendarDefaults.TimeFormat;

	private TimeZoneInfo Zone => TimeZone ?? TimeZoneInfo.Local;

	private TimeProvider ActiveClock => Clock ?? TimeProvider.System;

	private IReadOnlyCollection<DayOfWeek> ActiveWeekendDays => WeekendDays ?? CalendarDefaults.WeekendDays;

	private IReadOnlyList<CalendarView> ActiveViews => AvailableViews ?? CalendarDefaults.AllViews;

	private double HourHeight => IsUsableHeight(SlotHeight) ? SlotHeight : CalendarDefaults.SlotHeight;

	private double LeastItemHeight => IsUsableHeight(MinItemHeight) ? MinItemHeight : CalendarDefaults.MinItemHeight;

	private static bool IsUsableHeight(double height) => double.IsFinite(height) && height >= 0;

	private void AdoptSettings()
	{
		if (TimeFormat == _lastTimeFormat)
		{
			return;
		}

		_lastTimeFormat = TimeFormat;
		_timeFormat = GetUsableTimeFormat(TimeFormat);
	}

	/// <summary>
	/// Gets a time format .NET accepts. It reads a single letter as a standard format, so "H" needs a % to mean the hour.
	/// </summary>
	private static string GetUsableTimeFormat(string? format)
	{
		if (string.IsNullOrWhiteSpace(format))
		{
			return CalendarDefaults.TimeFormat;
		}

		string[] candidates = [format, $"%{format}"];
		return Array.Find(candidates, IsUsableTimeFormat) ?? CalendarDefaults.TimeFormat;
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

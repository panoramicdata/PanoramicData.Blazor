using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// The strip above the hours of the week view, for the items <see cref="AllDaySelector"/> chooses.
/// </summary>
public partial class PDCalendar<TItem>
{
	private IReadOnlyList<CalendarBar<TItem>> _bars = [];

	private string WeekClass => JoinClasses("pdcal-week-scroll", (_bars.Count > 0, "pdcal-has-all-day"));

	private string WeekStyle
	{
		get
		{
			var height = $"max-height:{ScrollHeight}";
			return _bars.Count == 0
				? height
				: string.Create(CultureInfo.InvariantCulture, $"{height};--pdcal-all-day-rows:{_bars.Max(bar => bar.Row) + 1}");
		}
	}

	/// <summary>
	/// Takes the segments that belong in the strip, and gives the rest.
	/// </summary>
	private IReadOnlyList<CalendarSegment<TItem>> TakeBars(IReadOnlyList<CalendarSegment<TItem>> segments)
	{
		if (AllDaySelector is null)
		{
			_bars = [];
			return segments;
		}

		var chosen = segments.ToLookup(segment => Ask(nameof(AllDaySelector), () => AllDaySelector(segment.Item), false));
		_bars = CalendarLayoutEngine.ArrangeBars(chosen[true]);
		return [.. chosen[false]];
	}

	private string GetBarStyle(CalendarBar<TItem> bar)
	{
		var column = bar.FirstDate.DayNumber - _dates[0].DayNumber + 1;
		return string.Create(CultureInfo.InvariantCulture, $"grid-area:{bar.Row + 1} / {column} / auto / span {bar.DayCount}");
	}

	private string GetBarDays(CalendarBar<TItem> bar)
		=> bar.DayCount == 1 ? LongDate(bar.FirstDate) : Word(o => o.RangeText, LongDate(bar.FirstDate), LongDate(bar.LastDate));
}

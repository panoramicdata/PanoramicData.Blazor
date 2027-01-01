using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor.Demo.Pages;

/// <summary>
/// The demo's own content for the calendar: its day headings, its items and its hours.
/// </summary>
public partial class PDCalendarPage
{
	/// <summary>Gets or sets what the example does with a day's heading: nothing, "add" or "replace".</summary>
	protected string DayHeading { get; set; } = string.Empty;

	/// <summary>Gets or sets whether the items use the example's template.</summary>
	protected bool HasOwnItems { get; set; }

	/// <summary>Gets or sets whether each hour is shaded by the number of shows in it.</summary>
	protected bool HasBusyHours { get; set; }

	/// <summary>Gets or sets whether each hour has the number of shows in it.</summary>
	protected bool HasHourCounts { get; set; }

	/// <summary>Gets or sets whether the time zone is shown above the hours.</summary>
	protected bool HasCorner { get; set; }

	/// <summary>Gets or sets whether the examples fail on Wednesdays.</summary>
	protected bool FailsOnWednesdays { get; set; }

	/// <summary>Gets or sets which shows go in the all day strip: none, "long" or "repeats".</summary>
	protected string AllDay { get; set; } = string.Empty;

	/// <summary>Gets or sets whether the bars of the all day strip use the example's template.</summary>
	protected bool HasOwnBars { get; set; }

	private bool IsAllDay(Broadcast show) => show.End - show.Start >= TimeSpan.FromDays(1) || (AllDay == "repeats" && show.IsRepeat);

	/// <summary>
	/// Events that last for days, for the all day strip: every week has a few, one of them carrying on into the next.
	/// </summary>
	private static IEnumerable<Broadcast> GetLongEvents(DateOnly date)
	{
		if (date.DayOfWeek == DayOfWeek.Monday)
		{
			yield return Show("City FM", date, "Listener Poll", 9, 24 * 9);
			yield return Show("Coast Radio", date, "Charity Appeal", 36, 24 * 3.5);
			yield return Show("Specials", date, "Studio Open Days", 24 * 4, 24 * 6);
		}
	}

	private void ShowFestival()
	{
		AllDay = "long";
		Date = new DateOnly(2026, 10, 23);
		View = CalendarView.Week;
		_items = GenerateSchedule(_range.From, _range.To);
	}

	/// <summary>Gets or sets the most shows drawn side by side; 0 for any number.</summary>
	protected int MaxItemsSideBySide { get; set; }

	/// <summary>Gets or sets whether a block of shows uses the example's template.</summary>
	protected bool HasOwnBlocks { get; set; }

	/// <summary>Gets or sets whether the page handles a block being selected, rather than leaving the calendar to open the agenda.</summary>
	protected bool HandlesBlocks { get; set; } = true;

	/// <summary>Gets or sets whether the page handles "+n more" in the month view, rather than leaving the calendar to open the agenda.</summary>
	protected bool HandlesMore { get; set; }

	private EventCallback<CalendarDayItems<Broadcast>> MoreSelected
		=> HandlesMore ? EventCallback.Factory.Create<CalendarDayItems<Broadcast>>(this, OnMoreSelected) : default;

	private void OnMoreSelected(CalendarDayItems<Broadcast> day)
		=> EventManager?.Add(new Event("OnMoreSelected", new EventArgument("Date", day.Date), new EventArgument("Items", day.Segments.Count)));

	private CalendarOverlap<Broadcast>? _block;

	private EventCallback<CalendarOverlap<Broadcast>> BlockSelected
		=> HandlesBlocks ? EventCallback.Factory.Create<CalendarOverlap<Broadcast>>(this, OnOverlapSelected) : default;

	private void OnOverlapSelected(CalendarOverlap<Broadcast> block)
	{
		_block = block;
		EventManager?.Add(new Event("OnOverlapSelected", new EventArgument("Items", block.Segments.Count)));
	}

	private void UseContent(bool isUsed)
	{
		DayHeading = isUsed ? "add" : string.Empty;
		HasOwnItems = isUsed;
		HasBusyHours = isUsed;
		HasHourCounts = isUsed;
		HasCorner = isUsed;
		FailsOnWednesdays = false;
	}

	private int CountShows(DateOnly date)
		=> CountShows(CalendarMath.GetStartOfDay(date, _london), CalendarMath.GetStartOfDay(date.AddDays(1), _london));

	private int CountShows(CalendarHourSlot slot) => CountShows(slot.Start, slot.End);

	private int CountShows(DateTimeOffset from, DateTimeOffset to) => _items.Count(show => show.Start < to && show.End > from);

	private string? GetBusyCssClass(CalendarHourSlot slot)
	{
		var shows = CountShows(slot);
		return shows == 0 ? null : $"demo-cal-busy-{Math.Min(shows, 3)}";
	}

	private void FailOnWednesdays(DateOnly date)
	{
		if (FailsOnWednesdays && date.DayOfWeek == DayOfWeek.Wednesday)
		{
			throw new InvalidOperationException($"The demo's own content failed on {date:dddd d MMMM}, as it was asked to.");
		}
	}
}

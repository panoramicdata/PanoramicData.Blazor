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

	/// <summary>Gets or sets whether the examples fail on Wednesdays.</summary>
	protected bool FailsOnWednesdays { get; set; }

	private void UseContent(bool isUsed)
	{
		DayHeading = isUsed ? "add" : string.Empty;
		HasOwnItems = isUsed;
		HasBusyHours = isUsed;
		HasHourCounts = isUsed;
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

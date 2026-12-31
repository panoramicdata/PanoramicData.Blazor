namespace PanoramicData.Blazor.Models;

/// <summary>
/// What <see cref="PDCalendar{TItem}.DayHeaderTemplate"/> is given: a day of the week view whose heading is being drawn.
/// </summary>
/// <param name="Date">The day, in the calendar's time zone.</param>
/// <param name="IsToday">True when the day is today.</param>
/// <param name="DefaultContent">The heading as the calendar draws it, for a template that adds to it.</param>
public sealed record CalendarDayContext(DateOnly Date, bool IsToday, RenderFragment DefaultContent);

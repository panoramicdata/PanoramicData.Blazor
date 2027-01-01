namespace PanoramicData.Blazor.Models;

/// <summary>
/// The items of a day whose "+n more" button was selected in the month view.
/// </summary>
/// <typeparam name="TItem">The type of the calendar items.</typeparam>
/// <param name="Date">The day, in the calendar's time zone.</param>
/// <param name="Segments">The part of each item that falls on the day, those already listed included, in the order the day lists them.</param>
public sealed record CalendarDayItems<TItem>(DateOnly Date, IReadOnlyList<CalendarSegment<TItem>> Segments);

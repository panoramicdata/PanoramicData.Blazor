namespace PanoramicData.Blazor.Models;

/// <summary>
/// What <see cref="PDCalendar{TItem}.OverlapTemplate"/> is given: a block that stands for several items.
/// </summary>
/// <typeparam name="TItem">The type of the calendar items.</typeparam>
/// <param name="Overlap">The block, with the items in it.</param>
/// <param name="TimeText">The times of the block as the calendar writes them, such as "12:00 to 13:15".</param>
/// <param name="DefaultContent">The block as the calendar draws it, for a template that adds to it.</param>
public sealed record CalendarOverlapContext<TItem>(CalendarOverlap<TItem> Overlap, string TimeText, RenderFragment DefaultContent);

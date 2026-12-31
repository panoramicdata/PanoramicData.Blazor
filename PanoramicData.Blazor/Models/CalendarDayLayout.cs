namespace PanoramicData.Blazor.Models;

/// <summary>
/// How one day of the week view is drawn: the items shown on their own, and the blocks that stand for several.
/// </summary>
internal sealed record CalendarDayLayout<TItem>(
	IReadOnlyList<CalendarSegment<TItem>> Segments,
	IReadOnlyList<CalendarOverlap<TItem>> Overlaps);

namespace PanoramicData.Blazor.Models;

/// <summary>
/// What <see cref="PDCalendar{TItem}.SegmentTemplate"/> is given: the part of an item that falls on one day.
/// </summary>
/// <typeparam name="TItem">The type of the calendar item.</typeparam>
/// <param name="Segment">The part being drawn: when it starts and ends that day, and whether the item carries on from the day before or into the next.</param>
/// <param name="View">The view it is being drawn in.</param>
/// <param name="TimeText">The times of the part as the calendar writes them, such as "09:00 to 10:00" or "Until 02:00".</param>
/// <param name="DefaultContent">The item as the calendar draws it, for a template that adds to it.</param>
public sealed record CalendarItemContext<TItem>(
	CalendarSegment<TItem> Segment,
	CalendarView View,
	string TimeText,
	RenderFragment DefaultContent)
{
	/// <summary>
	/// Gets the item.
	/// </summary>
	public TItem Item => Segment.Item;
}

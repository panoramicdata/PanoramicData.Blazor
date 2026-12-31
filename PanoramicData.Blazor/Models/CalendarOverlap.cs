namespace PanoramicData.Blazor.Models;

/// <summary>
/// Items of one day that are drawn as one block in the week view, because more of them are under way at once than
/// <see cref="PDCalendar{TItem}.MaxItemsSideBySide"/> allows.
/// </summary>
/// <typeparam name="TItem">The type of the calendar items.</typeparam>
/// <param name="Date">The day, in the calendar's time zone.</param>
/// <param name="Start">When the first of the items starts that day.</param>
/// <param name="End">When the last of the items ends that day.</param>
/// <param name="Segments">The part of each item that falls on the day, in the order they start.</param>
public sealed record CalendarOverlap<TItem>(
	DateOnly Date,
	DateTimeOffset Start,
	DateTimeOffset End,
	IReadOnlyList<CalendarSegment<TItem>> Segments)
{
	/// <summary>
	/// Gets the zero-based column the block occupies among the items it overlaps in time.
	/// </summary>
	public int Column { get; init; }

	/// <summary>
	/// Gets the number of columns shared by the block and the items it overlaps.
	/// </summary>
	public int ColumnCount { get; init; } = 1;

	/// <summary>
	/// Gets the most items under way at the same moment, which can be fewer than the block holds.
	/// </summary>
	public int MostAtOnce
	{
		get
		{
			var most = 0;
			var underWay = new List<CalendarSegment<TItem>>();
			foreach (var segment in Segments)
			{
				// one with no duration is under way at the moment it starts
				underWay.RemoveAll(other => other.End <= segment.Start && other.Start < segment.Start);
				underWay.Add(segment);
				most = Math.Max(most, underWay.Count);
			}

			return most;
		}
	}
}

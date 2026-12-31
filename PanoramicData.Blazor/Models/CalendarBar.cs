namespace PanoramicData.Blazor.Models;

/// <summary>
/// An item in the all day strip of the week view, drawn as a bar across the days it covers.
/// </summary>
/// <typeparam name="TItem">The type of the calendar item.</typeparam>
/// <param name="Item">The item.</param>
/// <param name="FirstDate">The first day shown that the item falls on.</param>
/// <param name="LastDate">The last day shown that the item falls on.</param>
/// <param name="ContinuesBefore">True when the item started before the first day.</param>
/// <param name="ContinuesAfter">True when the item carries on after the last day.</param>
public sealed record CalendarBar<TItem>(
	TItem Item,
	DateOnly FirstDate,
	DateOnly LastDate,
	bool ContinuesBefore,
	bool ContinuesAfter)
{
	/// <summary>
	/// Gets the zero-based row of the strip the bar is in.
	/// </summary>
	public int Row { get; init; }

	/// <summary>
	/// Gets the number of days the bar is drawn across.
	/// </summary>
	public int DayCount => LastDate.DayNumber - FirstDate.DayNumber + 1;
}

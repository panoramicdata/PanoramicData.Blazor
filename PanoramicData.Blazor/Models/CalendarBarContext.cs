namespace PanoramicData.Blazor.Models;

/// <summary>
/// What <see cref="PDCalendar{TItem}.AllDayTemplate"/> is given: an item in the all day strip.
/// </summary>
/// <typeparam name="TItem">The type of the calendar item.</typeparam>
/// <param name="Bar">The bar: the item, the days it is drawn across, and whether the item carries on past them.</param>
/// <param name="DefaultContent">The bar as the calendar draws it, for a template that adds to it.</param>
public sealed record CalendarBarContext<TItem>(CalendarBar<TItem> Bar, RenderFragment DefaultContent)
{
	/// <summary>
	/// Gets the item.
	/// </summary>
	public TItem Item => Bar.Item;
}

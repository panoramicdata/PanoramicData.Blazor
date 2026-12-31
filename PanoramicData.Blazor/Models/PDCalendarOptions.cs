namespace PanoramicData.Blazor.Models;

/// <summary>
/// How the buttons of a <see cref="PDCalendar{TItem}"/> look, and every word it shows. The defaults reproduce its own look.
/// </summary>
/// <remarks>
/// Set for one calendar through <see cref="PDCalendar{TItem}.Options"/>, or for every calendar in an app through
/// <see cref="PanoramicDataBlazorOptions.Calendar"/>. A calendar's own options replace the app's rather than adding to
/// them: to change one thing, inject the app's <see cref="PDCalendarOptions"/> and use <c>with</c>. A button's CSS class
/// replaces its built-in look. The names of days and months come from the current culture. Wording whose placeholders
/// cannot be filled in, such as "{0" or "{5}", is shown as the default instead.
/// </remarks>
public record PDCalendarOptions
{
	/// <summary>Gets or sets the CSS class of the button that goes back.</summary>
	public string PreviousCssClass { get; set; } = "btn btn-outline-secondary";

	/// <summary>Gets or sets the icon CSS class of the button that goes back. Empty shows its wording instead.</summary>
	public string PreviousIconCssClass { get; set; } = "fas fa-chevron-left";

	/// <summary>Gets or sets the CSS class of the button that goes forward.</summary>
	public string NextCssClass { get; set; } = "btn btn-outline-secondary";

	/// <summary>Gets or sets the icon CSS class of the button that goes forward. Empty shows its wording instead.</summary>
	public string NextIconCssClass { get; set; } = "fas fa-chevron-right";

	/// <summary>Gets or sets the CSS class of the button that goes to today.</summary>
	public string TodayCssClass { get; set; } = "btn btn-sm btn-outline-secondary";

	/// <summary>Gets or sets the icon CSS class of the button that goes to today.</summary>
	public string TodayIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the button of each view that is not shown.</summary>
	public string ViewCssClass { get; set; } = "btn btn-outline-secondary";

	/// <summary>Gets or sets the CSS class of the button of the view that is shown.</summary>
	public string SelectedViewCssClass { get; set; } = "btn btn-secondary active";

	/// <summary>Gets or sets the icon CSS class of the month view's button.</summary>
	public string MonthIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the icon CSS class of the week view's button.</summary>
	public string WeekIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the icon CSS class of the agenda view's button.</summary>
	public string AgendaIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the month view's button that shows the rest of a day's items.</summary>
	public string MoreCssClass { get; set; } = "pdcal-more";

	/// <summary>Gets or sets the icon CSS class of the month view's button that shows the rest of a day's items.</summary>
	public string MoreIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the text beside a button's icon. Use "visually-hidden" to show only the icon.</summary>
	public string ButtonTextCssClass { get; set; } = "ms-1";

	/// <summary>Gets or sets the icon CSS class of the spinner shown while items are loading.</summary>
	public string LoadingIconCssClass { get; set; } = "fas fa-4x fa-spin fa-circle-notch";

	// Wording that is shown

	/// <summary>Gets or sets the text of the button that goes to today, also shown beside today in the agenda.</summary>
	public string TodayText { get; set; } = "Today";

	/// <summary>Gets or sets the text of the month view's button.</summary>
	public string MonthText { get; set; } = "Month";

	/// <summary>Gets or sets the text of the week view's button.</summary>
	public string WeekText { get; set; } = "Week";

	/// <summary>Gets or sets the text of the agenda view's button.</summary>
	public string AgendaText { get; set; } = "Agenda";

	/// <summary>Gets or sets the hover text of the button that goes back in the month view.</summary>
	public string PreviousMonthText { get; set; } = "Previous month";

	/// <summary>Gets or sets the hover text of the button that goes back in the week view.</summary>
	public string PreviousWeekText { get; set; } = "Previous week";

	/// <summary>Gets or sets the hover text of the button that goes back in the agenda. {0} is the number of days.</summary>
	public string PreviousDaysText { get; set; } = "Previous {0} days";

	/// <summary>Gets or sets the hover text of the button that goes forward in the month view.</summary>
	public string NextMonthText { get; set; } = "Next month";

	/// <summary>Gets or sets the hover text of the button that goes forward in the week view.</summary>
	public string NextWeekText { get; set; } = "Next week";

	/// <summary>Gets or sets the hover text of the button that goes forward in the agenda. {0} is the number of days.</summary>
	public string NextDaysText { get; set; } = "Next {0} days";

	/// <summary>Gets or sets the text of the button that shows the rest of a day's items. {0} is how many there are.</summary>
	public string MoreText { get; set; } = "+{0} more";

	/// <summary>Gets or sets the text of a block that stands for several items. {0} is how many it holds.</summary>
	public string OverlapText { get; set; } = "{0} items";

	/// <summary>Gets or sets the text of an agenda with no items. A calendar's own <see cref="PDCalendar{TItem}.EmptyText"/> wins over it.</summary>
	public string NoItemsText { get; set; } = "No items";

	/// <summary>Gets or sets the time shown for an item that lasts all day.</summary>
	public string AllDayText { get; set; } = "All day";

	/// <summary>Gets or sets the time shown for an item that began on an earlier day. {0} is when it ends.</summary>
	public string UntilText { get; set; } = "Until {0}";

	/// <summary>Gets or sets the time shown for an item that ends on a later day. {0} is when it starts.</summary>
	public string FromText { get; set; } = "From {0}";

	/// <summary>Gets or sets the text of a range of times or dates. {0} is the first and {1} the last.</summary>
	public string RangeText { get; set; } = "{0} to {1}";

	/// <summary>Gets or sets the note on a day when the clocks change. {0} is the hours it has.</summary>
	public string DayLengthText { get; set; } = "{0} hours";

	// Wording for screen readers

	/// <summary>Gets or sets the calendar's name. A calendar's own <see cref="PDCalendar{TItem}.AriaLabel"/> wins over it.</summary>
	public string CalendarLabel { get; set; } = "Calendar";

	/// <summary>Gets or sets the name of the toolbar. {0} is the calendar's name.</summary>
	public string ToolbarLabel { get; set; } = "{0} navigation";

	/// <summary>Gets or sets the name of the group of view buttons.</summary>
	public string ViewsLabel { get; set; } = "View";

	/// <summary>Gets or sets the name of the column of hours.</summary>
	public string HoursLabel { get; set; } = "Time";

	/// <summary>Gets or sets how a day with one item is described.</summary>
	public string OneItemLabel { get; set; } = "1 item";

	/// <summary>Gets or sets how a day with any other number of items is described. {0} is the number.</summary>
	public string ItemsLabel { get; set; } = "{0} items";

	/// <summary>Gets or sets the description of the button that shows the rest of a day's items. {0} is all its items and {1} the day.</summary>
	public string MoreLabel { get; set; } = "Show all {0} items on {1}";

	/// <summary>Gets or sets the word added to the description of today.</summary>
	public string TodayLabel { get; set; } = "today";

	/// <summary>Gets or sets the word added to the description of an item that cannot be selected.</summary>
	public string UnavailableLabel { get; set; } = "unavailable";

	/// <summary>Gets or sets the description of an hour the clocks skip.</summary>
	public string NoSuchHourLabel { get; set; } = "this hour does not occur on this day";
}

namespace PanoramicData.Blazor.Demo.Pages;

/// <summary>
/// The buttons and wording that the demo's settings change.
/// </summary>
public partial class PDCalendarPage
{
	private static readonly string[] _groups = ["Calendar", "Content", "All Day", "Overlaps", "Buttons", "Wording", "Highlight", "Colours and Sizes", "Loading"];

	private readonly HashSet<string> _openGroups = [];

	private static readonly Setting[] _buttonSettings =
	[
		new(nameof(PDCalendarOptions.PreviousCssClass), o => o.PreviousCssClass, (o, value) => o.PreviousCssClass = value) { Choices = ["btn btn-outline-secondary", "btn btn-secondary", "btn btn-primary", "btn btn-link text-decoration-none"] },
		new(nameof(PDCalendarOptions.PreviousIconCssClass), o => o.PreviousIconCssClass, (o, value) => o.PreviousIconCssClass = value) { Choices = ["fas fa-chevron-left", "fas fa-arrow-left", "fas fa-caret-left", ""] },
		new(nameof(PDCalendarOptions.NextCssClass), o => o.NextCssClass, (o, value) => o.NextCssClass = value) { Choices = ["btn btn-outline-secondary", "btn btn-secondary", "btn btn-primary", "btn btn-link text-decoration-none"] },
		new(nameof(PDCalendarOptions.NextIconCssClass), o => o.NextIconCssClass, (o, value) => o.NextIconCssClass = value) { Choices = ["fas fa-chevron-right", "fas fa-arrow-right", "fas fa-caret-right", ""] },
		new(nameof(PDCalendarOptions.TodayCssClass), o => o.TodayCssClass, (o, value) => o.TodayCssClass = value) { Choices = ["btn btn-sm btn-outline-secondary", "btn btn-sm btn-secondary", "btn btn-sm btn-primary", "btn btn-sm btn-link text-decoration-none"] },
		new(nameof(PDCalendarOptions.TodayIconCssClass), o => o.TodayIconCssClass, (o, value) => o.TodayIconCssClass = value) { Choices = ["", "fas fa-calendar-day", "fas fa-bullseye"] },
		new(nameof(PDCalendarOptions.ViewCssClass), o => o.ViewCssClass, (o, value) => o.ViewCssClass = value) { Choices = ["btn btn-outline-secondary", "btn btn-secondary", "btn btn-primary", "btn btn-link text-decoration-none"] },
		new(nameof(PDCalendarOptions.SelectedViewCssClass), o => o.SelectedViewCssClass, (o, value) => o.SelectedViewCssClass = value) { Choices = ["btn btn-secondary active", "btn btn-primary active", "btn btn-outline-primary active", "btn btn-link fw-bold"] },
		new(nameof(PDCalendarOptions.MonthIconCssClass), o => o.MonthIconCssClass, (o, value) => o.MonthIconCssClass = value) { Choices = ["", "fas fa-calendar-alt", "fas fa-th"] },
		new(nameof(PDCalendarOptions.WeekIconCssClass), o => o.WeekIconCssClass, (o, value) => o.WeekIconCssClass = value) { Choices = ["", "fas fa-calendar-week", "fas fa-columns"] },
		new(nameof(PDCalendarOptions.AgendaIconCssClass), o => o.AgendaIconCssClass, (o, value) => o.AgendaIconCssClass = value) { Choices = ["", "fas fa-list-ul", "fas fa-stream"] },
		new(nameof(PDCalendarOptions.MoreCssClass), o => o.MoreCssClass, (o, value) => o.MoreCssClass = value) { Choices = ["pdcal-more", "btn btn-sm btn-link p-0", "badge rounded-pill text-bg-primary border-0"] },
		new(nameof(PDCalendarOptions.MoreIconCssClass), o => o.MoreIconCssClass, (o, value) => o.MoreIconCssClass = value) { Choices = ["", "fas fa-chevron-down", "fas fa-ellipsis-h"] },
		new(nameof(PDCalendarOptions.ButtonTextCssClass), o => o.ButtonTextCssClass, (o, value) => o.ButtonTextCssClass = value) { Choices = ["ms-1", "ms-2 fw-semibold", "visually-hidden"] },
	];

	private static readonly Setting[] _wordingSettings =
	[
		new(nameof(PDCalendarOptions.TodayText), o => o.TodayText, (o, value) => o.TodayText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.MonthText), o => o.MonthText, (o, value) => o.MonthText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.WeekText), o => o.WeekText, (o, value) => o.WeekText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.AgendaText), o => o.AgendaText, (o, value) => o.AgendaText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.MoreText), o => o.MoreText, (o, value) => o.MoreText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.AllDayText), o => o.AllDayText, (o, value) => o.AllDayText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.UntilText), o => o.UntilText, (o, value) => o.UntilText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.FromText), o => o.FromText, (o, value) => o.FromText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.RangeText), o => o.RangeText, (o, value) => o.RangeText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.DayLengthText), o => o.DayLengthText, (o, value) => o.DayLengthText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.OverlapText), o => o.OverlapText, (o, value) => o.OverlapText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.NoItemsText), o => o.NoItemsText, (o, value) => o.NoItemsText = value) { IsShown = true },
		new(nameof(PDCalendarOptions.PreviousMonthText), o => o.PreviousMonthText, (o, value) => o.PreviousMonthText = value),
		new(nameof(PDCalendarOptions.PreviousWeekText), o => o.PreviousWeekText, (o, value) => o.PreviousWeekText = value),
		new(nameof(PDCalendarOptions.PreviousDaysText), o => o.PreviousDaysText, (o, value) => o.PreviousDaysText = value),
		new(nameof(PDCalendarOptions.NextMonthText), o => o.NextMonthText, (o, value) => o.NextMonthText = value),
		new(nameof(PDCalendarOptions.NextWeekText), o => o.NextWeekText, (o, value) => o.NextWeekText = value),
		new(nameof(PDCalendarOptions.NextDaysText), o => o.NextDaysText, (o, value) => o.NextDaysText = value),
		new(nameof(PDCalendarOptions.CalendarLabel), o => o.CalendarLabel, (o, value) => o.CalendarLabel = value),
		new(nameof(PDCalendarOptions.ToolbarLabel), o => o.ToolbarLabel, (o, value) => o.ToolbarLabel = value),
		new(nameof(PDCalendarOptions.ViewsLabel), o => o.ViewsLabel, (o, value) => o.ViewsLabel = value),
		new(nameof(PDCalendarOptions.HoursLabel), o => o.HoursLabel, (o, value) => o.HoursLabel = value),
		new(nameof(PDCalendarOptions.OneItemLabel), o => o.OneItemLabel, (o, value) => o.OneItemLabel = value),
		new(nameof(PDCalendarOptions.ItemsLabel), o => o.ItemsLabel, (o, value) => o.ItemsLabel = value),
		new(nameof(PDCalendarOptions.MoreLabel), o => o.MoreLabel, (o, value) => o.MoreLabel = value),
		new(nameof(PDCalendarOptions.TodayLabel), o => o.TodayLabel, (o, value) => o.TodayLabel = value),
		new(nameof(PDCalendarOptions.UnavailableLabel), o => o.UnavailableLabel, (o, value) => o.UnavailableLabel = value),
		new(nameof(PDCalendarOptions.NoSuchHourLabel), o => o.NoSuchHourLabel, (o, value) => o.NoSuchHourLabel = value),
	];

	private static readonly PDCalendarOptions _iconsAndText = new()
	{
		TodayIconCssClass = "fas fa-calendar-day",
		MonthIconCssClass = "fas fa-calendar-alt",
		WeekIconCssClass = "fas fa-calendar-week",
		AgendaIconCssClass = "fas fa-list-ul"
	};

	private static readonly (string Name, PDCalendarOptions Look)[] _looks =
	[
		("As It Comes", new()),
		("Icons and Text", _iconsAndText),
		("Icons Only", _iconsAndText with { ButtonTextCssClass = "visually-hidden" }),
		("Filled", _iconsAndText with
		{
			PreviousCssClass = "btn btn-secondary",
			NextCssClass = "btn btn-secondary",
			TodayCssClass = "btn btn-sm btn-primary",
			ViewCssClass = "btn btn-secondary",
			SelectedViewCssClass = "btn btn-primary active"
		})
	];

	/// <summary>Gets the look of the buttons and the wording. An app would set only what it changes.</summary>
	protected PDCalendarOptions Options { get; } = new();

	private void ToggleGroup(string group)
	{
		if (!_openGroups.Remove(group))
		{
			_openGroups.Add(group);
		}
	}

	private void Copy(Setting[] settings, PDCalendarOptions from)
	{
		foreach (var setting in settings)
		{
			setting.Set(Options, setting.Get(from));
		}
	}

	private sealed record Setting(string Name, Func<PDCalendarOptions, string> Get, Action<PDCalendarOptions, string> Set)
	{
		public string[] Choices { get; init; } = [];

		public bool IsShown { get; init; }
	}
}

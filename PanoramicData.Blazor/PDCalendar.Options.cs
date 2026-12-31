using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// The look of the calendar's buttons, and its wording: from <see cref="Options"/>, then the app-wide options.
/// </summary>
public partial class PDCalendar<TItem>
{
	private bool _hasOwnEmptyText;
	private bool _hasOwnAriaLabel;
	private PDCalendarOptions _appOptions = CalendarDefaults.Options;

	[Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

	/// <summary>
	/// Gets or sets how this calendar's buttons look, and its wording. Unset uses the app-wide options, set through
	/// <see cref="Extensions.ServiceExtensions.AddPanoramicDataBlazor(IServiceCollection, Action{PanoramicDataBlazorOptions})"/>.
	/// </summary>
	[Parameter] public PDCalendarOptions? Options { get; set; }

	private PDCalendarOptions CurrentOptions => Options ?? _appOptions;

	private string CalendarName => _hasOwnAriaLabel ? AriaLabel : Word(o => o.CalendarLabel);

	private string EmptyWording => _hasOwnEmptyText ? EmptyText : Word(o => o.NoItemsText);

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters)
	{
		_hasOwnEmptyText |= parameters.TryGetValue<string>(nameof(EmptyText), out _);
		_hasOwnAriaLabel |= parameters.TryGetValue<string>(nameof(AriaLabel), out _);
		return base.SetParametersAsync(parameters);
	}

	/// <inheritdoc />
	protected override void OnInitialized()
		=> _appOptions = ServiceProvider.GetService(typeof(PDCalendarOptions)) as PDCalendarOptions ?? _appOptions;

	/// <summary>
	/// Gets one piece of the wording with its values filled in.
	/// </summary>
	private string Word(Func<PDCalendarOptions, string> choose, params object[] values)
		=> CalendarWording.Fill(choose(CurrentOptions), choose(CalendarDefaults.Options), values);

	private string GetItemLabel(TItem item, string when)
	{
		var label = $"{GetItemTitle(item)}, {when}";
		return IsItemDisabled(item) ? $"{label}, {Word(o => o.UnavailableLabel)}" : label;
	}

	private string GetPreviousText()
	{
		return _view switch
		{
			CalendarView.Month => Word(o => o.PreviousMonthText),
			CalendarView.Week => Word(o => o.PreviousWeekText),
			_ => Word(o => o.PreviousDaysText, Math.Max(1, AgendaDays))
		};
	}

	private string GetNextText()
	{
		return _view switch
		{
			CalendarView.Month => Word(o => o.NextMonthText),
			CalendarView.Week => Word(o => o.NextWeekText),
			_ => Word(o => o.NextDaysText, Math.Max(1, AgendaDays))
		};
	}

	private (string Text, string IconCssClass) GetViewLook(CalendarView view)
	{
		return view switch
		{
			CalendarView.Month => (Word(o => o.MonthText), CurrentOptions.MonthIconCssClass),
			CalendarView.Week => (Word(o => o.WeekText), CurrentOptions.WeekIconCssClass),
			_ => (Word(o => o.AgendaText), CurrentOptions.AgendaIconCssClass)
		};
	}

	/// <summary>
	/// Gets the hover text of a button that has an icon, as its text may be hidden.
	/// </summary>
	private static string? GetHoverText(string? iconCssClass, string text)
		=> string.IsNullOrWhiteSpace(iconCssClass) ? null : text;
}

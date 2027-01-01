using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// Displays items that have a start and an end in time on a calendar, as a month grid, a week time grid
/// or an agenda list, with navigation, selection and keyboard support.
/// </summary>
/// <typeparam name="TItem">The type of the items shown on the calendar.</typeparam>
/// <remarks>
/// The component is generic: it reads everything it needs from an item through selector delegates, so any
/// type can be shown without converting it to a calendar model. Which day and hour an item falls in is
/// decided by <see cref="TimeZone"/>, including on the days the clocks change, when the week view shows 23
/// or 25 hours. The date arithmetic lives in <see cref="CalendarMath"/> and the layout in
/// <see cref="CalendarLayoutEngine"/> and <see cref="CalendarTimeAxis"/>, all of which can be used and
/// tested on their own. JavaScript is used only to keep the keys the calendar
/// handles from scrolling the page, and to scroll to <see cref="ScrollToHour"/>.
/// When the application gives an <see cref="ExceptionHandler"/>, a failure in its own selectors, item template or events is
/// passed to it rather than ending the Blazor circuit.
/// </remarks>
public partial class PDCalendar<TItem> : IAsyncDisposable, IHandleEvent
{
	private readonly string _id = $"pdcal-{ComponentIdSequence.Next()}";

	private bool _initialised;
	private bool _disposed;
	private DateOnly _date;
	private DateOnly? _lastDateParameter;
	private CalendarView _view;
	private CalendarView _lastViewParameter;
	private TItem? _selected;
	private TItem? _lastSelectedParameter;
	private (DateTimeOffset From, DateTimeOffset To)? _lastRange;
	private int _focusedRow;
	private bool _scrollPending;
	private bool _revealPending;
	private DateOnly _today;
	private string? _lastTimeFormat;
	private string _timeFormat = CalendarDefaults.TimeFormat;

	private IReadOnlyList<DateOnly> _dates = [];
	private IReadOnlyList<IReadOnlyList<DateOnly>> _weeks = [];
	private Dictionary<DateOnly, IReadOnlyList<CalendarSegment<TItem>>> _segmentsByDate = [];
	private Dictionary<DateOnly, IReadOnlyList<CalendarOverlap<TItem>>> _overlapsByDate = [];
	private CalendarTimeAxis? _axis;

	private ITimer? _timer;
	private TimeProvider? _timerClock;
	private IJSObjectReference? _commonModule;

	/// <summary>Gets or sets the JavaScript runtime, used for the keys the calendar handles and to scroll to <see cref="ScrollToHour"/>.</summary>
	[Inject] public IJSRuntime JSRuntime { get; set; } = null!;

	/// <summary>Gets or sets the items to show. Only the items within the visible range are laid out, so a host may supply just those (see <see cref="OnVisibleRangeChanged"/>).</summary>
	[Parameter] public IEnumerable<TItem>? Items { get; set; }

	/// <summary>Gets or sets the function returning the instant an item starts. Required for items to be shown.</summary>
	[Parameter] public Func<TItem, DateTimeOffset>? StartSelector { get; set; }

	/// <summary>Gets or sets the function returning the instant an item ends. Required for items to be shown; an end before the start is treated as the start.</summary>
	[Parameter] public Func<TItem, DateTimeOffset>? EndSelector { get; set; }

	/// <summary>Gets or sets the function returning the title of an item. When not supplied, the item's ToString is used.</summary>
	[Parameter] public Func<TItem, string>? TitleSelector { get; set; }

	/// <summary>Gets or sets the function returning a key that identifies an item, used to recognise the selected item when items are reloaded as new instances. When not supplied, items are compared with their own equality.</summary>
	[Parameter] public Func<TItem, object>? KeySelector { get; set; }

	/// <summary>Gets or sets the function returning extra CSS classes for an item.</summary>
	[Parameter] public Func<TItem, string?>? CssClassSelector { get; set; }

	/// <summary>Gets or sets the function returning the hover text for an item. When not supplied, the title and times are used.</summary>
	[Parameter] public Func<TItem, string?>? TooltipSelector { get; set; }

	/// <summary>Gets or sets the function deciding whether an item is disabled. A disabled item is shown but cannot be selected.</summary>
	[Parameter] public Func<TItem, bool>? IsDisabledSelector { get; set; }

	/// <summary>Gets or sets an optional template for the content of an item, replacing the default title and time.</summary>
	[Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

	/// <summary>
	/// Gets or sets the template for the content of an item, given the part of it that is being drawn. An item that crosses
	/// midnight has a part on each day. Used rather than <see cref="ItemTemplate"/> when both are set.
	/// </summary>
	[Parameter] public RenderFragment<CalendarItemContext<TItem>>? SegmentTemplate { get; set; }

	/// <summary>
	/// Gets or sets the template for the heading of each day in the week view. The heading's height is the CSS variable
	/// <c>--pd-calendar-header-height</c>, 3.25rem unless set.
	/// </summary>
	[Parameter] public RenderFragment<CalendarDayContext>? DayHeaderTemplate { get; set; }

	/// <summary>Gets or sets what is shown in the corner of the week view, above the hours, such as the time zone they are in.</summary>
	[Parameter] public RenderFragment? CornerTemplate { get; set; }

	/// <summary>
	/// Gets or sets the template for the content of each hour of each day in the week view, drawn behind the items. What does not fit in the hour is cut off.
	/// </summary>
	[Parameter] public RenderFragment<CalendarHourSlot>? SlotTemplate { get; set; }

	/// <summary>
	/// Gets or sets the function returning extra CSS classes for each hour of each day in the week view, for example to set <c>--pd-calendar-slot-bg</c>.
	/// </summary>
	[Parameter] public Func<CalendarHourSlot, string?>? SlotCssClassSelector { get; set; }

	/// <summary>
	/// Gets or sets the function choosing the items drawn in a strip above the hours of the week view, each as a bar across
	/// the days it covers, rather than in the hours. Without one, or with nothing to put in it, there is no strip.
	/// </summary>
	[Parameter] public Func<TItem, bool>? AllDaySelector { get; set; }

	/// <summary>Gets or sets the template for the content of a bar in the strip above the hours (see <see cref="AllDaySelector"/>).</summary>
	[Parameter] public RenderFragment<CalendarBarContext<TItem>>? AllDayTemplate { get; set; }

	/// <summary>
	/// Gets or sets the most items drawn side by side in the week view. Where more are under way at once, they are drawn as
	/// one block that can be selected. The default, 0, sets no limit.
	/// </summary>
	[Parameter] public int MaxItemsSideBySide { get; set; }

	/// <summary>Gets or sets the template for the content of a block that stands for several items (see <see cref="MaxItemsSideBySide"/>).</summary>
	[Parameter] public RenderFragment<CalendarOverlapContext<TItem>>? OverlapTemplate { get; set; }

	/// <summary>
	/// Gets or sets the callback raised when the user selects a block that stands for several items. Without one, the day's
	/// agenda is opened, when <see cref="AvailableViews"/> has it.
	/// </summary>
	[Parameter] public EventCallback<CalendarOverlap<TItem>> OnOverlapSelected { get; set; }

	/// <summary>Gets or sets the time zone that decides which day and hour an item falls in. The default is the local time zone.</summary>
	[Parameter] public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Local;

	/// <summary>Gets or sets the clock used for today and the current time indicator. The default is the system clock.</summary>
	[Parameter] public TimeProvider Clock { get; set; } = TimeProvider.System;

	/// <summary>Gets or sets the focused date, which decides the period shown. When null, today is used.</summary>
	[Parameter] public DateOnly? Date { get; set; }

	/// <summary>Gets or sets the callback raised when the focused date changes, supporting two-way binding.</summary>
	[Parameter] public EventCallback<DateOnly?> DateChanged { get; set; }

	/// <summary>Gets or sets the view shown.</summary>
	[Parameter] public CalendarView View { get; set; } = CalendarView.Month;

	/// <summary>Gets or sets the callback raised when the view changes, supporting two-way binding.</summary>
	[Parameter] public EventCallback<CalendarView> ViewChanged { get; set; }

	/// <summary>Gets or sets the views offered by the view switcher, in order.</summary>
	[Parameter] public IReadOnlyList<CalendarView> AvailableViews { get; set; } = CalendarDefaults.AllViews;

	/// <summary>Gets or sets the day on which weeks start. The default is Monday.</summary>
	[Parameter] public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;

	/// <summary>Gets or sets the selected item.</summary>
	[Parameter] public TItem? SelectedItem { get; set; }

	/// <summary>Gets or sets the callback raised when the selected item changes, supporting two-way binding.</summary>
	[Parameter] public EventCallback<TItem?> SelectedItemChanged { get; set; }

	/// <summary>Gets or sets the callback raised when the user selects an item by clicking it or pressing Enter on it.</summary>
	[Parameter] public EventCallback<TItem> OnItemSelected { get; set; }

	/// <summary>Gets or sets the callback raised when the user double clicks an item.</summary>
	[Parameter] public EventCallback<TItem> OnItemDoubleClick { get; set; }

	/// <summary>Gets or sets the callback raised when the user selects an empty hour slot or a day, giving the instant the slot or day starts.</summary>
	[Parameter] public EventCallback<DateTimeOffset> OnSlotSelected { get; set; }

	/// <summary>Gets or sets the callback raised whenever the visible range changes, including when first shown, so that a host can load items lazily. The range runs from the start of the first visible day to the start of the day after the last.</summary>
	[Parameter] public EventCallback<(DateTimeOffset From, DateTimeOffset To)> OnVisibleRangeChanged { get; set; }

	/// <summary>Gets or sets a value indicating whether items are loading, which shows the busy overlay.</summary>
	[Parameter] public bool IsLoading { get; set; }

	/// <summary>Gets or sets what is shown over the calendar while items are loading, in place of the spinner.</summary>
	[Parameter] public RenderFragment? LoadingTemplate { get; set; }

	/// <summary>Gets or sets a value indicating whether the week view draws a line at the current time, refreshed every minute.</summary>
	[Parameter] public bool NowIndicator { get; set; } = true;

	/// <summary>Gets or sets the earliest date that can be shown or navigated to.</summary>
	[Parameter] public DateOnly? MinDate { get; set; }

	/// <summary>Gets or sets the latest date that can be shown or navigated to.</summary>
	[Parameter] public DateOnly? MaxDate { get; set; }

	/// <summary>Gets or sets the function returning extra CSS classes for a day.</summary>
	[Parameter] public Func<DateOnly, string?>? DayCssClassSelector { get; set; }

	/// <summary>Gets or sets a value indicating whether weekend days are shaded.</summary>
	[Parameter] public bool ShadeWeekends { get; set; } = true;

	/// <summary>Gets or sets the days treated as the weekend. The default is Saturday and Sunday.</summary>
	[Parameter] public IReadOnlyCollection<DayOfWeek> WeekendDays { get; set; } = CalendarDefaults.WeekendDays;

	/// <summary>Gets or sets the most items listed in a day of the month view before a "+n more" button is shown, which opens that day's agenda.</summary>
	[Parameter] public int MaxItemsPerDay { get; set; } = 3;

	/// <summary>Gets or sets where an item comes in a day of the month view, lowest first, so that what matters is not left behind "+n more". Items in the same place stay in time order, as every item does when this is null. The other views are always in time order.</summary>
	[Parameter] public Func<TItem, int>? MonthOrderSelector { get; set; }

	/// <summary>
	/// Gets or sets the callback raised when the user selects the "+n more" button of a day in the month view, giving
	/// every item of that day. Without one, that day's agenda is opened.
	/// </summary>
	[Parameter] public EventCallback<CalendarDayItems<TItem>> OnMoreSelected { get; set; }

	/// <summary>Gets or sets the number of days listed by the agenda view, starting at the focused date.</summary>
	[Parameter] public int AgendaDays { get; set; } = 7;

	/// <summary>Gets or sets the first local hour shown by the week view, from 0 to 23.</summary>
	[Parameter] public int FirstVisibleHour { get; set; }

	/// <summary>Gets or sets the local hour at which the week view stops, from 1 to 24.</summary>
	[Parameter] public int LastVisibleHour { get; set; } = 24;

	/// <summary>Gets or sets the height in pixels of one hour of the week view.</summary>
	[Parameter] public double SlotHeight { get; set; } = CalendarDefaults.SlotHeight;

	/// <summary>Gets or sets the smallest height in pixels at which an item is drawn in the week view, so that short items stay clickable.</summary>
	[Parameter] public double MinItemHeight { get; set; } = CalendarDefaults.MinItemHeight;

	/// <summary>Gets or sets the space in pixels left between items in the week view, and between them and the lines of their day. An item is never drawn smaller than <see cref="MinItemHeight"/> for it.</summary>
	[Parameter] public double ItemGap { get; set; }

	/// <summary>Gets or sets the CSS maximum height of the scrolling area of the week view.</summary>
	[Parameter] public string ScrollHeight { get; set; } = "36rem";

	/// <summary>Gets or sets the local hour the week view scrolls to when it is shown. When null, no scrolling is done.</summary>
	[Parameter] public int? ScrollToHour { get; set; }

	/// <summary>Gets or sets the .NET format string used for times.</summary>
	[Parameter] public string TimeFormat { get; set; } = CalendarDefaults.TimeFormat;

	/// <summary>Gets or sets a value indicating whether the toolbar is shown at all.</summary>
	[Parameter] public bool ShowToolbar { get; set; } = true;

	/// <summary>Gets or sets a value indicating whether the toolbar shows the previous and next buttons.</summary>
	[Parameter] public bool ShowNavigation { get; set; } = true;

	/// <summary>Gets or sets a value indicating whether the toolbar shows the today button.</summary>
	[Parameter] public bool ShowToday { get; set; } = true;

	/// <summary>Gets or sets a value indicating whether the toolbar shows the title of the visible period.</summary>
	[Parameter] public bool ShowTitle { get; set; } = true;

	/// <summary>Gets or sets a value indicating whether the toolbar shows the view switcher.</summary>
	[Parameter] public bool ShowViewSwitcher { get; set; } = true;

	/// <summary>Gets or sets the text shown by the agenda view when there are no items. Unset uses <see cref="PDCalendarOptions.NoItemsText"/>.</summary>
	[Parameter] public string EmptyText { get; set; } = "No items";

	/// <summary>Gets or sets the accessible label of the calendar. Unset uses <see cref="PDCalendarOptions.CalendarLabel"/>.</summary>
	[Parameter] public string AriaLabel { get; set; } = "Calendar";

	/// <summary>Gets or sets extra CSS classes for the outermost element.</summary>
	[Parameter] public string? CssClass { get; set; }

	/// <summary>
	/// Gets or sets a delegate called with a failure in the host's own code: a selector, the item template or an event. The rest of the calendar
	/// is still shown, and each kind of failure is passed on once. Without a delegate, such a failure is thrown.
	/// </summary>
	[Parameter] public EventCallback<Exception> ExceptionHandler { get; set; }

	/// <summary>Gets the unique identifier of the outermost element.</summary>
	public string Id => _id;

	/// <summary>Gets the focused date currently shown.</summary>
	public DateOnly CurrentDate => _date;

	/// <summary>Gets the view currently shown.</summary>
	public CalendarView CurrentView => _view;

	/// <summary>Gets the item currently selected, if any.</summary>
	public TItem? CurrentSelection => _selected;

	/// <summary>Gets the range of time currently shown, from the start of the first day to the start of the day after the last.</summary>
	public (DateTimeOffset From, DateTimeOffset To) VisibleRange
		=> CalendarMath.GetVisibleRange(_view, _date, FirstDayOfWeek, AgendaDays, Zone);

	/// <summary>Gets the title of the visible period, such as "October 2026" or "12 to 18 Oct 2026".</summary>
	public string Title => CalendarMath.GetTitle(_view, _date, FirstDayOfWeek, AgendaDays, CultureInfo.CurrentCulture, CurrentOptions.RangeText);

	/// <summary>Gets or sets the scrolling element of the week view, set by the markup.</summary>
	protected ElementReference ScrollElement { get; set; }

	private DateOnly Today => CalendarMath.GetDate(ActiveClock.GetUtcNow(), Zone);

	// The settings as they are used: one the host leaves null, or cannot be drawn, gives the default.
	private TimeZoneInfo Zone => TimeZone ?? TimeZoneInfo.Local;

	private TimeProvider ActiveClock => Clock ?? TimeProvider.System;

	private IReadOnlyCollection<DayOfWeek> ActiveWeekendDays => WeekendDays ?? CalendarDefaults.WeekendDays;

	private IReadOnlyList<CalendarView> ActiveViews => AvailableViews ?? CalendarDefaults.AllViews;

	private double HourHeight => CalendarDefaults.GetUsableHeight(SlotHeight, CalendarDefaults.SlotHeight);

	private double LeastItemHeight => CalendarDefaults.GetUsableHeight(MinItemHeight, CalendarDefaults.MinItemHeight);

	/// <inheritdoc />
	protected override async Task OnParametersSetAsync()
	{
		_today = Today;
		AdoptSettings();
		AdoptParameters();
		_initialised = true;

		_date = CalendarMath.Clamp(_date, MinDate, MaxDate);
		EnsureTimer();
		BuildView();

		await RaiseVisibleRangeChangedAsync().ConfigureAwait(true);
	}

	private void AdoptSettings()
	{
		if (TimeFormat != _lastTimeFormat)
		{
			_lastTimeFormat = TimeFormat;
			_timeFormat = CalendarDefaults.GetUsableTimeFormat(TimeFormat);
		}
	}

	/// <summary>
	/// Takes the Date, View and SelectedItem parameters when they are first set or have changed since they
	/// were last seen, so that a host re-rendering with unchanged values keeps where the user navigated to.
	/// </summary>
	private void AdoptParameters()
	{
		if (!_initialised || Date != _lastDateParameter)
		{
			_date = Date ?? _today;
		}

		if (!_initialised || View != _lastViewParameter)
		{
			AdoptView();
		}

		if (!_initialised || !EqualityComparer<TItem?>.Default.Equals(SelectedItem, _lastSelectedParameter))
		{
			AdoptSelection();
		}

		_lastDateParameter = Date;
		_lastViewParameter = View;
		_lastSelectedParameter = SelectedItem;
	}

	private void AdoptSelection()
	{
		_selected = SelectedItem;
		if (SelectedItem is not null)
		{
			_selectedOverlap = null;
		}
	}

	private void AdoptView()
	{
		var showsWeek = View == CalendarView.Week;
		var isNewView = !_initialised || _view != View;
		_scrollPending |= showsWeek && isNewView;
		_view = View;
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		await ReportFailuresAsync().ConfigureAwait(true);

		if (firstRender)
		{
			await RunScriptAsync("preventKeys", Id, ".pdcal-month, .pdcal-week, .pdcal-agenda", CalendarDefaults.HandledKeys).ConfigureAwait(true);
		}

		if (ShouldScroll)
		{
			_scrollPending = false;
			await RunScriptAsync("setProperty", ScrollElement, "scrollTop", FindRowAtOrAfter(ScrollToHour!.Value) * HourHeight).ConfigureAwait(true);
		}

		if (_revealPending)
		{
			_revealPending = false;
			await RunScriptAsync("scrollIntoViewEx", $"#{ActiveDescendantId}", "auto", "nearest", "nearest").ConfigureAwait(true);
		}
	}

	private bool ShouldScroll
	{
		get
		{
			return _scrollPending && _view == CalendarView.Week && ScrollToHour.HasValue;
		}
	}

	/// <summary>
	/// Runs a function of the library's common module. The calendar works without it, so a failure is only passed on.
	/// </summary>
	private async Task RunScriptAsync(string function, params object?[] args)
	{
		try
		{
			_commonModule ??= await JSRuntime.InvokeAsync<IJSObjectReference>("import", JSInteropVersionHelper.CommonJsUrl).ConfigureAwait(true);
			if (_commonModule is not null)
			{
				await _commonModule.InvokeVoidAsync(function, args).ConfigureAwait(true);
			}
		}
		catch (JSDisconnectedException)
		{
			// The circuit has gone, and the page with it.
		}
		catch (ObjectDisposedException)
		{
			// Fast page switching can dispose the component before the import completes.
		}
		catch (JSException ex) when (ExceptionHandler.HasDelegate)
		{
			NoteFailure(nameof(JSRuntime), ex);
			await ReportFailuresAsync().ConfigureAwait(true);
		}
		catch (JSException)
		{
			// The calendar is still shown, only without what the script adds.
		}
	}

	/// <summary>
	/// Shows the period after or before the current one.
	/// </summary>
	/// <param name="periods">The number of periods to move; negative to go back.</param>
	/// <returns>A task that completes when the calendar has moved.</returns>
	public async Task NavigateAsync(int periods)
	{
		if (!CanNavigate(periods))
		{
			return;
		}

		await SetDateAsync(GetNavigationTarget(periods)).ConfigureAwait(true);
	}

	/// <summary>
	/// Shows the period containing today.
	/// </summary>
	/// <returns>A task that completes when the calendar has moved.</returns>
	public async Task GoToTodayAsync()
	{
		_today = Today;
		if (!IsDateDisabled(_today))
		{
			await SetDateAsync(_today).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Focuses a date, showing the period that contains it. Dates outside <see cref="MinDate"/> and <see cref="MaxDate"/> are ignored.
	/// </summary>
	/// <param name="date">The date to show.</param>
	/// <returns>A task that completes when the calendar has moved.</returns>
	public async Task GoToDateAsync(DateOnly date)
	{
		if (!IsDateDisabled(date))
		{
			await SetDateAsync(date).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Switches to another view.
	/// </summary>
	/// <param name="view">The view to show.</param>
	/// <returns>A task that completes when the view has changed.</returns>
	public async Task SetViewAsync(CalendarView view)
	{
		if (view == _view)
		{
			return;
		}

		_view = view;
		_scrollPending = view == CalendarView.Week;
		BuildView();
		StateHasChanged();

		await ViewChanged.InvokeAsync(view).ConfigureAwait(true);
		await RaiseVisibleRangeChangedAsync().ConfigureAwait(true);
	}

	/// <summary>
	/// Shows the agenda for a single day, as the month view's "+n more" button does.
	/// </summary>
	/// <param name="date">The day to show.</param>
	/// <returns>A task that completes when the agenda is shown.</returns>
	public async Task ShowDayAgendaAsync(DateOnly date)
	{
		if (IsDateDisabled(date))
		{
			return;
		}

		date = CalendarMath.Clamp(date, MinDate, MaxDate);
		var dateChanged = date != _date;
		_date = date;
		var viewChanged = _view != CalendarView.Agenda;
		_view = CalendarView.Agenda;
		BuildView();
		StateHasChanged();

		if (dateChanged)
		{
			await DateChanged.InvokeAsync(date).ConfigureAwait(true);
		}

		if (viewChanged)
		{
			await ViewChanged.InvokeAsync(CalendarView.Agenda).ConfigureAwait(true);
		}

		await RaiseVisibleRangeChangedAsync().ConfigureAwait(true);
	}

	/// <summary>
	/// Gets whether navigating by a number of periods would show a different period within the date bounds.
	/// </summary>
	/// <param name="periods">The number of periods; negative to go back.</param>
	/// <returns>True when the navigation is possible.</returns>
	public bool CanNavigate(int periods)
	{
		var target = GetNavigationTarget(periods);
		return CalendarMath.GetVisibleRange(_view, target, FirstDayOfWeek, AgendaDays, Zone) != VisibleRange
			&& !IsDateDisabled(target);
	}

	private DateOnly GetNavigationTarget(int periods)
		=> CalendarMath.Clamp(CalendarMath.Navigate(_view, _date, periods, AgendaDays), MinDate, MaxDate);

	private bool IsDateDisabled(DateOnly date)
	{
		var beforeMin = MinDate.HasValue && date < MinDate.Value;
		var afterMax = MaxDate.HasValue && date > MaxDate.Value;
		return beforeMin || afterMax;
	}

	private bool IsWeekend(DateOnly date) => ActiveWeekendDays.Contains(date.DayOfWeek);

	private async Task SetDateAsync(DateOnly date)
	{
		date = CalendarMath.Clamp(date, MinDate, MaxDate);
		if (date == _date)
		{
			return;
		}

		_date = date;
		BuildView();
		StateHasChanged();

		await DateChanged.InvokeAsync(date).ConfigureAwait(true);
		await RaiseVisibleRangeChangedAsync().ConfigureAwait(true);
	}

	private async Task RaiseVisibleRangeChangedAsync()
	{
		var range = VisibleRange;
		if (_lastRange == range)
		{
			return;
		}

		_lastRange = range;
		try
		{
			await OnVisibleRangeChanged.InvokeAsync(range).ConfigureAwait(true);
		}
		catch (Exception ex) when (ExceptionHandler.HasDelegate)
		{
			await ComponentExceptionGuard.ReportAsync(ExceptionHandler, ex).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Recomputes the days and the per-day item layout for the current view.
	/// </summary>
	private void BuildView()
	{
		var dates = CalendarMath.GetVisibleDates(_view, _date, FirstDayOfWeek, AgendaDays);
		if (!dates.SequenceEqual(_dates))
		{
			// another period, so a failure in it is news
			_knownFailures.Clear();
		}

		_dates = dates;
		_weeks = _view == CalendarView.Month ? CalendarMath.GetMonthWeeks(_date, FirstDayOfWeek) : [];

		var segments = ReadSegments();

		if (_view == CalendarView.Week)
		{
			_axis = CalendarTimeAxis.Create(_dates, Zone, FirstVisibleHour, LastVisibleHour);
			_focusedRow = Math.Clamp(_focusedRow, 0, Math.Max(0, _axis.Rows.Count - 1));
			var minimumDuration = HourHeight > 0
				? TimeSpan.FromHours(Math.Min(LeastItemHeight / HourHeight, CalendarDefaults.StandardDay.TotalHours))
				: TimeSpan.Zero;
			var layouts = TakeBars(segments)
				.GroupBy(segment => segment.Date)
				.ToDictionary(group => group.Key, group => CalendarLayoutEngine.FoldOverlaps(group, minimumDuration, MaxItemsSideBySide));
			_segmentsByDate = layouts.ToDictionary(day => day.Key, day => day.Value.Segments);
			_overlapsByDate = layouts.ToDictionary(day => day.Key, day => day.Value.Overlaps);
		}
		else
		{
			_axis = null;
			_overlapsByDate = [];
			_bars = [];
			_segmentsByDate = _view == CalendarView.Month && MonthOrderSelector is not null
				? Ask(nameof(MonthOrderSelector), () => ListByDay(segments, MonthOrderSelector), null) ?? ListByDay(segments, _ => 0)
				: ListByDay(segments, _ => 0);
		}
	}

	private static Dictionary<DateOnly, IReadOnlyList<CalendarSegment<TItem>>> ListByDay(IEnumerable<CalendarSegment<TItem>> segments, Func<TItem, int> order)
		=> segments
			.GroupBy(segment => segment.Date)
			.ToDictionary(group => group.Key, group => (IReadOnlyList<CalendarSegment<TItem>>)
				[.. group.OrderBy(segment => order(segment.Item)).ThenByDescending(segment => segment.IsMultiDay).ThenBy(segment => segment.Start)]);

	private IReadOnlyList<CalendarSegment<TItem>> GetSegments(DateOnly date)
	{
		return _segmentsByDate.TryGetValue(date, out var segments) ? segments : [];
	}

	private int FindRowAtOrAfter(int hour)
	{
		var rows = _axis!.Rows;
		for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
		{
			if (rows[rowIndex].Hour >= hour)
			{
				return rowIndex;
			}
		}

		return Math.Max(0, rows.Count - 1);
	}

	private void EnsureTimer()
	{
		if (!NowIndicator)
		{
			StopTimer();
			return;
		}

		if (_timer is not null && ReferenceEquals(_timerClock, ActiveClock))
		{
			return;
		}

		StopTimer();
		_timerClock = ActiveClock;

		// tick on each minute boundary, so the indicator moves when the clock's minute does
		var now = _timerClock.GetUtcNow();
		var untilNextMinute = TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(now.Ticks % TimeSpan.TicksPerMinute);
		_timer = _timerClock.CreateTimer(static state => ((PDCalendar<TItem>)state!).OnTimerElapsed(), this, untilNextMinute, TimeSpan.FromMinutes(1));
	}

	/// <summary>
	/// Moves today on if the date has changed, and re-renders so the current time line moves.
	/// </summary>
	private void RefreshNow()
	{
		var today = Today;
		if (today != _today)
		{
			_today = today;
			BuildView();
		}

		StateHasChanged();
	}

	private void StopTimer()
	{
		_timer?.Dispose();
		_timer = null;
		_timerClock = null;
	}

	/// <summary>
	/// Called by the minute timer, on a timer thread.
	/// </summary>
	private void OnTimerElapsed() => _ = OnTimerTickAsync();

	private async Task OnTimerTickAsync()
	{
		if (_disposed)
		{
			return;
		}

		try
		{
			await InvokeAsync(RefreshNow).ConfigureAwait(true);
		}
		catch (ObjectDisposedException)
		{
			// The renderer has gone; the next tick will not come.
		}
	}

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		_disposed = true;
		StopTimer();

		if (_commonModule is not null)
		{
			try
			{
				await _commonModule.DisposeAsync().ConfigureAwait(true);
			}
			catch (Exception ex) when (ex is JSDisconnectedException or JSException or OperationCanceledException or ObjectDisposedException)
			{
				// The page is being left, and the browser drops the module with it.
			}

			_commonModule = null;
		}

		GC.SuppressFinalize(this);
	}
}

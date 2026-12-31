using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// Text, classes and geometry used by the markup.
/// </summary>
public partial class PDCalendar<TItem>
{
	private string TitleId => $"{_id}-title";

	private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

	private string GetRootClass()
		=> $"pdcal pdcal-view-{_view.ToString().ToLowerInvariant()} {CssClass}".TrimEnd();

	private string CellId(DateOnly date) => $"{_id}-{date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}";

	private string SlotId(DateOnly date, int rowIndex) => $"{CellId(date)}-{rowIndex}";

	private string ActiveDescendantId
	{
		get
		{
			return _view == CalendarView.Week ? SlotId(_date, _focusedRow) : CellId(_date);
		}
	}

	private static string LongDate(DateOnly date) => date.ToString("dddd d MMMM yyyy", CultureInfo.CurrentCulture);

	private string GetDayClass(DateOnly date)
	{
		var isOutsideMonth = _view == CalendarView.Month && date.Month != _date.Month;
		var isShadedWeekend = ShadeWeekends && IsWeekend(date);

		return JoinClasses(
			"pdcal-day",
			(isOutsideMonth, "pdcal-day-outside"),
			(date == _today, "pdcal-today"),
			(isShadedWeekend, "pdcal-weekend"),
			(IsDateDisabled(date), "pdcal-day-disabled"),
			(date == _date, "pdcal-focused"),
			(true, Ask(nameof(DayCssClassSelector), () => DayCssClassSelector?.Invoke(date), null)));
	}

	/// <summary>
	/// Joins a base class with each optional class whose condition holds and which is not blank.
	/// </summary>
	private static string JoinClasses(string baseClass, params (bool Applies, string? CssClass)[] optional)
	{
		var classes = optional
			.Where(entry => entry.Applies && !string.IsNullOrWhiteSpace(entry.CssClass))
			.Select(entry => entry.CssClass!)
			.Prepend(baseClass);

		return string.Join(' ', classes);
	}

	private string GetDayLabel(DateOnly date)
	{
		var count = GetSegments(date).Count;
		var label = $"{LongDate(date)}, {(count == 1 ? Word(o => o.OneItemLabel) : Word(o => o.ItemsLabel, count))}";
		return date == _today ? $"{label}, {Word(o => o.TodayLabel)}" : label;
	}

	private string GetItemClass(TItem item, bool continuesBefore, bool continuesAfter)
	{
		return JoinClasses(
			"pdcal-item",
			(IsSelected(item), "pdcal-item-selected"),
			(IsItemDisabled(item), "pdcal-item-disabled"),
			(continuesBefore, "pdcal-item-continues-before"),
			(continuesAfter, "pdcal-item-continues-after"),
			(true, Ask(nameof(CssClassSelector), () => CssClassSelector?.Invoke(item), null)));
	}

	private string GetItemTitle(TItem item)
	{
		return Ask(nameof(TitleSelector), () => TitleSelector?.Invoke(item) ?? item?.ToString(), null) ?? string.Empty;
	}

	private string FormatTime(DateTimeOffset instant)
		=> TimeZoneInfo.ConvertTime(instant, Zone).ToString(_timeFormat, CultureInfo.CurrentCulture);

	/// <summary>
	/// Describes the times of a segment within its day, noting where the item carries on from or to another day.
	/// </summary>
	private string GetTimeText(CalendarSegment<TItem> segment)
		=> GetTimeText(segment.Start, segment.End, segment.ContinuesBefore, segment.ContinuesAfter);

	private string GetTimeText(DateTimeOffset start, DateTimeOffset end, bool continuesBefore, bool continuesAfter)
	{
		return (continuesBefore, continuesAfter) switch
		{
			(true, true) => Word(o => o.AllDayText),
			(true, false) => Word(o => o.UntilText, FormatTime(end)),
			(false, true) => Word(o => o.FromText, FormatTime(start)),
			_ when start == end => FormatTime(start),
			_ => Word(o => o.RangeText, FormatTime(start), FormatTime(end))
		};
	}

	private string GetItemLabel(TItem item, string when)
	{
		var label = $"{GetItemTitle(item)}, {when}";
		return IsItemDisabled(item) ? $"{label}, {Word(o => o.UnavailableLabel)}" : label;
	}

	/// <summary>
	/// Gets the hover text for an item: the caller's tooltip, or the title with when it is. That is its whole time range
	/// for an item over several days, unless its times cannot be read, and otherwise the text given.
	/// </summary>
	private string GetTooltip(TItem item, bool isMultiDay, string when)
	{
		var tooltip = Ask(nameof(TooltipSelector), () => TooltipSelector?.Invoke(item), null);
		if (!string.IsNullOrWhiteSpace(tooltip))
		{
			return tooltip;
		}

		var range = isMultiDay
			? Ask(nameof(StartSelector), () => Word(o => o.RangeText, FormatDateAndTime(StartSelector!(item)), FormatDateAndTime(EndSelector!(item))), null)
			: null;

		return $"{GetItemTitle(item)}, {range ?? when}";
	}

	private string FormatDateAndTime(DateTimeOffset instant)
		=> $"{TimeZoneInfo.ConvertTime(instant, Zone).ToString("d MMM", CultureInfo.CurrentCulture)} {FormatTime(instant)}";

	private string GetMoreLabel(DateOnly date, int count)
		=> Word(o => o.MoreLabel, count, LongDate(date));

	/// <summary>
	/// Gets the label of an axis row from the first day that has the hour, adding the UTC offset where the
	/// hour occurs twice so that the two rows can be told apart.
	/// </summary>
	private string GetRowLabel(int rowIndex)
	{
		var axis = _axis!;

		// every row exists because at least one day has that hour
		var slot = Enumerable.Range(0, axis.Dates.Count)
			.Select(dayIndex => axis.GetSlot(dayIndex, rowIndex))
			.First(candidate => candidate is not null)!;

		var time = slot.LocalStart.ToString(_timeFormat, CultureInfo.CurrentCulture);
		return axis.Rows[rowIndex].IsAmbiguous ? $"{time} {FormatOffset(slot.Offset)}" : time;
	}

	private static string FormatOffset(TimeSpan offset)
	{
		var sign = offset < TimeSpan.Zero ? "-" : "+";
		return $"UTC{sign}{offset.Duration().ToString(@"hh\:mm", CultureInfo.InvariantCulture)}";
	}

	private string GetSlotLabel(DateOnly date, CalendarHourSlot? slot)
	{
		return slot is null
			? $"{LongDate(date)}, {Word(o => o.NoSuchHourLabel)}"
			: $"{LongDate(date)}, {FormatTime(slot.Start)}";
	}

	private string GetSlotClass(DateOnly date, CalendarHourSlot? slot, int rowIndex)
	{
		var isShadedWeekend = ShadeWeekends && IsWeekend(date);
		var isFocused = date == _date && rowIndex == _focusedRow;

		return JoinClasses(
			"pdcal-slot",
			(slot is null, "pdcal-slot-none"),
			(isShadedWeekend, "pdcal-weekend"),
			(IsDateDisabled(date), "pdcal-day-disabled"),
			(isFocused, "pdcal-focused"),
			(true, slot is null ? null : Ask(nameof(SlotCssClassSelector), () => SlotCssClassSelector?.Invoke(slot), null)));
	}

	private string? HiddenByTemplate => DayHeaderTemplate is null ? null : "true";

	private string GetDayHeaderLabel(DateOnly date)
	{
		var note = GetDayLengthNote(date);
		return note is null ? LongDate(date) : $"{LongDate(date)}, {note}";
	}

	/// <summary>
	/// Gets a note for a day whose length is not 24 hours, such as "23 hours" when the clocks go forward.
	/// </summary>
	private string? GetDayLengthNote(DateOnly date)
	{
		var length = CalendarMath.GetDayLength(date, Zone);
		return length == CalendarDefaults.StandardDay ? null : Word(o => o.DayLengthText, F(length.TotalHours));
	}

	/// <summary>
	/// Gets the position of an item or a block in its week view day column, or null when it lies outside the visible hours.
	/// </summary>
	private string? GetWeekItemStyle(int dayIndex, DateTimeOffset start, DateTimeOffset end, int column, int columnCount)
	{
		var axis = _axis!;
		var bounds = axis.GetBounds(dayIndex);
		if (bounds is null)
		{
			return null;
		}

		var (visibleStart, visibleEnd) = bounds.Value;
		var visible = start < visibleEnd && (end > visibleStart || start >= visibleStart);
		if (!visible)
		{
			return null;
		}

		var top = axis.GetOffset(dayIndex, start, HourHeight);
		var gap = CalendarDefaults.GetUsableHeight(ItemGap, 0);
		var height = Math.Max(Math.Max(axis.GetOffset(dayIndex, end, HourHeight) - top, LeastItemHeight) - gap, gap > 0 ? 1 : 0);
		var width = 100d / columnCount;
		var left = column * width;
		if (gap > 0)
		{
			return string.Create(
				CultureInfo.InvariantCulture,
				$"top:{top:0.##}px;height:{height:0.##}px;left:calc({left:0.###}% + {gap / 2:0.##}px);width:calc({width:0.###}% - {gap:0.##}px)");
		}

		return string.Create(
			CultureInfo.InvariantCulture,
			$"top:{top:0.##}px;height:{height:0.##}px;left:{left:0.###}%;width:{width:0.###}%");
	}

	/// <summary>
	/// Gets the position of the current time line in a day column, or null when the current time is not in that column.
	/// </summary>
	private double? GetNowOffset(int dayIndex)
	{
		if (!NowIndicator)
		{
			return null;
		}

		var now = ActiveClock.GetUtcNow();
		var axis = _axis!;
		if (CalendarMath.GetDate(now, Zone) != axis.Dates[dayIndex] || axis.FindRow(dayIndex, now) < 0)
		{
			return null;
		}

		return axis.GetOffset(dayIndex, now, HourHeight);
	}

	private string CanvasStyle
		=> string.Create(CultureInfo.InvariantCulture, $"--pdcal-slot-height:{HourHeight:0.##}px;height:{_axis!.Rows.Count * HourHeight:0.##}px");
}

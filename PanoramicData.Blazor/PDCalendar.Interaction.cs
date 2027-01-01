using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// Mouse and keyboard interaction.
/// </summary>
public partial class PDCalendar<TItem>
{
	private async Task OnItemClickAsync(TItem item)
	{
		if (IsItemDisabled(item))
		{
			return;
		}

		var changed = !IsSelected(item);
		_selected = item;
		_selectedOverlap = null;

		if (changed)
		{
			await SelectedItemChanged.InvokeAsync(item).ConfigureAwait(true);
		}

		await OnItemSelected.InvokeAsync(item).ConfigureAwait(true);
	}

	private async Task OnItemDoubleClickAsync(TItem item)
	{
		if (!IsItemDisabled(item))
		{
			await OnItemDoubleClick.InvokeAsync(item).ConfigureAwait(true);
		}
	}

	private async Task OnDayClickAsync(DateOnly date)
	{
		if (IsDateDisabled(date))
		{
			return;
		}

		await SetDateAsync(date).ConfigureAwait(true);
		await OnSlotSelected.InvokeAsync(CalendarMath.GetStartOfDay(date, Zone)).ConfigureAwait(true);
	}

	/// <summary>
	/// Gives the host every item of a day, or opens the day's agenda for a host that does not ask for them.
	/// </summary>
	private async Task OnMoreClickAsync(DateOnly date)
	{
		if (!OnMoreSelected.HasDelegate)
		{
			await ShowDayAgendaAsync(date).ConfigureAwait(true);
			return;
		}

		if (IsDateDisabled(date))
		{
			return;
		}

		await ClearSelectedItemAsync().ConfigureAwait(true);
		await OnMoreSelected.InvokeAsync(new(date, GetSegments(date))).ConfigureAwait(true);
	}

	private async Task ClearSelectedItemAsync()
	{
		if (_selected is not null)
		{
			_selected = default;
			await SelectedItemChanged.InvokeAsync(default).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Selects an hour. It is given the hour the browser showed, as a late click can arrive once another period is shown.
	/// </summary>
	private async Task OnSlotClickAsync(DateOnly date, CalendarHourSlot? slot, int rowIndex)
	{
		if (slot is null || IsDateDisabled(date))
		{
			return;
		}

		_focusedRow = Math.Clamp(rowIndex, 0, Math.Max(0, (_axis?.Rows.Count ?? 0) - 1));
		await SetDateAsync(date).ConfigureAwait(true);
		await OnSlotSelected.InvokeAsync(slot.Start).ConfigureAwait(true);
	}

	private async Task OnKeyDownAsync(KeyboardEventArgs args)
	{
		var action = GetKeyAction(args.Key);
		if (action is not null)
		{
			// the browser no longer scrolls for these keys, so the calendar keeps what they highlight in view
			_revealPending = _view != CalendarView.Agenda;
			await action().ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Gets what a key does, or null for a key the calendar does not handle.
	/// </summary>
	private Func<Task>? GetKeyAction(string key)
	{
		return key switch
		{
			"ArrowLeft" => () => MoveFocusAsync(-1),
			"ArrowRight" => () => MoveFocusAsync(1),
			"ArrowUp" => () => MoveFocusVerticallyAsync(-1),
			"ArrowDown" => () => MoveFocusVerticallyAsync(1),
			"PageUp" => () => NavigateAsync(-1),
			"PageDown" => () => NavigateAsync(1),
			"Home" => GoToTodayAsync,
			"Enter" or " " => SelectFocusedSlotAsync,
			_ => null
		};
	}

	/// <summary>
	/// Moves the focused date by a number of days, staying within the date bounds.
	/// </summary>
	private async Task MoveFocusAsync(int days)
	{
		var target = CalendarMath.AddDays(_date, days);
		if (!IsDateDisabled(target))
		{
			await SetDateAsync(target).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Moves the focus up or down: by an hour in the week view, by a week in the month view and by a day in the agenda.
	/// </summary>
	private async Task MoveFocusVerticallyAsync(int direction)
	{
		switch (_view)
		{
			case CalendarView.Week:
				_focusedRow = Math.Clamp(_focusedRow + direction, 0, Math.Max(0, _axis!.Rows.Count - 1));
				break;
			case CalendarView.Month:
				await MoveFocusAsync(direction * CalendarMath.DaysPerWeek).ConfigureAwait(true);
				break;
			default:
				await MoveFocusAsync(direction).ConfigureAwait(true);
				break;
		}
	}

	private async Task SelectFocusedSlotAsync()
	{
		if (_view == CalendarView.Week)
		{
			// the focused date is always one of the week's seven columns
			var slot = _axis!.GetSlot(_date.DayNumber - _dates[0].DayNumber, _focusedRow);
			await OnSlotClickAsync(_date, slot, _focusedRow).ConfigureAwait(true);
			return;
		}

		await OnDayClickAsync(_date).ConfigureAwait(true);
	}

	private bool IsSelected(TItem item)
	{
		if (_selected is null)
		{
			return false;
		}

		return KeySelector is null
			? EqualityComparer<TItem>.Default.Equals(item, _selected)
			: Ask(nameof(KeySelector), () => Equals(KeySelector(item), KeySelector(_selected)), false);
	}

	private bool IsItemDisabled(TItem item)
	{
		return Ask(nameof(IsDisabledSelector), () => IsDisabledSelector?.Invoke(item) == true, false);
	}
}

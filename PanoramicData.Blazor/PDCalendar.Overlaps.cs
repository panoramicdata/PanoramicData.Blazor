namespace PanoramicData.Blazor;

/// <summary>
/// The blocks that stand for several items in the week view, where more are under way at once than <see cref="MaxItemsSideBySide"/>.
/// </summary>
public partial class PDCalendar<TItem>
{
	private const int NamesInHoverText = 10;

	private Dictionary<DateOnly, IReadOnlyList<CalendarOverlap<TItem>>> _overlapsByDate = [];
	private (DateOnly Date, DateTimeOffset Start)? _selectedOverlap;

	private IReadOnlyList<CalendarOverlap<TItem>> GetOverlaps(DateOnly date)
		=> _overlapsByDate.TryGetValue(date, out var overlaps) ? overlaps : [];

	private bool IsSelected(CalendarOverlap<TItem> overlap)
		=> _selectedOverlap == (overlap.Date, overlap.Start) || overlap.Segments.Any(segment => IsSelected(segment.Item));

	private string GetOverlapClass(CalendarOverlap<TItem> overlap)
		=> JoinClasses("pdcal-item pdcal-overlap", (IsSelected(overlap), "pdcal-item-selected"));

	private string GetOverlapText(CalendarOverlap<TItem> overlap) => Word(o => o.OverlapText, overlap.Segments.Count);

	private string GetOverlapTimeText(CalendarOverlap<TItem> overlap)
		=> GetTimeText(overlap.Start, overlap.End, overlap.Segments.Any(segment => segment.ContinuesBefore), overlap.Segments.Any(segment => segment.ContinuesAfter));

	private string GetOverlapLabel(CalendarOverlap<TItem> overlap)
		=> $"{GetOverlapText(overlap)}, {LongDate(overlap.Date)}, {GetOverlapTimeText(overlap)}";

	private string GetOverlapTooltip(CalendarOverlap<TItem> overlap)
	{
		var names = overlap.Segments.Take(NamesInHoverText).Select(segment => GetItemTitle(segment.Item));
		var others = overlap.Segments.Count - NamesInHoverText;
		return string.Join(", ", others > 0 ? names.Append(Word(o => o.MoreText, others)) : names);
	}

	private async Task OnOverlapClickAsync(CalendarOverlap<TItem> overlap)
	{
		if (!OnOverlapSelected.HasDelegate)
		{
			if (ActiveViews.Contains(CalendarView.Agenda))
			{
				await ShowDayAgendaAsync(overlap.Date).ConfigureAwait(true);
			}

			return;
		}

		_selectedOverlap = (overlap.Date, overlap.Start);
		if (_selected is not null)
		{
			_selected = default;
			await SelectedItemChanged.InvokeAsync(default).ConfigureAwait(true);
		}

		await OnOverlapSelected.InvokeAsync(overlap).ConfigureAwait(true);
	}
}

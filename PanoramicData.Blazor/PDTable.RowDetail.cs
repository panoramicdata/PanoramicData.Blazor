namespace PanoramicData.Blazor;

public partial class PDTable<TItem>
{
	/// <summary>
	/// The keys of the items whose row detail is expanded.
	/// </summary>
	private readonly HashSet<string> _expandedRowDetailKeys = new(StringComparer.Ordinal);

	/// <summary>
	/// Gets whether the given item's row detail is expanded. Items are matched by <see cref="KeyField"/>, so
	/// a refreshed copy of an item is expanded if the original was.
	/// </summary>
	/// <param name="item">The item to check.</param>
	/// <returns>True if the item's detail is expanded; otherwise false, including when there is no key field.</returns>
	public bool IsRowDetailExpanded(TItem item)
		=> GetRowDetailKey(item) is { } key && _expandedRowDetailKeys.Contains(key);

	/// <summary>
	/// Expands the given item's row detail, if it is not already expanded. Does not raise
	/// <see cref="RowDetailExpandedChanged"/>.
	/// </summary>
	/// <param name="item">The item to expand.</param>
	public void ExpandRowDetail(TItem item)
	{
		if (GetRowDetailKey(item) is { } key && _expandedRowDetailKeys.Add(key))
		{
			StateHasChanged();
		}
	}

	/// <summary>
	/// Collapses the given item's row detail, if it is expanded. Does not raise
	/// <see cref="RowDetailExpandedChanged"/>.
	/// </summary>
	/// <param name="item">The item to collapse.</param>
	public void CollapseRowDetail(TItem item)
	{
		if (GetRowDetailKey(item) is { } key && _expandedRowDetailKeys.Remove(key))
		{
			StateHasChanged();
		}
	}

	/// <summary>
	/// Expands the given item's row detail if it is collapsed, or collapses it if it is expanded, then raises
	/// <see cref="RowDetailExpandedChanged"/>.
	/// </summary>
	/// <param name="item">The item to toggle.</param>
	public async Task ToggleRowDetailAsync(TItem item)
	{
		if (GetRowDetailKey(item) is not { } key)
		{
			return;
		}

		var isExpanded = _expandedRowDetailKeys.Add(key);
		if (!isExpanded)
		{
			_expandedRowDetailKeys.Remove(key);
		}

		StateHasChanged();
		await RowDetailExpandedChanged.InvokeAsync(new TableRowDetailEventArgs<TItem>(item, isExpanded)).ConfigureAwait(true);
	}

	/// <summary>
	/// Gets the number of columns a detail row's cell spans: every displayed column, plus the checkbox column
	/// when it is shown.
	/// </summary>
	private int RowDetailColumnSpan
		=> ActualColumnsToDisplay.Count + (ShowCheckboxes && SelectionMode == TableSelectionMode.Multiple ? 1 : 0);

	/// <summary>
	/// Gets whether a detail row is rendered after the given item's row.
	/// </summary>
	private bool ShowRowDetail(TItem item)
		=> RowDetailTemplate is not null && IsRowDetailExpanded(item);

	/// <summary>
	/// Gets the key row detail state is held under for an item, or null when there is no key field.
	/// </summary>
	private string? GetRowDetailKey(TItem item)
		=> KeyField is null || item is null ? null : KeyField(item)?.ToString() ?? string.Empty;

	/// <summary>
	/// After a refresh, forgets expanded keys whose rows are no longer present.
	/// </summary>
	/// <remarks>
	/// Only called for a refetch of the same view: sorting or paging changes the view, and an expanded row
	/// that is merely on another page has not gone.
	/// </remarks>
	private void PruneRowDetails()
	{
		if (_expandedRowDetailKeys.Count == 0 || KeyField is null)
		{
			return;
		}

		var presentKeys = ItemsToDisplay
			.Select(x => KeyField(x)?.ToString() ?? string.Empty)
			.ToHashSet(StringComparer.Ordinal);

		_expandedRowDetailKeys.RemoveWhere(key => !presentKeys.Contains(key));
	}

	/// <summary>
	/// Checks that a row detail template has the key field it needs.
	/// </summary>
	private void ValidateRowDetailParameters()
	{
		if (RowDetailTemplate is not null && KeyField is null)
		{
			throw new PDTableException("KeyField attribute must be specified when using RowDetailTemplate.");
		}
	}
}

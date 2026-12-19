using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// Shows a <see cref="PDStudioResultSet"/> as a table whose columns sort when their heading is clicked. Each result set keeps
/// its own sort: given another and then this one again, the grid shows it as it was left.
/// </summary>
public partial class PDStudioResultGrid : PDComponentBase, IAsyncDisposable
{
	private const string _modulePath = "./_content/PanoramicData.Blazor/PDStudioResultGrid.razor.js";

	// Virtualize's first guess at a row's height in pixels; it measures the rows it draws and corrects itself.
	private const float _rowHeight = 30;

	// Rows drawn beyond each edge of the view, so scrolling and Tab seldom wait for rows to be drawn.
	private const int _overscanCount = 10;

	private readonly StudioResultSorts _ownSorts = new();
	private StudioResultSorts? _sharedSorts;
	private List<GridRow>? _gridRows;
	private string[]? _widestValues;
	private PDStudioResultSet? _measuredResultSet;
	private int _measuredRowCount;
	private ElementReference _grid;
	private IJSObjectReference? _module;
	private bool _watchingKeys;

	[Inject] private IJSRuntime JSRuntime { get; set; } = null!;

	[Inject] private ILogger<PDStudioResultGrid> Logger { get; set; } = null!;

	// @ref target
	private ElementReference Grid
	{
		get => _grid;
		set => _grid = value;
	}

	/// <summary>
	/// Gets or sets the results to show.
	/// </summary>
	[Parameter, EditorRequired] public PDStudioResultSet ResultSet { get; set; } = new();

	/// <summary>
	/// Event callback for when the user clicks a row, or presses Enter on one. While it is bound, rows show a
	/// pointer and a hover highlight and can be focused.
	/// </summary>
	[Parameter] public EventCallback<PDStudioResultRowClickEventArgs> OnRowClick { get; set; }

	/// <summary>
	/// Gets or sets whether only the rows in view, and a few either side, are drawn, so a large result shows quickly. Rows
	/// are then one line high, and selecting text copies only the rows drawn. Off, the default, draws every row.
	/// </summary>
	[Parameter] public bool VirtualizeRows { get; set; }

	// From PDStudioResults, which stays while the grid goes for a document with no result
	[CascadingParameter]
	internal StudioResultSorts? SharedSorts
	{
		get => _sharedSorts;
		set => _sharedSorts = value;
	}

	// Kept by result, so another result, or a new run's, shows in its own order until sorted.
	private StudioResultSorts Sorts => _sharedSorts ?? _ownSorts;

	private StudioResultSort? Sort => Sorts.Of(ResultSet) is { } sort && sort.Column < ResultSet.Columns.Count ? sort : null;

	private string GridCssClass => VirtualizeRows
		? $"pd-studio-grid pd-studio-grid-virtual {CssClass}"
		: $"pd-studio-grid {CssClass}";

	// Kept until the rows or their order change, as drawing a few rows must not sort them all again.
	private List<GridRow> GridRows => _gridRows ??= [.. SortedRows.Select((r, position) => new GridRow(position + 1, r.Index, r.Row))];

	private string[] WidestValues => _widestValues ??= FindWidestValues();

	// Each row with its index in ResultSet.Rows, which is what a click reports whatever the sort order.
	private IEnumerable<(int Index, object?[] Row)> SortedRows
	{
		get
		{
			var rows = ResultSet.Rows.Select((row, index) => (index, row));
			if (Sort is not { } sort)
			{
				return rows;
			}

			return sort.Descending
				? rows.OrderByDescending(r => r.row[sort.Column], ValueComparer.Instance)
				: rows.OrderBy(r => r.row[sort.Column], ValueComparer.Instance);
		}
	}

	// Null when nothing is bound, so an unbound row renders exactly as a plain <tr>.
	private Dictionary<string, object>? RowAttributes(int index, object?[] row)
	{
		if (!OnRowClick.HasDelegate)
		{
			return null;
		}

		return new()
		{
			["class"] = "pd-studio-grid-clickable",
			["tabindex"] = "0",
			["onclick"] = EventCallback.Factory.Create<MouseEventArgs>(this, () => RaiseRowClickAsync(index, row)),
			["onkeydown"] = EventCallback.Factory.Create<KeyboardEventArgs>(this, e => OnRowKeyDownAsync(e, index, row))
		};
	}

	// A drawn row's place among its siblings changes as the grid scrolls, so its stripe follows its number instead.
	private Dictionary<string, object>? RowAttributes(GridRow item)
	{
		var attributes = RowAttributes(item.Index, item.Row);
		if (item.Number % 2 != 0)
		{
			return attributes;
		}

		attributes ??= new();
		attributes["class"] = attributes.TryGetValue("class", out var clickable) ? $"{clickable} pd-studio-grid-stripe" : "pd-studio-grid-stripe";
		return attributes;
	}

	// Each column's longest value as shown, NULL included, for the hidden row that sets the column widths.
	private string[] FindWidestValues()
	{
		var widest = Enumerable.Repeat(string.Empty, ResultSet.Columns.Count).ToArray();
		foreach (var row in ResultSet.Rows)
		{
			for (var column = 0; column < Math.Min(widest.Length, row.Length); column++)
			{
				var shown = row[column] is null or DBNull ? "NULL" : PDStudioResultSet.FormatValue(row[column]);
				if (shown.Length > widest[column].Length)
				{
					widest[column] = shown;
				}
			}
		}

		return widest;
	}

	// Plain Enter only: Ctrl+Enter is PDStudio's Execute shortcut.
	private Task OnRowKeyDownAsync(KeyboardEventArgs e, int index, object?[] row)
		=> e is { Key: "Enter", CtrlKey: false, AltKey: false, ShiftKey: false, MetaKey: false, Repeat: false }
			? RaiseRowClickAsync(index, row)
			: Task.CompletedTask;

	private Task RaiseRowClickAsync(int index, object?[] row)
		=> OnRowClick.InvokeAsync(new PDStudioResultRowClickEventArgs(index, row, ResultSet.Columns));

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		// Another result, as when a host shows another document's, or rows added to this one
		if (!ReferenceEquals(ResultSet, _measuredResultSet) || ResultSet.Rows.Count != _measuredRowCount)
		{
			_measuredResultSet = ResultSet;
			_measuredRowCount = ResultSet.Rows.Count;
			_gridRows = null;
			_widestValues = null;
		}
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		// Tab moves between rows only while a click is bound, and only virtualised rows can run out before the last
		if (!_watchingKeys && VirtualizeRows && OnRowClick.HasDelegate)
		{
			_watchingKeys = true;
			await WatchKeysAsync().ConfigureAwait(true);
		}

		await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
	}

	private async Task WatchKeysAsync()
	{
		try
		{
			_module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", _modulePath).ConfigureAwait(true);
			await _module.InvokeVoidAsync("initialize", _grid).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The page has gone
		}
		catch (Exception ex)
		{
			// Thrown from after a render it would end the circuit; Tab then only stops at the last row drawn
			Logger.LogWarning(ex, "PDStudioResultGrid could not carry Tab past the rows drawn");
		}
	}

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		GC.SuppressFinalize(this);
		if (_module is not { } module)
		{
			return;
		}

		try
		{
			await module.InvokeVoidAsync("dispose", _grid).ConfigureAwait(false);
			await module.DisposeAsync().ConfigureAwait(false);
		}
		catch (JSDisconnectedException)
		{
			// The page has gone, and the module with it
		}
		catch (Exception ex)
		{
			Logger.LogDebug(ex, "PDStudioResultGrid could not release its script");
		}
	}

	// Ascending, then descending, then back to the original order.
	private void SortBy(int column)
	{
		Sorts.Set(ResultSet, Sort switch
		{
			{ Descending: false } sort when sort.Column == column => sort with { Descending = true },
			{ Descending: true } sort when sort.Column == column => null,
			_ => new StudioResultSort(column, false)
		});
		_gridRows = null;
	}

	private string SortMark(int column)
		=> Sort is not { } sort || sort.Column != column ? string.Empty : sort.Descending ? " ▼" : " ▲";

	private string AriaSort(int column)
		=> Sort is not { } sort || sort.Column != column ? "none" : sort.Descending ? "descending" : "ascending";

	// A row as drawn: its number on screen, its index in ResultSet.Rows and its values.
	private readonly record struct GridRow(int Number, int Index, object?[] Row);

	// NULLs first; values of one comparable type compare natively, anything else by its shown text.
	private sealed class ValueComparer : IComparer<object?>
	{
		public static readonly ValueComparer Instance = new();

		public int Compare(object? x, object? y)
		{
			var xNull = x is null or DBNull;
			var yNull = y is null or DBNull;
			if (xNull || yNull)
			{
				return xNull.CompareTo(yNull) * -1;
			}

			if (x!.GetType() == y!.GetType() && x is IComparable comparable)
			{
				return comparable.CompareTo(y);
			}

			return string.Compare(PDStudioResultSet.FormatValue(x), PDStudioResultSet.FormatValue(y), StringComparison.OrdinalIgnoreCase);
		}
	}
}

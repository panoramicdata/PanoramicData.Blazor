namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that provides a resizable split-panel layout powered by split.js.
/// </summary>
public partial class PDSplitter : IAsyncDisposable
{
	private static int _idSequence;
	private IJSObjectReference? _module;
	private DotNetObjectReference<PDSplitter>? _dotNetRef;
	private bool _isStarted;

	// Sizes set before split.js has started, applied once it has
	private double[]? _sizesBeforeStart;

	/// <summary>
	/// Gets the unique identifier of this splitter instance.
	/// </summary>
	public string Id { get; private set; } = $"pdsplit-{++_idSequence}";

	/// <summary>
	/// Gets or sets the injected JavaScript runtime.
	/// </summary>
	[Inject] public IJSRuntime JSRuntime { get; set; } = null!;

	/// <summary>
	/// Gets or sets the direction to split the contained panels.
	/// </summary>
	[Parameter] public SplitDirection Direction { get; set; }

	/// <summary>
	/// Gets or sets whether to expand panels to their min size, possibly overriding the default percentage size.
	/// </summary>
	[Parameter] public bool ExpandToMin { get; set; }

	/// <summary>
	/// Sets the gutter sizes in pixels.
	/// </summary>
	[Parameter] public int GutterSize { get; set; } = 10;

	/// <summary>
	/// Gets or sets the gutter alignment between elements.
	/// </summary>
	[Parameter] public string GutterAlign { get; set; } = "center";

	/// <summary>
	/// Sets the snap to minimum size offset in pixels.
	/// </summary>
	[Parameter] public int SnapOffset { get; set; } = 30;

	/// <summary>
	/// Sets the number of pixels to drag.
	/// </summary>
	[Parameter] public int DragInterval { get; set; } = 1;

	/// <summary>
	/// Child HTML content.
	/// </summary>
	[Parameter] public RenderFragment ChildContent { get; set; } = null!;

	/// <summary>
	/// Provides additional CSS classes for the containing element.
	/// </summary>
	[Parameter] public string CssClass { get; set; } = string.Empty;

	/// <summary>
	/// Raised when the user stops dragging a gutter, with each panel's new size as a percentage, so the host can keep
	/// them. Without a handler, split.js is not asked to report drags.
	/// </summary>
	[Parameter] public EventCallback<double[]> DragEnd { get; set; }

	/// <summary>
	/// Raised when the user double-clicks a gutter, once the panels are back at their <see cref="DefaultSizes"/>, with
	/// those sizes as percentages. Without a handler, double-clicking a gutter does nothing.
	/// </summary>
	[Parameter] public EventCallback<double[]> SizesReset { get; set; }

	/// <summary>
	/// Gets or sets the sizes, as percentages, that double-clicking a gutter puts the panels back to; null for the
	/// sizes they started at. Only used with a <see cref="SizesReset"/> handler.
	/// </summary>
	[Parameter] public double[]? DefaultSizes { get; set; }

	/// <summary>
	/// Gets or sets the tooltip on the gutters, such as how to resize the panels; null for none.
	/// </summary>
	[Parameter] public string? GutterToolTip { get; set; }

	// The tooltip the gutters have, so that only a change is set on them
	private string? _gutterToolTipShown;

	/// <summary>
	/// Gets a collection of child panels.
	/// </summary>
	private List<PDSplitPanel> Panels { get; } = [];

	/// <summary>
	/// Adds the given panel to the list of available panels.
	/// </summary>
	/// <param name="panel">The PDSplitPanel to be added.</param>
	public void AddPanel(PDSplitPanel panel)
	{
		Panels.Add(panel);
		StateHasChanged();
	}

	/// <inheritdoc />
	protected async override Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await InitializeSplitAsync().ConfigureAwait(true);
		}
		else
		{
			await FollowGutterToolTipAsync().ConfigureAwait(true);
		}
	}

	private async Task InitializeSplitAsync()
	{
		try
		{
			var ids = Panels.Select(x => $"#{x.Id}").ToArray();
			var pcts = GetPercentages();
			_module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./_content/PanoramicData.Blazor/PDSplitter.razor.js").ConfigureAwait(true);
			if (_module != null)
			{
				var available = await _module.InvokeAsync<bool>("hasSplitJs").ConfigureAwait(true);
				if (!available)
				{
					throw new PDSplitterException($"To use the {nameof(PDSplitter)} component you must include the split.js library");
				}

				_dotNetRef = DragEnd.HasDelegate || SizesReset.HasDelegate ? DotNetObjectReference.Create(this) : null;
				_gutterToolTipShown = GutterToolTip;
				await _module.InvokeVoidAsync("initialize", Id, ids, BuildOptions(pcts), _dotNetRef, GetResetSizes(pcts), GutterToolTip).ConfigureAwait(true);
				await StartedAsync().ConfigureAwait(true);
			}
		}
		catch
		{
			// BC-40 - fast page switching in Server Side blazor can lead to OnAfterRender call after page / objects disposed
		}
	}

	private int[] GetPercentages()
	{
		var sizesSum = Convert.ToDouble(Panels.Select(x => x.Size).Sum());
		return [.. Panels.Select(x => (int)Math.Round((x.Size / sizesSum) * 100))];
	}

	private double[]? GetResetSizes(int[] pcts) => SizesReset.HasDelegate ? DefaultSizes ?? [.. pcts.Select(pct => (double)pct)] : null;

	private SplitOptions BuildOptions(int[] pcts) => new()
	{
		Direction = Direction.ToString().ToLowerInvariant(),
		MinSize = [.. Panels.Select(x => x.MinSize)],
		ExpandToMin = ExpandToMin,
		Sizes = pcts,
		GutterSize = GutterSize,
		GutterAlign = GutterAlign,
		SnapOffset = SnapOffset,
		DragInterval = DragInterval,
		Cursor = Direction == SplitDirection.Horizontal ? "col-resize" : "row-resize"
	};
	private async Task FollowGutterToolTipAsync()
	{
		if (!_isStarted || _module is null || GutterToolTip == _gutterToolTipShown)
		{
			return;
		}

		_gutterToolTipShown = GutterToolTip;
		try
		{
			await _module.InvokeVoidAsync("setGutterToolTip", Id, GutterToolTip).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
		}
	}

	/// <summary>
	/// Returns the current sizes of the panels as percentages.
	/// </summary>
	/// <returns>An array of percentage sizes, one per panel.</returns>
	public async Task<double[]> GetSizesAsync()
	{
		if (_module != null)
		{
			try
			{
				return await _module.InvokeAsync<double[]>("getSizes", Id).ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}
		}

		return [];
	}

	private async Task StartedAsync()
	{
		_isStarted = true;
		if (_sizesBeforeStart is { } sizes)
		{
			_sizesBeforeStart = null;
			await SetSizesAsync(sizes).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Sets the sizes of the panels as percentages. Sizes set while split.js is still starting are applied once it has.
	/// </summary>
	/// <param name="sizes">An array of percentage sizes to apply, one per panel.</param>
	public async Task SetSizesAsync(double[] sizes)
	{
		if (!_isStarted)
		{
			_sizesBeforeStart = sizes;
			return;
		}

		if (_module != null)
		{
			try
			{
				await _module.InvokeVoidAsync("setSizes", Id, sizes).ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}
		}
	}

	/// <summary>
	/// Called by split.js when the user stops dragging a gutter.
	/// </summary>
	/// <param name="sizes">Each panel's new size as a percentage.</param>
	[JSInvokable]
	public Task OnDragEnd(double[] sizes) => DragEnd.InvokeAsync(sizes);

	/// <summary>
	/// Called by split.js when the user double-clicks a gutter and the panels are back at their default sizes.
	/// </summary>
	/// <param name="sizes">Each panel's size as a percentage.</param>
	[JSInvokable]
	public Task OnSizesReset(double[] sizes) => SizesReset.InvokeAsync(sizes);

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		try
		{
			GC.SuppressFinalize(this);
			_dotNetRef?.Dispose();
			if (_module != null)
			{
				await _module.InvokeVoidAsync("destroy", Id).ConfigureAwait(true);
				await _module.DisposeAsync().ConfigureAwait(true);
			}
		}
		catch
		{
			// BC-40 - the circuit may already be gone, in which case there is no JavaScript side left to tear down
		}
	}
}

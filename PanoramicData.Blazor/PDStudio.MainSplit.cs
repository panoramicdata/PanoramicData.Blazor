namespace PanoramicData.Blazor;

/// <summary>
/// The main split between the editor and the tabs below it, which a host may remember as the user leaves it, and
/// which double-clicking puts back to <see cref="PDStudioOptions.MainSplitSizes"/>, as the left panel's edge does for
/// its width.
/// </summary>
public partial class PDStudio
{
	/// <summary>
	/// Gets or sets the main split's sizes as percentages, the editor's then the tabs', as the user last left them; null
	/// for <see cref="PDStudioOptions.MainSplitSizes"/>. Sizes given later, such as ones a host reads once the page is
	/// live, move the split to them.
	/// </summary>
	[Parameter] public double[]? MainSplitSizes { get; set; }

	/// <summary>Gets or sets the main split; set by the markup's <c>@ref</c>.</summary>
	internal PDSplitter? MainSplitterRef { get; set; }

	// The sizes the main split shows, as far as the studio knows, and sizes it is still to be moved to
	private double[]? _mainSplitShown;
	private double[]? _mainSplitToApply;

	/// <summary>
	/// Raised with the main split's new sizes when the user drags it, or null when they double-click it back to
	/// <see cref="PDStudioOptions.MainSplitSizes"/>, so a host can remember it. Without a handler the split is neither
	/// reported nor reset.
	/// </summary>
	[Parameter] public EventCallback<double[]?> MainSplitSizesChanged { get; set; }

	private double[] ShownMainSplitSizes => MainSplitSizes is { Length: 2 } sizes ? sizes : Options.MainSplitSizes;

	private EventCallback<double[]> MainSplitDragEnd => MainSplitSizesChanged.HasDelegate
		? EventCallback.Factory.Create<double[]>(this, OnMainSplitDraggedAsync)
		: default;

	// Only with a handler, as only then does a double-click reset the split, which the tooltip says it does
	private string? MainSplitToolTip => MainSplitSizesChanged.HasDelegate ? Options.MainSplitResizeToolTip : null;

	private EventCallback<double[]> MainSplitReset => MainSplitSizesChanged.HasDelegate
		? EventCallback.Factory.Create<double[]>(this, OnMainSplitResetAsync)
		: default;

	private Task OnMainSplitDraggedAsync(double[] sizes)
	{
		_mainSplitShown = sizes;
		return MainSplitSizesChanged.InvokeAsync(sizes);
	}

	private Task OnMainSplitResetAsync(double[] sizes)
	{
		ArgumentNullException.ThrowIfNull(sizes);
		_mainSplitShown = Options.MainSplitSizes;
		return MainSplitSizesChanged.InvokeAsync(null);
	}

	// A split shown afresh is laid out from the sizes; one already shown is moved to sizes that differ from its own
	private void TakeMainSplitSizes()
	{
		if (!Options.ShowOutputPanel)
		{
			_mainSplitShown = null;
			_mainSplitToApply = null;
			return;
		}

		var wanted = ShownMainSplitSizes;
		if (_mainSplitShown is not null && !_mainSplitShown.SequenceEqual(wanted))
		{
			_mainSplitToApply = wanted;
		}

		_mainSplitShown = wanted;
	}

	private async Task ApplyMainSplitSizesAsync()
	{
		if (_mainSplitToApply is not { } sizes || MainSplitterRef is null)
		{
			return;
		}

		_mainSplitToApply = null;
		await MainSplitterRef.SetSizesAsync(sizes).ConfigureAwait(true);
	}
}

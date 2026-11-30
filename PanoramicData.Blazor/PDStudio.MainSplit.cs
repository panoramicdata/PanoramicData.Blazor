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
	/// for <see cref="PDStudioOptions.MainSplitSizes"/>. Read when the split is first shown.
	/// </summary>
	[Parameter] public double[]? MainSplitSizes { get; set; }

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

	private EventCallback<double[]> MainSplitReset => MainSplitSizesChanged.HasDelegate
		? EventCallback.Factory.Create<double[]>(this, OnMainSplitResetAsync)
		: default;

	private Task OnMainSplitDraggedAsync(double[] sizes) => MainSplitSizesChanged.InvokeAsync(sizes);

	private Task OnMainSplitResetAsync(double[] sizes)
	{
		ArgumentNullException.ThrowIfNull(sizes);
		return MainSplitSizesChanged.InvokeAsync(null);
	}
}

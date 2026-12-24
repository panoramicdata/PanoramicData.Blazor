namespace PanoramicData.Blazor.Models;

/// <summary>
/// Says when a <see cref="PDTree{TItem}"/> shows the funnel that opens a node's child filter. An open filter box is
/// always shown, and so is the funnel on a device that cannot hover.
/// </summary>
public enum TreeFilterVisibility
{
	/// <summary>
	/// While the pointer is over the node's row, or over the tree for the top-level nodes' filter.
	/// </summary>
	Hover,

	/// <summary>
	/// As <see cref="Hover"/>, and also while the node is selected.
	/// </summary>
	HoverOrSelected,

	/// <summary>
	/// All the time.
	/// </summary>
	Always
}

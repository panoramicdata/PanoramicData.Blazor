namespace PanoramicData.Blazor.Models;

/// <summary>
/// How a <see cref="PDTree{TItem}"/> pages and filters the children of a node, and how its pager and filter look.
/// </summary>
/// <remarks>
/// Set for one tree through <see cref="PDTree{TItem}.Options"/>, or for every tree in an app through
/// <see cref="PanoramicDataBlazorOptions.Tree"/>. A tree's own options replace the app's rather than adding to them: to
/// change one thing, inject the app's <see cref="PDTreeOptions"/> and use <c>with</c>. The parameters
/// <see cref="PDTree{TItem}.ChildPageType"/>, <see cref="PDTree{TItem}.ChildPageSize"/>,
/// <see cref="PDTree{TItem}.AllowChildFilter"/> and <see cref="PDTree{TItem}.ChildFilterThreshold"/> win over both.
/// </remarks>
public record PDTreeOptions
{
	/// <summary>Gets or sets whether a node's children are shown a page at a time.</summary>
	public PageType ChildPageType { get; set; } = PageType.Paged;

	/// <summary>Gets or sets the number of children on a page. A value below 1 is read as 1.</summary>
	public int ChildPageSize { get; set; } = 100;

	/// <summary>Gets or sets whether the pager shows the range of items on the page, as in "26 - 40 of 40".</summary>
	public bool ShowChildPageRange { get; set; } = true;

	/// <summary>Gets or sets whether the pager shows the page number, as in "Page 2 of 2".</summary>
	public bool ShowChildPageNumber { get; set; }

	/// <summary>Gets or sets whether the pager's buttons scroll back to the start of the page they show.</summary>
	public bool ScrollToPageStart { get; set; } = true;

	/// <summary>
	/// Gets or sets the CSS class of the pager's buttons, such as "btn btn-sm btn-secondary". Empty draws small
	/// borderless buttons, sized and coloured by the <c>--pd-tree-pager-*</c> CSS variables.
	/// </summary>
	public string ChildPagerButtonCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the icon CSS class of the pager's first page button.</summary>
	public string FirstPageIconCssClass { get; set; } = "fas fa-angle-double-left";

	/// <summary>Gets or sets the icon CSS class of the pager's previous page button.</summary>
	public string PreviousPageIconCssClass { get; set; } = "fas fa-angle-left";

	/// <summary>Gets or sets the icon CSS class of the pager's next page button.</summary>
	public string NextPageIconCssClass { get; set; } = "fas fa-angle-right";

	/// <summary>Gets or sets the icon CSS class of the pager's last page button.</summary>
	public string LastPageIconCssClass { get; set; } = "fas fa-angle-double-right";

	/// <summary>Gets or sets whether a node with enough children offers a filter of them.</summary>
	public bool AllowChildFilter { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the top-level nodes offer a filter too, in the tree's top corner. Has no effect when
	/// <see cref="AllowChildFilter"/> is false.
	/// </summary>
	public bool AllowTopLevelFilter { get; set; } = true;

	/// <summary>Gets or sets the fewest children a node must have to offer a filter. A value below 1 is read as 1.</summary>
	public int ChildFilterThreshold { get; set; } = 20;

	/// <summary>Gets or sets when the funnel that opens a filter is shown.</summary>
	public TreeFilterVisibility ChildFilterVisibility { get; set; } = TreeFilterVisibility.HoverOrSelected;

	/// <summary>Gets or sets whether a filter in use shows how many children match, as in "10 of 40".</summary>
	public bool ShowChildFilterCount { get; set; } = true;

	/// <summary>Gets or sets the text shown in an empty filter box.</summary>
	public string ChildFilterPlaceholder { get; set; } = "Filter by name";

	/// <summary>Gets or sets the icon CSS class of the button that opens a filter.</summary>
	public string ChildFilterIconCssClass { get; set; } = "fas fa-filter";

	/// <summary>Gets or sets the icon CSS class of the button, inside the filter box, that clears the filter.</summary>
	public string ChildFilterClearIconCssClass { get; set; } = "fas fa-times";
}

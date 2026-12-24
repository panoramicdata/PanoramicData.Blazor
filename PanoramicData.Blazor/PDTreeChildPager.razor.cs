using System.Globalization;

namespace PanoramicData.Blazor;

/// <summary>
/// The row after the last child of a <see cref="PDTree{TItem}"/> node whose children are paged: buttons that move between
/// the pages, around the range of items shown and the page number, whichever of them <see cref="PDTreeOptions"/> shows.
/// </summary>
/// <typeparam name="TItem">The type of the data item associated with each tree node.</typeparam>
public partial class PDTreeChildPager<TItem> where TItem : class
{
	/// <summary>
	/// Gets or sets the tree the row belongs to.
	/// </summary>
	[CascadingParameter(Name = "Tree")]
	public PDTree<TItem> Tree { get; set; } = null!;

	/// <summary>
	/// Gets or sets the node whose children the row pages.
	/// </summary>
	[Parameter, EditorRequired] public TreeNode<TItem> ParentNode { get; set; } = null!;

	/// <summary>
	/// Gets or sets whether the row is among the tree's top-level nodes.
	/// </summary>
	[Parameter] public bool IsTopLevel { get; set; }

	private PDTreeOptions Options => Tree.CurrentOptions;

	private int PageCount => Tree.GetChildPageCount(ParentNode);

	private int PageIndex => ParentNode.ChildPageIndex;

	// a host may take away the space a leaf's missing expander leaves, which nodes with an expander still take up
	private bool HasExpandersAbove => Tree.GetVisibleChildNodes(ParentNode).Any(node => !node.Isleaf);

	// with two pages, previous and next already are the first and the last
	private bool HasEndButtons => PageCount > 2;

	private string ButtonCssClass => string.IsNullOrWhiteSpace(Options.ChildPagerButtonCssClass)
		? "pdtree-child-pager-button plain"
		: $"pdtree-child-pager-button {Options.ChildPagerButtonCssClass}";

	private string PageText => $"Page {Format(PageIndex + 1)} of {Format(PageCount)}";

	private string RangeText
	{
		get
		{
			var size = Math.Max(1, Tree.ChildPageSize);
			var count = Tree.GetMatchingChildNodes(ParentNode).Count;
			var last = Math.Min(count, (PageIndex + 1) * size);
			return $"{Format((PageIndex * size) + 1)} - {Format(last)} of {Format(count)}";
		}
	}

	private static string Format(int number) => number.ToString("N0", CultureInfo.CurrentCulture);
}

using System.Globalization;

namespace PanoramicData.Blazor;

/// <summary>
/// The row after the last child of a <see cref="PDTree{TItem}"/> node whose children are paged: buttons that move between
/// the pages, the page shown and the range of items on it.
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
	/// Gets or sets whether the row is among the tree's top-level nodes, which are not indented.
	/// </summary>
	[Parameter] public bool IsTopLevel { get; set; }

	private int MatchCount => Tree.GetMatchingChildNodes(ParentNode).Count;

	private int PageCount => Tree.GetChildPageCount(ParentNode);

	private int PageIndex => ParentNode.ChildPageIndex;

	private string PageNumberText => (PageIndex + 1).ToString("N0", CultureInfo.CurrentCulture);

	private string PageCountText => PageCount.ToString("N0", CultureInfo.CurrentCulture);

	private string RangeText
	{
		get
		{
			var size = Math.Max(1, Tree.ChildPageSize);
			var count = MatchCount;
			var first = (PageIndex * size) + 1;
			var last = Math.Min(count, (PageIndex + 1) * size);
			var culture = CultureInfo.CurrentCulture;
			return $"Showing {first.ToString("N0", culture)} - {last.ToString("N0", culture)} of {count.ToString("N0", culture)}";
		}
	}

	private async Task MoveFirstAsync(MouseEventArgs args) => await MoveToAsync(args, 0).ConfigureAwait(true);

	private async Task MovePreviousAsync(MouseEventArgs args) => await MoveToAsync(args, PageIndex - 1).ConfigureAwait(true);

	private async Task MoveNextAsync(MouseEventArgs args) => await MoveToAsync(args, PageIndex + 1).ConfigureAwait(true);

	private async Task MoveLastAsync(MouseEventArgs args) => await MoveToAsync(args, PageCount - 1).ConfigureAwait(true);

	private async Task MoveToAsync(MouseEventArgs args, int pageIndex)
	{
		ArgumentNullException.ThrowIfNull(args);
		await Tree.SetChildPageAsync(ParentNode, pageIndex).ConfigureAwait(true);
	}
}

using System.Globalization;

namespace PanoramicData.Blazor;

/// <summary>
/// The first child row of a <see cref="PDTree{TItem}"/> node whose children are paged: a box that filters the children
/// by their text.
/// </summary>
/// <typeparam name="TItem">The type of the data item associated with each tree node.</typeparam>
public partial class PDTreeChildFilter<TItem> where TItem : class
{
	/// <summary>
	/// Gets or sets the tree the row belongs to.
	/// </summary>
	[CascadingParameter(Name = "Tree")]
	public PDTree<TItem> Tree { get; set; } = null!;

	/// <summary>
	/// Gets or sets the node whose children the row filters.
	/// </summary>
	[Parameter, EditorRequired] public TreeNode<TItem> ParentNode { get; set; } = null!;

	/// <summary>
	/// Gets or sets whether the row is among the tree's top-level nodes, which are not indented.
	/// </summary>
	[Parameter] public bool IsTopLevel { get; set; }

	private string CountText
	{
		get
		{
			var total = ParentNode.Nodes?.Count ?? 0;
			return ParentNode.ChildFilter.Trim().Length == 0
				? $"{total.ToString("N0", CultureInfo.CurrentCulture)} items"
				: $"{Tree.GetMatchingChildNodes(ParentNode).Count.ToString("N0", CultureInfo.CurrentCulture)} of {total.ToString("N0", CultureInfo.CurrentCulture)} match";
		}
	}

	private async Task OnInputAsync(ChangeEventArgs args)
		=> await Tree.SetChildFilterAsync(ParentNode, args.Value?.ToString()).ConfigureAwait(true);
}

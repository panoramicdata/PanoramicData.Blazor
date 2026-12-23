using System.Globalization;

namespace PanoramicData.Blazor;

/// <summary>
/// The filter offered in the row of a <see cref="PDTree{TItem}"/> node with many children: a funnel that opens a box
/// which shows only the children whose text contains what is typed.
/// </summary>
/// <typeparam name="TItem">The type of the data item associated with each tree node.</typeparam>
public partial class PDTreeChildFilter<TItem> where TItem : class
{
	private bool _isOpen;
	private bool _focusPending;

	/// <summary>
	/// Gets or sets the tree the filter belongs to.
	/// </summary>
	[CascadingParameter(Name = "Tree")]
	public PDTree<TItem> Tree { get; set; } = null!;

	/// <summary>
	/// Gets or sets the node whose children are filtered.
	/// </summary>
	[Parameter, EditorRequired] public TreeNode<TItem> ParentNode { get; set; } = null!;

	/// <summary>
	/// Gets or sets whether the filter is for the tree's top-level nodes, which have no row of their own to hover over,
	/// so its funnel is always shown.
	/// </summary>
	[Parameter] public bool IsTopLevel { get; set; }

	/// <summary>
	/// Gets or sets whether the funnel is shown without the pointer being over the row, as it is for a selected node.
	/// </summary>
	[Parameter] public bool IsRevealed { get; set; }

	private ElementReference _inputRef;

	private ElementReference InputRef
	{
		get => _inputRef;
		set => _inputRef = value;
	}

	private bool IsBoxShown => _isOpen || ParentNode.ChildFilter.Length > 0;

	private string CssClass
	{
		get
		{
			var css = IsTopLevel ? "pdtree-child-filter top-level" : "pdtree-child-filter";
			return IsTopLevel || IsRevealed || IsBoxShown ? css + " revealed" : css;
		}
	}

	private string ToggleText
		=> $"Filter the {(ParentNode.Nodes?.Count ?? 0).ToString("N0", CultureInfo.CurrentCulture)} items under {ParentNode.Text}";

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

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (_focusPending && IsBoxShown)
		{
			_focusPending = false;
			await InputRef.FocusAsync().ConfigureAwait(true);
		}
	}

	private void Open()
	{
		_isOpen = true;
		_focusPending = true;
	}

	private async Task ClearAsync()
	{
		_isOpen = false;
		await Tree.SetChildFilterAsync(ParentNode, string.Empty).ConfigureAwait(true);
	}

	// An empty box closes when it loses focus; one holding a filter stays, so the filter stays in sight
	private void OnInputBlur()
	{
		if (ParentNode.ChildFilter.Length == 0)
		{
			_isOpen = false;
		}
	}

	private async Task OnInputKeyDownAsync(KeyboardEventArgs args)
	{
		if (args.Key == "Escape")
		{
			await ClearAsync().ConfigureAwait(true);
		}
	}

	private async Task OnFilterChangedAsync(string? filter)
		=> await Tree.SetChildFilterAsync(ParentNode, filter).ConfigureAwait(true);
}

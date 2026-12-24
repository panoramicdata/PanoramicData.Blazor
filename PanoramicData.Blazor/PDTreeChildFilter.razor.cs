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
	/// Gets or sets whether the filter is for the tree's top-level nodes, which have no parent row to put it in, so it
	/// floats in the tree's top corner.
	/// </summary>
	[Parameter] public bool IsTopLevel { get; set; }

	/// <summary>
	/// Gets or sets whether the funnel is shown without the pointer being over the row, or the tree at the top level.
	/// </summary>
	[Parameter] public bool IsRevealed { get; set; }

	private PDTreeOptions Options => Tree.CurrentOptions;

	private ElementReference _inputRef;

	private ElementReference InputRef
	{
		get => _inputRef;
		set => _inputRef = value;
	}

	private bool IsBoxShown => _isOpen || ParentNode.ChildFilter.Length > 0;

	private bool IsFiltering => ParentNode.ChildFilter.Trim().Length > 0;

	private string CssClass
	{
		get
		{
			var css = IsTopLevel ? "pdtree-child-filter top-level" : "pdtree-child-filter";
			return IsRevealed || IsBoxShown ? css + " revealed" : css;
		}
	}

	private int TotalCount => ParentNode.Nodes?.Count ?? 0;

	private string ToggleText => IsTopLevel
		? $"Filter the {Format(TotalCount)} top-level items"
		: $"Filter the {Format(TotalCount)} items under {ParentNode.Text}";

	private string CountText => $"{Format(Tree.GetMatchingChildNodes(ParentNode).Count)} of {Format(TotalCount)}";

	private static string Format(int number) => number.ToString("N0", CultureInfo.CurrentCulture);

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

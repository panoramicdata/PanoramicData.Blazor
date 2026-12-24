namespace PanoramicData.Blazor;

/// <summary>
/// Paging and filtering of a node's child nodes in the <see cref="PDTree{TItem}"/>. Each setting comes from a parameter
/// set on the tree, then <see cref="Options"/>, then the app-wide options.
/// </summary>
public partial class PDTree<TItem>
{
	private readonly HashSet<string> _givenParameters = [];

	[Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

	/// <summary>
	/// Gets or sets how the tree pages and filters the children of a node, and how its pager and filter look. Unset uses
	/// the app-wide options given to
	/// <see cref="Extensions.ServiceExtensions.AddPanoramicDataBlazor(IServiceCollection, Action{PanoramicDataBlazorOptions})"/>.
	/// </summary>
	[Parameter] public PDTreeOptions? Options { get; set; }

	/// <summary>
	/// Gets the options in use, with the tree's own parameters applied. A copy, so the pager, the filter and the nodes'
	/// render check see a change made to the original only when the tree is next given its parameters.
	/// </summary>
	internal PDTreeOptions CurrentOptions { get; private set; } = new();

	/// <summary>
	/// Gets or sets whether a node's child nodes are shown a page at a time. Unset uses
	/// <see cref="PDTreeOptions.ChildPageType"/>, <see cref="PageType.Paged"/> by default:
	/// a node with more than <see cref="ChildPageSize"/> children shows one page of them, with a pager row after them.
	/// <see cref="PageType.Unpaged"/> shows every child, as earlier versions did.
	/// </summary>
	[Parameter] public PageType ChildPageType { get; set; } = PageType.Paged;

	/// <summary>
	/// Gets or sets the number of child nodes on a page when <see cref="ChildPageType"/> is <see cref="PageType.Paged"/>.
	/// Unset uses <see cref="PDTreeOptions.ChildPageSize"/>, 100 by default; a value below 1 is read as 1.
	/// </summary>
	[Parameter] public int ChildPageSize { get; set; } = 100;

	/// <summary>
	/// Gets or sets whether an expanded node with at least <see cref="ChildFilterThreshold"/> children offers, in its own
	/// row, a filter that shows only the children whose text contains what is typed, ignoring case. Unset uses
	/// <see cref="PDTreeOptions.AllowChildFilter"/>, true by default; independent of <see cref="ChildPageType"/>.
	/// </summary>
	[Parameter] public bool AllowChildFilter { get; set; } = true;

	/// <summary>
	/// Gets or sets the fewest children a node must have before it offers a filter. Unset uses
	/// <see cref="PDTreeOptions.ChildFilterThreshold"/>, 20 by default; a value below 1 is read as 1.
	/// </summary>
	[Parameter] public int ChildFilterThreshold { get; set; } = 20;

	private int PageSize => Math.Max(1, ChildPageSize);

	private TreeNode<TItem>? _pageStartToScrollTo;

	/// <summary>
	/// Gets the node whose children are the tree's top-level nodes: the root, or its only child when the root is hidden.
	/// </summary>
	private TreeNode<TItem> TopLevelParent => !ShowRoot && RootNode.Nodes is { Count: 1 } nodes ? nodes[0] : RootNode;

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters)
	{
		foreach (var parameter in parameters)
		{
			_givenParameters.Add(parameter.Name);
		}

		return base.SetParametersAsync(parameters);
	}

	private void ApplyOptions()
	{
		var options = Options ?? ServiceProvider.GetService(typeof(PDTreeOptions)) as PDTreeOptions ?? new PDTreeOptions();
		ChildPageType = GivenOr(nameof(ChildPageType), ChildPageType, options.ChildPageType);
		ChildPageSize = GivenOr(nameof(ChildPageSize), ChildPageSize, options.ChildPageSize);
		AllowChildFilter = GivenOr(nameof(AllowChildFilter), AllowChildFilter, options.AllowChildFilter);
		ChildFilterThreshold = GivenOr(nameof(ChildFilterThreshold), ChildFilterThreshold, options.ChildFilterThreshold);
		CurrentOptions = options with
		{
			ChildPageType = ChildPageType,
			ChildPageSize = ChildPageSize,
			AllowChildFilter = AllowChildFilter,
			ChildFilterThreshold = ChildFilterThreshold
		};
	}

	private T GivenOr<T>(string parameterName, T given, T option)
		=> _givenParameters.Contains(parameterName) ? given : option;

	/// <summary>
	/// Gets whether the given node's children can be filtered: <see cref="AllowChildFilter"/> is set and the node has
	/// at least <see cref="ChildFilterThreshold"/> children. The parent of the top-level nodes also needs
	/// <see cref="PDTreeOptions.AllowTopLevelFilter"/>.
	/// </summary>
	/// <param name="node">The parent node.</param>
	public bool CanFilterChildren(TreeNode<TItem> node)
	{
		ArgumentNullException.ThrowIfNull(node);
		return AllowChildFilter
			&& node.Nodes?.Count >= Math.Max(1, ChildFilterThreshold)
			&& (CurrentOptions.AllowTopLevelFilter || node != TopLevelParent);
	}

	/// <summary>
	/// Gets whether the given node's child nodes are paged: <see cref="ChildPageType"/> is <see cref="PageType.Paged"/>
	/// and the node has more than <see cref="ChildPageSize"/> children.
	/// </summary>
	/// <param name="node">The parent node.</param>
	public bool IsChildPaged(TreeNode<TItem> node)
	{
		ArgumentNullException.ThrowIfNull(node);
		return ChildPageType == PageType.Paged && node.Nodes?.Count > PageSize;
	}

	/// <summary>
	/// Gets the given node's child nodes that its <see cref="TreeNode{T}.ChildFilter"/> lets through, in order: every
	/// child when there is no filter or the node's children cannot be filtered.
	/// </summary>
	/// <param name="node">The parent node.</param>
	public IReadOnlyList<TreeNode<TItem>> GetMatchingChildNodes(TreeNode<TItem> node)
	{
		ArgumentNullException.ThrowIfNull(node);
		if (node.Nodes is null)
		{
			return [];
		}

		var filter = node.ChildFilter.Trim();
		if (filter.Length == 0 || !CanFilterChildren(node))
		{
			return node.Nodes;
		}

		return [.. node.Nodes.Where(child => child.Text.Contains(filter, StringComparison.OrdinalIgnoreCase))];
	}

	/// <summary>
	/// Gets the number of pages of the given node's matching child nodes, at least one.
	/// </summary>
	/// <param name="node">The parent node.</param>
	public int GetChildPageCount(TreeNode<TItem> node) => PageCountOf(GetMatchingChildNodes(node).Count);

	/// <summary>
	/// Gets the child nodes drawn under the given node: every child when they are not paged, otherwise the current page
	/// of those that match its filter.
	/// </summary>
	/// <param name="node">The parent node.</param>
	public IReadOnlyList<TreeNode<TItem>> GetVisibleChildNodes(TreeNode<TItem> node)
	{
		var matches = GetMatchingChildNodes(node);
		if (!IsChildPaged(node))
		{
			return matches;
		}

		// children removed or filtered out since the page was chosen can leave it past the last page
		node.ChildPageIndex = Math.Clamp(node.ChildPageIndex, 0, PageCountOf(matches.Count) - 1);
		return [.. matches.Skip(node.ChildPageIndex * PageSize).Take(PageSize)];
	}

	/// <summary>
	/// Shows the given page, from zero, of the node's child nodes, clamped to the pages there are.
	/// </summary>
	/// <param name="node">The parent node.</param>
	/// <param name="pageIndex">The index of the page to show, from zero.</param>
	public async Task SetChildPageAsync(TreeNode<TItem> node, int pageIndex)
	{
		var clamped = Math.Clamp(pageIndex, 0, GetChildPageCount(node) - 1);
		if (clamped == node.ChildPageIndex)
		{
			return;
		}

		node.ChildPageIndex = clamped;
		RefreshNode(node);
		await InvokeAsync(StateHasChanged).ConfigureAwait(true);
	}

	/// <summary>
	/// Shows the given page as the pager's buttons do: then scrolls back to its start, unless
	/// <see cref="PDTreeOptions.ScrollToPageStart"/> is off.
	/// </summary>
	/// <param name="node">The parent node.</param>
	/// <param name="pageIndex">The index of the page to show, from zero.</param>
	internal Task TurnToChildPageAsync(TreeNode<TItem> node, int pageIndex)
	{
		_pageStartToScrollTo = CurrentOptions.ScrollToPageStart ? node : null;
		return SetChildPageAsync(node, pageIndex);
	}

	// Runs after the page is drawn. "nearest" leaves the scroll position alone when the start is already in sight
	private async Task ScrollToPageStartAsync()
	{
		if (_pageStartToScrollTo is not { } parent || _commonModule is null)
		{
			return;
		}

		_pageStartToScrollTo = null;

		// the top-level nodes have no parent row to scroll to
		var row = parent;
		if (parent == TopLevelParent)
		{
			if (GetVisibleChildNodes(parent) is not { Count: > 0 } topLevelNodes)
			{
				return;
			}

			row = topLevelNodes[0];
		}

		try
		{
			await _commonModule.InvokeVoidAsync("scrollIntoViewEx", $"#tree-node-{row.Id} > .pdtreenode_header", "auto", "nearest", "nearest").ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
		}
	}

	/// <summary>
	/// Shows, from their first page, only the node's child nodes whose text contains the given filter, ignoring case.
	/// An empty or null filter shows every child.
	/// </summary>
	/// <param name="node">The parent node.</param>
	/// <param name="filter">The text to look for.</param>
	public async Task SetChildFilterAsync(TreeNode<TItem> node, string? filter)
	{
		ArgumentNullException.ThrowIfNull(node);
		var text = filter ?? string.Empty;
		if (text == node.ChildFilter)
		{
			return;
		}

		node.ChildFilter = text;
		node.ChildPageIndex = 0;
		RefreshNode(node);
		await InvokeAsync(StateHasChanged).ConfigureAwait(true);
	}

	private int PageCountOf(int count) => Math.Max(1, (count + PageSize - 1) / PageSize);

	/// <summary>
	/// Moves each node above the given one to the page that shows it, clearing a filter that hides it.
	/// </summary>
	/// <param name="node">The node to show.</param>
	private void RevealNode(TreeNode<TItem> node)
	{
		for (var child = node; child.ParentNode is { } parent; child = parent)
		{
			if (RevealChild(parent, child))
			{
				RefreshNode(parent);
			}
		}
	}

	/// <summary>
	/// Moves the parent to the page that shows the child, clearing a filter that hides it.
	/// </summary>
	/// <returns>True if the parent's page or filter changed.</returns>
	private bool RevealChild(TreeNode<TItem> parent, TreeNode<TItem> child)
	{
		var filterCleared = false;
		var index = IndexOf(GetMatchingChildNodes(parent), child);
		if (index < 0 && parent.ChildFilter.Length > 0)
		{
			parent.ChildFilter = string.Empty;
			filterCleared = true;
			index = IndexOf(parent.Nodes!, child);
		}

		if (index < 0 || !IsChildPaged(parent) || index / PageSize == parent.ChildPageIndex)
		{
			return filterCleared;
		}

		parent.ChildPageIndex = index / PageSize;
		return true;
	}

	/// <summary>
	/// Gets the node drawn after the given one, skipping child nodes on another page or filtered out.
	/// </summary>
	/// <param name="node">The node to start from.</param>
	internal TreeNode<TItem>? GetNextVisibleNode(TreeNode<TItem> node)
	{
		if (node.IsExpanded && GetVisibleChildNodes(node) is { Count: > 0 } children)
		{
			return children[0];
		}

		for (var child = node; child.ParentNode is { } parent; child = parent)
		{
			var siblings = GetVisibleChildNodes(parent);
			var index = IndexOf(siblings, child);
			if (index > -1 && index < siblings.Count - 1)
			{
				return siblings[index + 1];
			}
		}

		return null;
	}

	/// <summary>
	/// Gets the node drawn before the given one, skipping child nodes on another page or filtered out.
	/// </summary>
	/// <param name="node">The node to start from.</param>
	internal TreeNode<TItem>? GetPreviousVisibleNode(TreeNode<TItem> node)
	{
		if (node.ParentNode is not { } parent)
		{
			return null;
		}

		var siblings = GetVisibleChildNodes(parent);
		var index = IndexOf(siblings, node);
		if (index <= 0)
		{
			return index == 0 ? parent : null;
		}

		var previous = siblings[index - 1];
		while (previous.IsExpanded && GetVisibleChildNodes(previous) is { Count: > 0 } children)
		{
			previous = children[^1];
		}

		return previous;
	}

	private static int IndexOf(IReadOnlyList<TreeNode<TItem>> nodes, TreeNode<TItem> node)
	{
		for (var i = 0; i < nodes.Count; i++)
		{
			if (nodes[i] == node)
			{
				return i;
			}
		}

		return -1;
	}
}

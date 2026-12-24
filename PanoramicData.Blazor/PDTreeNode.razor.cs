namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that renders a single node within a <see cref="PDTree{TItem}"/> hierarchy.
/// </summary>
public partial class PDTreeNode<TItem> where TItem : class
{
	private IJSObjectReference? _commonModule;
	private int _dragOverCount;

	// Everything ShouldRender compares against, taken from the previous render. Node itself is a
	// mutable, long-lived instance (expand/collapse mutate it in place rather than replacing it), so
	// reference equality on Node alone would miss those changes — each piece of state the markup
	// actually reads is captured individually instead. A record struct's generated equality (reference
	// equality for the Node/Nodes fields, since neither TreeNode<TItem> nor List<T> overrides Equals)
	// does the comparison in one expression rather than a long hand-written || chain.
	private readonly record struct RenderSnapshot(
		TreeNode<TItem>? Node,
		TItem? Data,
		string Text,
		string IconCssClass,
		bool IsExpanded,
		bool IsSelected,
		bool IsEditing,
		List<TreeNode<TItem>>? Nodes,
		int RenderVersion,
		bool ShowLines,
		bool AllowDrag,
		bool AllowDrop,
		bool AllowDropInBetween,
		int DragOverCount,
		(DropPosition? Line, bool Into, bool Valid) DropIndicator,
		PDTreeOptions Options);

	private RenderSnapshot _lastRenderSnapshot;

	/// <inheritdoc />
	protected override bool ShouldRender()
	{
		// a drag-over event needs no render of its own: the tree re-renders when the indicator moves
		if (_skipRender)
		{
			_skipRender = false;
			return false;
		}

		if (Tree?.OptimizeRendering != true || Node is null)
		{
			return true;
		}

		// Data, Text and IconCssClass are included alongside Node itself because PDTree.ApplyItem
		// refreshes an existing node in place — same TreeNode instance, new Data/Text/IconCssClass —
		// when a refresh merges updated items into the tree by key rather than rebuilding it.
		var node = Node;
		var snapshot = new RenderSnapshot(
			node, node.Data, node.Text, node.IconCssClass, node.IsExpanded, node.IsSelected,
			node.IsEditing, node.Nodes, node.RenderVersion, ShowLines, AllowDrag, AllowDrop,
			AllowDropInBetween, _dragOverCount, DropIndicatorSnapshot, Tree.CurrentOptions);

		var changed = snapshot != _lastRenderSnapshot;
		_lastRenderSnapshot = snapshot;

		return changed;
	}

	/// <summary>
	/// Gets the injected JavaScript runtime.
	/// </summary>
	[Inject] public IJSRuntime JSRuntime { get; set; } = null!;

	/// <summary>
	/// The parent PDTable instance.
	/// </summary>
	[CascadingParameter(Name = "Tree")]
	public PDTree<TItem> Tree { get; set; } = null!;

	/// <summary>
	/// Provides access to the parent DragContext if it exists.
	/// </summary>
	[CascadingParameter] public PDDragContext? DragContext { get; set; }

	/// <summary>
	/// Provides access to the parent ContextMenu if it exists.
	/// </summary>
	[CascadingParameter] public PDContextMenu? ContextMenu { get; set; }

	/// <summary>
	/// Gets or sets the TreeNode to be rendered.
	/// </summary>
	[Parameter] public TreeNode<TItem>? Node { get; set; }

	/// <summary>
	/// Gets or sets whether the node when expanded, should show a line to help identify its boundary.
	/// </summary>
	[Parameter] public bool ShowLines { get; set; }

	/// <summary>
	/// Gets or sets the template to render.
	/// </summary>
	[Parameter] public RenderFragment<TreeNode<TItem>>? NodeTemplate { get; set; }

	/// <summary>
	/// Event raised at the end of an edit.
	/// </summary>
	[Parameter] public EventCallback EndEdit { get; set; }

	/// <summary>
	/// Event raised whenever a key down event is generated on the tree node.
	/// </summary>
	[Parameter] public EventCallback<KeyboardEventArgs> KeyDown { get; set; }

	/// <summary>
	/// Gets or sets whether the node may be dragged.
	/// </summary>
	[Parameter] public bool AllowDrag { get; set; }

	/// <summary>
	/// Gets or sets whether items may be dropped onto the node.
	/// </summary>
	[Parameter] public bool AllowDrop { get; set; }

	/// <summary>
	/// Gets or sets whether nodes can be dropped before or after other nodes.
	/// </summary>
	[Parameter] public bool AllowDropInBetween { get; set; }

	/// <summary>
	/// Callback fired whenever a drag operation ends on a node within a DragContext.
	/// </summary>
	[Parameter] public EventCallback<DropEventArgs> Drop { get; set; }

	/// <inheritdoc />
	protected async override Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender && JSRuntime is not null)
		{
			try
			{
				_commonModule = await JSRuntime.InvokeAsync<IJSObjectReference>("import", JSInteropVersionHelper.CommonJsUrl);
			}
			catch
			{
				// BC-40 - fast page switching in Server Side blazor can lead to OnAfterRender call after page / objects disposed
			}
		}

		if (Node != null)
		{
			await SelectEditTextAsync(Node).ConfigureAwait(true);
			await InitDragImageAsync(Node).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Focuses and selects the text in the edit box after it is first rendered.
	/// </summary>
	/// <param name="node">The rendered node.</param>
	private async Task SelectEditTextAsync(TreeNode<TItem> node)
	{
		// A node edited as soon as it is created, before its script has loaded, is focused once the script loads
		if (node.IsEditing && _commonModule != null && node.BeginEditEvent.WaitOne(0))
		{
			try
			{
				await _commonModule.InvokeVoidAsync("selectText", $"PDTNE{node.Id}", 0, node.Text.Length).ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}

			node.BeginEditEvent.Reset();
		}
	}

	/// <summary>
	/// Fix #38: registers a native dragstart listener so that setDragImage can be called on the real
	/// dataTransfer object (Blazor DragEventArgs doesn't carry it).
	/// </summary>
	/// <param name="node">The rendered node.</param>
	private async Task InitDragImageAsync(TreeNode<TItem> node)
	{
		if (AllowDrag && _commonModule != null)
		{
			try
			{
				await _commonModule.InvokeVoidAsync("initDragImage", $"pdtnc-{node.Id}").ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}
		}
	}

	// Without a tree (a node rendered on its own) every child is drawn, as before paging existed
	private bool IsChildPaged => Node != null && Tree?.IsChildPaged(Node) == true;

	private bool OffersChildFilter => Node is { IsExpanded: true } && Tree?.CanFilterChildren(Node) == true;

	private bool IsChildFilterRevealed => Tree.CurrentOptions.ChildFilterVisibility switch
	{
		TreeFilterVisibility.Always => true,
		TreeFilterVisibility.HoverOrSelected => Node?.IsSelected == true,
		_ => false
	};

	private IReadOnlyList<TreeNode<TItem>> VisibleChildNodes
		=> Node is null ? [] : Tree?.GetVisibleChildNodes(Node) ?? (IReadOnlyList<TreeNode<TItem>>?)Node.Nodes ?? [];

	// The node a right-click marked as the target of the tree's context menu
	private string? MenuTargetCssClass => Node != null && Tree?.MenuTargetNode == Node ? "menu-target" : null;

	private void OnContentMouseDown(MouseEventArgs args)
	{
		if (Node != null)
		{
			Tree.NodeMouseDown(Node, args);
		}
	}

	private void OnDragStart()
	{
		// need to set the data being dragged
		if (DragContext != null && Node?.Data != null)
		{
			// get all selected items
			var items = new List<TItem>
			{
				Node.Data
			};
			DragContext.Payload = items;
		}
	}

	private async Task OnToggleExpandAsync()
	{
		if (Node != null)
		{
			await Tree.ToggleNodeIsExpandedAsync(Node).ConfigureAwait(true);
		}
	}

	private async Task OnEndEdit() => await EndEdit.InvokeAsync(null).ConfigureAwait(true);

	private Dictionary<string, object> ContentAttributes
	{
		get
		{
			var dict = new Dictionary<string, object>();
			if (AllowDrag && Node?.IsEditing != true)
			{
				dict.Add("draggable", "true");
			}

			return dict;
		}
	}

	private bool IsDragOverValid => Node?.Data is null
		|| Tree?.IsDropValid is null
		|| Tree.IsDropValid(Node.Data, DragContext?.Payload);

	private void OnDragEnter()
	{
		if (AllowDrop)
		{
			_dragOverCount++;
		}
	}

	private void OnDragLeave()
	{
		if (AllowDrop)
		{
			_dragOverCount = Math.Max(0, _dragOverCount - 1);
		}
	}

	private async Task OnDragDrop(MouseEventArgs args)
	{
		_dragOverCount = 0;
		if (!AllowDropInBetween && DragContext != null && Node != null && IsDragOverValid)
		{
			await Drop.InvokeAsync(new DropEventArgs(Node, DragContext.Payload, args.CtrlKey)).ConfigureAwait(true);
		}
	}

	private async Task OnDrop(DropEventArgs args) => await Drop.InvokeAsync(args).ConfigureAwait(true);

	private async Task OnSeparatorDrop(DropEventArgs args)
	{
		Tree.ClearDropIndicator();
		if (Node is null || Tree.IsDropPositionAllowed(Node, args.Payload, args.Position))
		{
			await Drop.InvokeAsync(new DropEventArgs(Node, args.Payload, args.Ctrl, args.Position)).ConfigureAwait(true);
		}
	}
}

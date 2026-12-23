namespace PanoramicData.Blazor.Models;

/// <summary>
/// The TreeNode class is used to describe a single node of a hierarchical data structure.
/// </summary>
#pragma warning disable CA1036 // Comparison operators not needed for model class
#pragma warning disable S1210 // "Equals" and the comparison operators should be overridden when implementing "IComparable"
public class TreeNode<T> : IComparable
#pragma warning restore S1210 // "Equals" and the comparison operators should be overridden when implementing "IComparable"
#pragma warning restore CA1036
{
	internal int Id { get; }

	internal string EditText { get; set; } = string.Empty;

	internal ManualResetEvent BeginEditEvent { get; set; } = new ManualResetEvent(false);

	/// <summary>
	/// Gets or sets the unique identifier for this node.
	/// </summary>
	public string Key { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets one or more CSS classes used to display an icon for the node.
	/// </summary>
	public string IconCssClass { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the display text for this node.
	/// </summary>
	public virtual string Text { get; set; } = string.Empty;

	/// <summary>
	/// Gets the data item associated with this node.
	/// </summary>
	public T? Data { get; internal set; }

	/// <summary>
	/// Gets whether this node is a leaf node, i.e. does not / will not ever contain child nodes.
	/// </summary>
	public virtual bool Isleaf => Nodes?.Count == 0;

	/// <summary>
	/// Gets or sets whether this node is expanded or not. Only applied to branch nodes (non-leaf nodes).
	/// </summary>
	public bool IsExpanded { get; set; }

	/// <summary>
	/// Gets or sets whether this node is currently selected.
	/// </summary>
	public bool IsSelected { get; set; }

	/// <summary>
	/// Gets the nodes nested level. Root node is level 0.
	/// </summary>
	public int Level { get; internal set; }

	/// <summary>
	/// Gets or sets this nodes parent.
	/// </summary>
	public TreeNode<T>? ParentNode { get; set; }

	/// <summary>
	/// Gets whether this node is currently being edited.
	/// </summary>
	public bool IsEditing { get; private set; }

	/// <summary>
	/// Gets a list of child nodes for this node.
	/// </summary>
	/// <Remarks>When IsLeaf is false and this property is null then it is considered unloaded.
	/// This allows the concept of on-demand / lazy loading of sub-nodes.</Remarks>
	public List<TreeNode<T>>? Nodes { get; set; }

	/// <summary>
	/// Gets a counter bumped by <see cref="PDTree{T}.RefreshNode"/> whenever something this node's
	/// template depends on changes without changing the node itself. Only consulted by
	/// <see cref="PDTreeNode{T}"/> when <see cref="PDTree{T}.OptimizeRendering"/> is enabled.
	/// </summary>
	public int RenderVersion { get; internal set; }

	/// <summary>
	/// Gets the index, from zero, of the page of child nodes shown when the tree pages them.
	/// </summary>
	public int ChildPageIndex { get; internal set; }

	/// <summary>
	/// Gets the text that a child node's text must contain, ignoring case, for the child to be shown when the tree
	/// pages them, or an empty string to show every child.
	/// </summary>
	public string ChildFilter { get; internal set; } = string.Empty;

	/// <summary>
	/// Initializes a new instance of the TreeNode class.
	/// </summary>
	public TreeNode()
	{
		Id = GenericTypeIds.NextTreeNodeId();
	}

	/// <summary>
	/// Attempts to find the node with the specified key.
	/// </summary>
	/// <param name="key">Key of the node to find.</param>
	/// <returns>If found the TreeNode instance otherwise null.</returns>
	public TreeNode<T>? Find(string key)
	{
		TreeNode<T>? node = null;
		Walk((n) =>
		{
			if (n.Key == key)
			{
				node = n;
				return false; // stop search
			}

			return true;
		});
		return node;
	}

	/// <summary>
	/// Function applied to this node and all child nodes or until the function returns false.
	/// </summary>
	/// <param name="fn">Function to be called for each node. Returns false to stop walking.</param>
	public bool Walk(Func<TreeNode<T>, bool> fn)
	{
		if (!fn(this))
		{
			return false;
		}
		else if (Nodes != null)
		{
			foreach (var subNode in Nodes)
			{
				if (!subNode.Walk(fn))
				{
					return false;
				}
			}
		}

		return true;
	}

	/// <summary>
	/// Function applied to this node and all child nodes or until the function returns false.
	/// </summary>
	/// <param name="fn">Function to be called for each node. Returns false to stop walking.</param>
	public async Task<bool> WalkAsync(Func<TreeNode<T>, Task<bool>> fn)
	{
		if (!(await fn(this).ConfigureAwait(true)))
		{
			return false;
		}
		else if (Nodes != null)
		{
			foreach (var subNode in Nodes)
			{
				if (!(await subNode.WalkAsync(fn).ConfigureAwait(true)))
				{
					return false;
				}
			}
		}

		return true;
	}

	/// <summary>
	/// Returns a string that represents the current node, including its key and optionally its data.
	/// </summary>
	/// <returns>A formatted string describing this node.</returns>
	public override string ToString() => Data is null ? $"key: {Key}" : $"key: {Key}, data: {Data}";
	internal void BeginEdit()
	{
		EditText = Text;
		IsEditing = true;
		BeginEditEvent.Set();
	}

	internal void CancelEdit()
	{
		if (IsEditing)
		{
			EditText = Text;
			IsEditing = false;
		}
	}

	internal void CommitEdit()
	{
		if (IsEditing)
		{
			// validate new text
			if (string.IsNullOrWhiteSpace(EditText))
			{
				CancelEdit();
			}
			else
			{
				Text = EditText;
				IsEditing = false;
			}
		}
	}

	/// <summary>
	/// Traverse the tree from this node in an attempt to find the next visible node.
	/// </summary>
	/// <returns>The next visible node otherwise null.</returns>
	public TreeNode<T>? GetNext()
	{
		// descend to first child node?
		if (IsExpanded && Nodes?.Count > 0)
		{
			return Nodes[0];
		}

		// traverse back up tree attempting to find next node
		var childNode = this;
		var parentNode = this.ParentNode;
		while (parentNode != null)
		{
			// can move to sibling?
			if (parentNode.Nodes != null)
			{
				var i = parentNode.Nodes.IndexOf(childNode);
				if (i > -1 && i < parentNode.Nodes.Count - 1)
				{
					return parentNode.Nodes[i + 1];
				}
			}

			// move up to parent and retry
			childNode = parentNode;
			parentNode = parentNode.ParentNode;
		}

		return null;
	}

	/// <summary>
	/// Traverse the tree from this node in an attempt to find the previous visible node.
	/// </summary>
	/// <returns>The previous visible node otherwise null.</returns>
	public TreeNode<T>? GetPrevious()
	{
		// declare a recursive local function that will return the further visible child
		static TreeNode<T> Descend(TreeNode<T> node)
		{
			if (node.IsExpanded && node.Nodes?.Count > 0)
			{
				return Descend(node.Nodes[^1]);
			}

			return node;
		}

		// get previous sibling
		if (ParentNode?.Nodes != null)
		{
			var i = ParentNode.Nodes.IndexOf(this);

			// if first child then move to parent
			if (i == 0)
			{
				return ParentNode;
			}

			if (i > 0)
			{
				// descend sibling as far as possible
				return Descend(ParentNode.Nodes[i - 1]);
			}
		}

		return null;
	}

	internal bool HasSiblingWithText(string text)
	{
		if (ParentNode?.Nodes != null)
		{
			return ParentNode.Nodes.Any(x => string.Equals(x.Text, text, StringComparison.OrdinalIgnoreCase));
		}

		return false;
	}

	internal bool IsFirstSibling()
	{
		if (ParentNode?.Nodes != null)
		{
			var idx = ParentNode.Nodes.IndexOf(this);
			return idx == 0;
		}

		return false;
	}

	internal bool IsLastSibling()
	{
		if (ParentNode?.Nodes != null)
		{
			var idx = ParentNode.Nodes.IndexOf(this);
			return idx == ParentNode.Nodes.Count - 1;
		}

		return false;
	}

	internal string MakeUniqueText(string text)
	{
		if (Nodes?.Any(x => x.Text == text) == true)
		{
			var index = 2;
			var newText = $"{text} ({index})";
			while (Nodes?.Any(x => x.Text == newText) == true)
			{
				newText = $"{text} ({++index})";
			}

			return newText;
		}

		return text;
	}

	/// <inheritdoc />
	public int CompareTo(object? obj)
	{
		if (obj is null)
		{
			throw new InvalidOperationException();
		}

		var item = (TreeNode<T>)obj;
		return string.Compare(Text, item.Text, StringComparison.Ordinal);
	}
}

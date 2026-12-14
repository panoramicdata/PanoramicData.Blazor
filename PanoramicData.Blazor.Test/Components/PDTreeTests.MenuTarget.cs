using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// <see cref="PDTree{TItem}.RightClickMarksMenuTarget"/>: a right-click that does not select marks the node a context
/// menu is for, without selecting it, and a node that is not selected can be renamed in place.
/// </summary>
public partial class PDTreeTests
{
	private IRenderedComponent<PDTree<Item>> RenderMarkingTree(Action<ComponentParameterCollectionBuilder<PDTree<Item>>>? configure = null)
		=> RenderItemTree(p =>
		{
			p.Add(x => x.RightClickSelectsItem, false).Add(x => x.RightClickMarksMenuTarget, true);
			configure?.Invoke(p);
		});

	private static IElement Content(IRenderedComponent<PDTree<Item>> tree, string key)
		=> tree.Find($"#pdtnc-{Node(tree, key).Id}");

	private static Task RightPressAsync(IRenderedComponent<PDTree<Item>> tree, string key)
		=> tree.InvokeAsync(() => Content(tree, key).MouseDownAsync(new MouseEventArgs { Button = 2 }));

	private static string[] MarkedKeys(IRenderedComponent<PDTree<Item>> tree)
		=> [.. tree.FindAll(".pdtreenode_content.menu-target").Select(content => content.TextContent.Trim())];

	/// <summary>A right-click marks the node as the menu's target, with the menu-target class, and neither selects nor
	/// opens it, even once the double-click window has passed.</summary>
	[Fact]
	public async Task RightClick_MarksTheNode_WithoutSelectingIt()
	{
		var tree = RenderMarkingTree();
		await SelectAsync(tree, "a");
		_selections.Clear();

		await RightPressAsync(tree, "b");
		await Task.Delay(400, Xunit.TestContext.Current.CancellationToken);

		tree.Instance.MenuTargetNode!.Key.Should().Be("b");
		MarkedKeys(tree).Should().Equal("Bravo");
		tree.Instance.SelectedNode!.Key.Should().Be("a");
		_selections.Should().BeEmpty();
		Node(tree, "b").IsExpanded.Should().BeFalse();
	}

	/// <summary>A right-click on another node moves the mark to it, and ClearMenuTarget removes it.</summary>
	[Fact]
	public async Task TheMark_MovesWithEachRightClick_AndClears()
	{
		var tree = RenderMarkingTree();

		await RightPressAsync(tree, "b");
		await RightPressAsync(tree, "a");
		MarkedKeys(tree).Should().Equal("Alpha");

		await tree.InvokeAsync(tree.Instance.ClearMenuTarget);
		tree.Instance.MenuTargetNode.Should().BeNull();
		MarkedKeys(tree).Should().BeEmpty();
	}

	/// <summary>With rendering optimised, the mark still shows on the node and goes when cleared.</summary>
	[Fact]
	public async Task TheMark_ShowsAndClears_WithRenderingOptimised()
	{
		var tree = RenderMarkingTree(p => p.Add(x => x.OptimizeRendering, true));
		tree.Render();

		await RightPressAsync(tree, "b");
		MarkedKeys(tree).Should().Equal("Bravo");

		await RightPressAsync(tree, "a");
		MarkedKeys(tree).Should().Equal("Alpha");

		await tree.InvokeAsync(tree.Instance.ClearMenuTarget);
		MarkedKeys(tree).Should().BeEmpty();
	}

	/// <summary>By default a right-click that does not select marks nothing, as before.</summary>
	[Fact]
	public async Task ByDefault_ARightClickThatDoesNotSelect_MarksNothing()
	{
		var tree = RenderItemTree(p => p.Add(x => x.RightClickSelectsItem, false));

		await RightPressAsync(tree, "b");

		tree.Instance.RightClickMarksMenuTarget.Should().BeFalse();
		tree.Instance.MenuTargetNode.Should().BeNull();
		MarkedKeys(tree).Should().BeEmpty();
	}

	/// <summary>Where a right-click selects, it selects as before and marks nothing.</summary>
	[Fact]
	public async Task WhereARightClickSelects_ItSelects_AndMarksNothing()
	{
		var tree = RenderItemTree(p => p.Add(x => x.RightClickMarksMenuTarget, true));

		await RightPressAsync(tree, "b");

		tree.WaitForAssertion(() => tree.Instance.SelectedNode!.Key.Should().Be("b"), TimeSpan.FromSeconds(5));
		tree.Instance.MenuTargetNode.Should().BeNull();
		MarkedKeys(tree).Should().BeEmpty();
	}

	/// <summary>BeginEditAsync puts a node that is not selected into edit mode, asking BeforeEdit about that node, and the
	/// selection stays where it was.</summary>
	[Fact]
	public async Task BeginEditAsync_EditsANodeThatIsNotSelected()
	{
		TreeNode<Item>? asked = null;
		var tree = RenderItemTree(p => p
			.Add(x => x.AllowEdit, true)
			.Add(x => x.BeforeEdit, (TreeNodeBeforeEditEventArgs<Item> e) => asked = e.Node));
		await SelectAsync(tree, "a");

		await tree.InvokeAsync(() => tree.Instance.BeginEditAsync(Node(tree, "b")));

		asked!.Key.Should().Be("b");
		Node(tree, "b").IsEditing.Should().BeTrue();
		Node(tree, "a").IsEditing.Should().BeFalse();
		tree.Instance.IsEditing.Should().BeTrue();
		tree.Find("input.pdtreenode_edit").GetAttribute("value").Should().Be("Bravo");
		tree.Instance.SelectedNode!.Key.Should().Be("a");
	}

	/// <summary>Enter commits the edit of a node that is not selected, raising AfterEdit for that node, and leaves the
	/// selection alone.</summary>
	[Fact]
	public async Task Enter_CommitsTheEditOfANodeThatIsNotSelected()
	{
		TreeNodeAfterEditEventArgs<Item>? committed = null;
		var tree = RenderItemTree(p => p
			.Add(x => x.AllowEdit, true)
			.Add(x => x.AfterEdit, (TreeNodeAfterEditEventArgs<Item> e) => committed = e));
		await SelectAsync(tree, "a");
		await tree.InvokeAsync(() => tree.Instance.BeginEditAsync(Node(tree, "b")));
		tree.Find("input.pdtreenode_edit").Input("Zulu");

		Key(tree, "Enter");

		committed!.Node.Key.Should().Be("b");
		Node(tree, "b").Text.Should().Be("Zulu");
		Node(tree, "b").IsEditing.Should().BeFalse();
		tree.Instance.IsEditing.Should().BeFalse();
		tree.Instance.SelectedNode!.Key.Should().Be("a");
	}

	/// <summary>Escape cancels the edit of a node that is not selected, and leaving its box commits it.</summary>
	[Fact]
	public async Task EscapeCancels_AndBlurCommits_TheEditOfANodeThatIsNotSelected()
	{
		var tree = RenderItemTree(p => p.Add(x => x.AllowEdit, true));
		await SelectAsync(tree, "a");

		await tree.InvokeAsync(() => tree.Instance.BeginEditAsync(Node(tree, "b")));
		tree.Find("input.pdtreenode_edit").Input("Zulu");
		Key(tree, "Escape");
		Node(tree, "b").Text.Should().Be("Bravo");
		Node(tree, "b").IsEditing.Should().BeFalse();

		await tree.InvokeAsync(() => tree.Instance.BeginEditAsync(Node(tree, "b")));
		tree.Find("input.pdtreenode_edit").Input("Yankee");
		tree.Find("input.pdtreenode_edit").Blur();
		Node(tree, "b").Text.Should().Be("Yankee");
	}

	/// <summary>While a node that is not selected is edited, the arrow keys typed into its box do not move the selection.</summary>
	[Fact]
	public async Task WhileANodeThatIsNotSelectedIsEdited_TheArrowsDoNotMoveTheSelection()
	{
		var tree = RenderItemTree(p => p.Add(x => x.AllowEdit, true));
		await SelectAsync(tree, "a");
		await tree.InvokeAsync(() => tree.Instance.BeginEditAsync(Node(tree, "b")));

		Key(tree, "ArrowDown");

		tree.Instance.SelectedNode!.Key.Should().Be("a");
		Node(tree, "b").IsEditing.Should().BeTrue();
	}

	/// <summary>BeginEditAsync does nothing when editing is not allowed.</summary>
	[Fact]
	public async Task BeginEditAsync_IsRefused_WhenEditingIsNotAllowed()
	{
		var tree = RenderItemTree();

		await tree.InvokeAsync(() => tree.Instance.BeginEditAsync(Node(tree, "b")));

		Node(tree, "b").IsEditing.Should().BeFalse();
		tree.Instance.IsEditing.Should().BeFalse();
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests paging and filtering of a node's children (<see cref="PDTree{TItem}.ChildPageType"/>,
/// <see cref="PDTree{TItem}.ChildPageSize"/>, <see cref="PDTree{TItem}.AllowChildFilter"/>,
/// <see cref="PDTree{TItem}.ChildFilterThreshold"/>), issue #492.
/// </summary>
public partial class PDTreeTests
{
	/// <summary>Adds a top-level node "Big" with the given number of children, "Child 000" upwards.</summary>
	private void AddBigNode(int childCount)
	{
		_provider.Items.Add(new("big", null, "Big"));
		for (var i = 0; i < childCount; i++)
		{
			_provider.Items.Add(new($"c{i:000}", "big", $"Child {i:000}"));
		}
	}

	private async Task<IRenderedComponent<PDTree<Item>>> RenderBigTreeAsync(int childCount, Action<ComponentParameterCollectionBuilder<PDTree<Item>>>? configure = null)
	{
		AddBigNode(childCount);
		var tree = RenderItemTree(configure);
		await tree.InvokeAsync(() => tree.Instance.ToggleNodeIsExpandedAsync(Node(tree, "big")));
		return tree;
	}

	private static List<string> DrawnTexts(IRenderedComponent<PDTree<Item>> tree)
		=> [.. tree.FindAll(".pdtreenode_content span").Select(span => span.TextContent)];

	private static List<string> DrawnChildren(IRenderedComponent<PDTree<Item>> tree)
		=> [.. DrawnTexts(tree).Where(text => text.StartsWith("Child ", StringComparison.Ordinal))];

	private static Task ClickPagerButtonAsync(IRenderedComponent<PDTree<Item>> tree, int index)
		=> tree.Find("nav.pdtree-child-pager").QuerySelectorAll("button")[index].ClickAsync(new MouseEventArgs());

	private static async Task OpenFilterAsync(IRenderedComponent<PDTree<Item>> tree)
	{
		await tree.Find(".pdtree-child-filter-toggle").ClickAsync(new MouseEventArgs());
		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter input").Should().ContainSingle());
	}

	private static async Task TypeFilterAsync(IRenderedComponent<PDTree<Item>> tree, string text)
	{
		if (tree.FindAll(".pdtree-child-filter input").Count == 0)
		{
			await OpenFilterAsync(tree);
		}

		await tree.Find(".pdtree-child-filter input").InputAsync(new ChangeEventArgs { Value = text });
	}

	/// <summary>By default a node with more children than a page draws the first 100, a pager, and a filter funnel in its own row.</summary>
	[Fact]
	public async Task Paged_ByDefault_DrawsTheFirstHundredChildrenWithAFilterAndAPager()
	{
		var tree = await RenderBigTreeAsync(250);

		var children = DrawnChildren(tree);
		children.Should().HaveCount(100);
		children[0].Should().Be("Child 000");
		children[^1].Should().Be("Child 099");
		var header = tree.Find($"#tree-node-{Node(tree, "big").Id} > .pdtreenode_header");
		header.QuerySelectorAll(".pdtree-child-filter-toggle").Should().ContainSingle();
		tree.FindAll(".pdtree-child-filter input").Should().BeEmpty();
		var pager = tree.Find("nav.pdtree-child-pager");
		pager.TextContent.Should().Contain("Page 1 of 3").And.Contain("Showing 1 - 100 of 250");
	}

	/// <summary>The pager's buttons move to the next, last, previous and first pages.</summary>
	[Fact]
	public async Task PagerButtons_MoveBetweenThePages()
	{
		var tree = await RenderBigTreeAsync(250);

		await ClickPagerButtonAsync(tree, 2);
		tree.WaitForAssertion(() => DrawnChildren(tree)[0].Should().Be("Child 100"));

		await ClickPagerButtonAsync(tree, 3);
		tree.WaitForAssertion(() => DrawnChildren(tree).Should().HaveCount(50).And.EndWith("Child 249"));
		tree.Find("nav.pdtree-child-pager").TextContent.Should().Contain("Page 3 of 3").And.Contain("Showing 201 - 250 of 250");

		await ClickPagerButtonAsync(tree, 1);
		tree.WaitForAssertion(() => DrawnChildren(tree)[0].Should().Be("Child 100"));

		await ClickPagerButtonAsync(tree, 0);
		tree.WaitForAssertion(() => DrawnChildren(tree)[0].Should().Be("Child 000"));
	}

	/// <summary>The first and previous buttons are disabled on the first page, next and last on the last.</summary>
	[Fact]
	public async Task PagerButtons_AreDisabledAtEachEnd()
	{
		var tree = await RenderBigTreeAsync(250);
		static bool[] Disabled(IRenderedComponent<PDTree<Item>> t)
			=> [.. t.Find("nav.pdtree-child-pager").QuerySelectorAll("button").Select(b => b.HasAttribute("disabled"))];

		Disabled(tree).Should().Equal(true, true, false, false);

		await ClickPagerButtonAsync(tree, 3);
		tree.WaitForAssertion(() => Disabled(tree).Should().Equal(false, false, true, true));
	}

	/// <summary>PageType.Unpaged draws every child with no pager, as earlier versions did, and still offers the filter.</summary>
	[Fact]
	public async Task Unpaged_DrawsEveryChildWithNoPager()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.ChildPageType, PageType.Unpaged));

		DrawnChildren(tree).Should().HaveCount(250);
		tree.FindAll(".pdtree-child-pager").Should().BeEmpty();
		tree.FindAll(".pdtree-child-filter-toggle").Should().ContainSingle();
	}

	/// <summary>The filter works whether or not the children are paged.</summary>
	[Fact]
	public async Task Unpaged_TheFilterStillFiltersTheChildren()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.ChildPageType, PageType.Unpaged));

		await TypeFilterAsync(tree, "child 1");

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().HaveCount(100).And.OnlyContain(text => text.StartsWith("Child 1", StringComparison.Ordinal)));
		tree.Find(".pdtree-child-filter-count").TextContent.Should().Be("100 of 250 match");
		tree.FindAll(".pdtree-child-pager").Should().BeEmpty();
	}

	/// <summary>A node with exactly a page of children draws them all with no pager; the filter is still offered.</summary>
	[Fact]
	public async Task Paged_WithExactlyAPageOfChildren_DrawsThemAllWithNoPager()
	{
		var tree = await RenderBigTreeAsync(100);

		DrawnChildren(tree).Should().HaveCount(100);
		tree.FindAll(".pdtree-child-pager").Should().BeEmpty();
		tree.FindAll(".pdtree-child-filter-toggle").Should().ContainSingle();
	}

	/// <summary>The filter is offered from ChildFilterThreshold children (20 by default), and not below it.</summary>
	[Theory]
	[InlineData(19, null, false)]
	[InlineData(20, null, true)]
	[InlineData(4, 5, false)]
	[InlineData(5, 5, true)]
	public async Task ChildFilterThreshold_DecidesWhenTheFilterIsOffered(int childCount, int? threshold, bool offered)
	{
		var tree = await RenderBigTreeAsync(childCount, p =>
		{
			if (threshold is { } value)
			{
				p.Add(x => x.ChildFilterThreshold, value);
			}
		});

		tree.FindAll(".pdtree-child-filter").Should().HaveCount(offered ? 1 : 0);
		tree.FindAll(".pdtree-child-pager").Should().BeEmpty();
	}

	/// <summary>A collapsed node offers no filter: there are no children in sight to filter.</summary>
	[Fact]
	public async Task CollapsedNode_OffersNoFilter()
	{
		var tree = await RenderBigTreeAsync(250);

		await tree.InvokeAsync(() => tree.Instance.ToggleNodeIsExpandedAsync(Node(tree, "big")));

		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter").Should().BeEmpty());
	}

	/// <summary>The funnel is shown without hovering once the node is selected; until then it waits for the pointer.</summary>
	[Fact]
	public async Task Funnel_IsRevealedWhenTheNodeIsSelected()
	{
		var tree = await RenderBigTreeAsync(250);
		tree.Find(".pdtree-child-filter").ClassList.Should().NotContain("revealed");

		await SelectAsync(tree, "big");

		tree.WaitForAssertion(() => tree.Find(".pdtree-child-filter").ClassList.Should().Contain("revealed"));
	}

	/// <summary>The funnel opens the box with the item count; the clear button empties and closes it.</summary>
	[Fact]
	public async Task Funnel_OpensTheBox_AndClearClosesIt()
	{
		var tree = await RenderBigTreeAsync(250);

		await OpenFilterAsync(tree);
		tree.Find(".pdtree-child-filter-count").TextContent.Should().Be("250 items");
		await TypeFilterAsync(tree, "child 24");
		tree.WaitForAssertion(() => DrawnChildren(tree).Should().HaveCount(10));

		await tree.Find(".pdtree-child-filter-clear").ClickAsync(new MouseEventArgs());

		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter input").Should().BeEmpty());
		Node(tree, "big").ChildFilter.Should().BeEmpty();
		DrawnChildren(tree).Should().HaveCount(100);
	}

	/// <summary>Escape in the box clears the filter and closes the box.</summary>
	[Fact]
	public async Task EscapeInTheBox_ClearsTheFilter()
	{
		var tree = await RenderBigTreeAsync(250);
		await TypeFilterAsync(tree, "child 24");

		await tree.Find(".pdtree-child-filter input").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter input").Should().BeEmpty());
		Node(tree, "big").ChildFilter.Should().BeEmpty();
	}

	/// <summary>An empty box closes when it loses focus; one holding a filter stays open, so the filter stays in sight.</summary>
	[Fact]
	public async Task Blur_ClosesOnlyAnEmptyBox()
	{
		var tree = await RenderBigTreeAsync(250);
		await TypeFilterAsync(tree, "child 24");

		await tree.Find(".pdtree-child-filter input").BlurAsync(new FocusEventArgs());
		tree.FindAll(".pdtree-child-filter input").Should().ContainSingle();

		await TypeFilterAsync(tree, string.Empty);
		await tree.Find(".pdtree-child-filter input").BlurAsync(new FocusEventArgs());
		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter input").Should().BeEmpty());
	}

	/// <summary>ChildPageSize sets the number of children on a page.</summary>
	[Fact]
	public async Task ChildPageSize_SetsTheNumberOnAPage()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.ChildPageSize, 40));

		DrawnChildren(tree).Should().HaveCount(40);
		tree.Find("nav.pdtree-child-pager").TextContent.Should().Contain("Page 1 of 7");
	}

	/// <summary>The filter matches text ignoring case, counts the matches and goes back to the first page.</summary>
	[Fact]
	public async Task Filter_MatchesIgnoringCase_AndReturnsToTheFirstPage()
	{
		var tree = await RenderBigTreeAsync(250);
		await ClickPagerButtonAsync(tree, 3);

		await TypeFilterAsync(tree, "CHILD 1");

		tree.WaitForAssertion(() =>
		{
			var children = DrawnChildren(tree);
			children.Should().HaveCount(100);
			children.Should().OnlyContain(text => text.StartsWith("Child 1", StringComparison.Ordinal));
		});
		Node(tree, "big").ChildPageIndex.Should().Be(0);
		tree.Find(".pdtree-child-filter-count").TextContent.Should().Be("100 of 250 match");
	}

	/// <summary>A filter that narrows the children to one page keeps the filter box and drops the pager.</summary>
	[Fact]
	public async Task Filter_NarrowingToOnePage_KeepsTheFilterAndDropsThePager()
	{
		var tree = await RenderBigTreeAsync(250);

		await TypeFilterAsync(tree, "child 24");

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().Equal("Child 240", "Child 241", "Child 242", "Child 243", "Child 244", "Child 245", "Child 246", "Child 247", "Child 248", "Child 249"));
		tree.FindAll(".pdtree-child-filter input").Should().ContainSingle();
		tree.FindAll("nav.pdtree-child-pager").Should().BeEmpty();
	}

	/// <summary>A filter that matches nothing says so in the node's row, and draws no children or pager.</summary>
	[Fact]
	public async Task Filter_MatchingNothing_SaysSo()
	{
		var tree = await RenderBigTreeAsync(250);

		await TypeFilterAsync(tree, "zzz");

		tree.WaitForAssertion(() => tree.Find(".pdtree-child-filter-count").TextContent.Should().Be("0 of 250 match"));
		DrawnChildren(tree).Should().BeEmpty();
		tree.FindAll(".pdtree-child-pager").Should().BeEmpty();
	}

	/// <summary>A filter's text is shown as text, never as markup.</summary>
	[Fact]
	public async Task Filter_TextHoldingMarkup_IsNotRendered()
	{
		var tree = await RenderBigTreeAsync(250);

		await TypeFilterAsync(tree, "<img src=x onerror=alert(1)>");

		tree.WaitForAssertion(() => tree.Find(".pdtree-child-filter-count").TextContent.Should().Be("0 of 250 match"));
		tree.FindAll("img").Should().BeEmpty();
		tree.Find(".pdtree-child-filter input").GetAttribute("value").Should().Be("<img src=x onerror=alert(1)>");
	}

	/// <summary>AllowChildFilter false pages the children with no filter.</summary>
	[Fact]
	public async Task AllowChildFilterFalse_PagesWithNoFilter()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.AllowChildFilter, false));

		tree.FindAll(".pdtree-child-filter").Should().BeEmpty();
		tree.FindAll("nav.pdtree-child-pager").Should().ContainSingle();
	}

	/// <summary>Selecting from code a child on another page moves its parent to that page.</summary>
	[Fact]
	public async Task SelectingAChildOnAnotherPage_MovesToItsPage()
	{
		var tree = await RenderBigTreeAsync(250);

		await SelectAsync(tree, "c205");

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().Contain("Child 205"));
		Node(tree, "big").ChildPageIndex.Should().Be(2);
	}

	/// <summary>Selecting from code a child the filter hides clears the filter, so the selection is drawn.</summary>
	[Fact]
	public async Task SelectingAChildTheFilterHides_ClearsTheFilter()
	{
		var tree = await RenderBigTreeAsync(250);
		await TypeFilterAsync(tree, "child 1");

		await SelectAsync(tree, "c205");

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().Contain("Child 205"));
		Node(tree, "big").ChildFilter.Should().BeEmpty();
	}

	/// <summary>The down arrow on the last child of a page moves past the children on other pages.</summary>
	[Fact]
	public async Task ArrowDown_OnTheLastChildOfAPage_MovesToTheParentsNextSibling()
	{
		var tree = await RenderBigTreeAsync(250);
		await SelectAsync(tree, "c099");

		Key(tree, "ArrowDown");

		tree.WaitForAssertion(() => tree.Instance.SelectedNode!.Key.Should().Be("b"));
	}

	/// <summary>The up arrow on the first child of a page moves to the parent.</summary>
	[Fact]
	public async Task ArrowUp_OnTheFirstChildOfAPage_MovesToTheParent()
	{
		var tree = await RenderBigTreeAsync(250);
		await SelectAsync(tree, "c100");

		Key(tree, "ArrowUp");

		tree.WaitForAssertion(() => tree.Instance.SelectedNode!.Key.Should().Be("big"));
	}

	/// <summary>The up arrow on the node after a paged parent moves to the last child drawn, not the last child.</summary>
	[Fact]
	public async Task ArrowUp_AfterAPagedParent_MovesToItsLastDrawnChild()
	{
		var tree = await RenderBigTreeAsync(250);
		await SelectAsync(tree, "b");

		Key(tree, "ArrowUp");

		tree.WaitForAssertion(() => tree.Instance.SelectedNode!.Key.Should().Be("c099"));
	}

	/// <summary>Keys typed in the filter box do not reach the tree, so an arrow does not move the selection.</summary>
	[Fact]
	public async Task KeysInTheFilterBox_DoNotReachTheTree()
	{
		var tree = await RenderBigTreeAsync(250);
		await SelectAsync(tree, "c000");
		await OpenFilterAsync(tree);

		await tree.Find(".pdtree-child-filter input").KeyDownAsync(new KeyboardEventArgs { Code = "ArrowDown", Key = "ArrowDown" });

		tree.Instance.SelectedNode!.Key.Should().Be("c000");
	}

	/// <summary>With OptimizeRendering on, the pager still redraws the children.</summary>
	[Fact]
	public async Task OptimizeRendering_On_ThePagerStillRedrawsTheChildren()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.OptimizeRendering, true));
		tree.Render();
		tree.Render();

		await ClickPagerButtonAsync(tree, 2);

		tree.WaitForAssertion(() => DrawnChildren(tree)[0].Should().Be("Child 100"));
	}

	/// <summary>With OptimizeRendering on, the filter still redraws the children.</summary>
	[Fact]
	public async Task OptimizeRendering_On_TheFilterStillRedrawsTheChildren()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.OptimizeRendering, true));
		tree.Render();
		tree.Render();

		await TypeFilterAsync(tree, "child 249");

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().Equal("Child 249"));
	}

	/// <summary>With OptimizeRendering on, changing ChildPageType redraws an expanded node's children.</summary>
	[Fact]
	public async Task OptimizeRendering_On_ChangingChildPageTypeRedrawsTheChildren()
	{
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.OptimizeRendering, true));
		tree.Render();
		tree.Render();

		tree.Render(p => p.Add(x => x.ChildPageType, PageType.Unpaged));

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().HaveCount(250));
	}

	/// <summary>Top-level nodes are paged too, also with the root hidden.</summary>
	[Fact]
	public void TopLevelNodes_WithTheRootHidden_ArePaged()
	{
		_provider.Items.Clear();
		_provider.Items.Add(new("root", null, "Root"));
		for (var i = 0; i < 150; i++)
		{
			_provider.Items.Add(new($"t{i:000}", "root", $"Top {i:000}"));
		}

		var tree = RenderItemTree(p => p.Add(x => x.ShowRoot, false));

		tree.WaitForAssertion(() => DrawnTexts(tree).Should().HaveCount(100));
		var pager = tree.Find("nav.pdtree-child-pager");
		pager.ClassList.Should().Contain("top-level");
		pager.TextContent.Should().Contain("Showing 1 - 100 of 150");
		tree.Find(".pdtree-child-filter").ClassList.Should().Contain("top-level");
	}

	/// <summary>A page left past the end by a refresh that removes children is clamped to the last page.</summary>
	[Fact]
	public async Task Refresh_RemovingChildren_ClampsThePage()
	{
		var tree = await RenderBigTreeAsync(250);
		await ClickPagerButtonAsync(tree, 3);
		_provider.Items.RemoveAll(item => item.ParentId == "big" && string.CompareOrdinal(item.Id, "c150") >= 0);

		await tree.InvokeAsync(() => tree.Instance.RefreshAsync());

		tree.WaitForAssertion(() => DrawnChildren(tree)[^1].Should().Be("Child 149"));
		Node(tree, "big").ChildPageIndex.Should().Be(1);
	}

	/// <summary>SetChildPageAsync clamps a page past either end.</summary>
	[Fact]
	public async Task SetChildPageAsync_ClampsToThePagesThereAre()
	{
		var tree = await RenderBigTreeAsync(250);
		var big = Node(tree, "big");

		await tree.InvokeAsync(() => tree.Instance.SetChildPageAsync(big, 99));
		big.ChildPageIndex.Should().Be(2);

		await tree.InvokeAsync(() => tree.Instance.SetChildPageAsync(big, -5));
		big.ChildPageIndex.Should().Be(0);
	}
}

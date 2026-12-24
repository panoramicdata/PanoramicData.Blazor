using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Services;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests where the tree takes its paging and filtering settings from, and what each <see cref="PDTreeOptions"/> setting
/// does to the pager and the filter.
/// </summary>
public partial class PDTreeTests
{
	private Task<IRenderedComponent<PDTree<Item>>> RenderBigTreeAsync(int childCount, PDTreeOptions options)
		=> RenderBigTreeAsync(childCount, p => p.Add(x => x.Options, options));

	private static IElement Pager(IRenderedComponent<PDTree<Item>> tree) => tree.Find("nav.pdtree-child-pager");

	private static List<IElement> PagerButtons(IRenderedComponent<PDTree<Item>> tree) => [.. Pager(tree).QuerySelectorAll("button")];

	/// <summary>A tree with no options of its own follows the app's.</summary>
	[Fact]
	public async Task AppWideOptions_ApplyToATreeWithNoneOfItsOwn()
	{
		Services.AddPanoramicDataBlazor(options =>
		{
			options.Tree.ChildPageSize = 10;
			options.Tree.AllowChildFilter = false;
		});

		var tree = await RenderBigTreeAsync(250);

		DrawnChildren(tree).Should().HaveCount(10);
		tree.FindAll(".pdtree-child-filter").Should().BeEmpty();
	}

	/// <summary>A tree's own options replace the app's altogether: what they leave alone is the library's default.</summary>
	[Fact]
	public async Task Options_ReplaceTheAppWideOnes()
	{
		Services.AddPanoramicDataBlazor(options =>
		{
			options.Tree.ChildPageSize = 10;
			options.Tree.AllowChildFilter = false;
		});

		var tree = await RenderBigTreeAsync(250, new PDTreeOptions { ChildPageSize = 30 });

		DrawnChildren(tree).Should().HaveCount(30);
		tree.FindAll(".pdtree-child-filter").Should().ContainSingle();
	}

	/// <summary>A parameter set on the tree wins over its options and the app's, even when set to its default value.</summary>
	[Fact]
	public async Task AParameter_WinsOverEveryOption()
	{
		Services.AddPanoramicDataBlazor(options => options.Tree.ChildFilterThreshold = 1000);

		var tree = await RenderBigTreeAsync(250, p => p
			.Add(x => x.Options, new PDTreeOptions { ChildPageType = PageType.Unpaged, ChildPageSize = 5, AllowChildFilter = false })
			.Add(x => x.ChildPageType, PageType.Paged)
			.Add(x => x.ChildPageSize, 100)
			.Add(x => x.AllowChildFilter, true)
			.Add(x => x.ChildFilterThreshold, 20));

		DrawnChildren(tree).Should().HaveCount(100);
		tree.FindAll(".pdtree-child-filter").Should().ContainSingle();
	}

	/// <summary>With OptimizeRendering on, changing an option redraws an expanded node.</summary>
	[Fact]
	public async Task OptimizeRendering_On_ChangingAnOptionRedrawsTheNode()
	{
		var options = new PDTreeOptions();
		var tree = await RenderBigTreeAsync(250, p => p.Add(x => x.OptimizeRendering, true).Add(x => x.Options, options));
		tree.Render();
		tree.Render();

		options.ShowChildPageNumber = true;
		tree.Render(p => p.Add(x => x.Options, options));

		tree.WaitForAssertion(() => Pager(tree).TextContent.Should().Contain("Page 1 of 3"));
	}

	/// <summary>ChildFilterVisibility decides whether the funnel is in sight without the pointer over the row.</summary>
	[Theory]
	[InlineData(TreeFilterVisibility.Hover, false, false)]
	[InlineData(TreeFilterVisibility.Hover, true, false)]
	[InlineData(TreeFilterVisibility.HoverOrSelected, false, false)]
	[InlineData(TreeFilterVisibility.HoverOrSelected, true, true)]
	[InlineData(TreeFilterVisibility.Always, false, true)]
	public async Task ChildFilterVisibility_DecidesWhenTheFunnelIsRevealed(TreeFilterVisibility visibility, bool isSelected, bool isRevealed)
	{
		var tree = await RenderBigTreeAsync(250, new PDTreeOptions { ChildFilterVisibility = visibility });

		await SelectAsync(tree, isSelected ? "big" : "b");

		tree.WaitForAssertion(() => tree.Find(".pdtree-child-filter").ClassList.Contains("revealed").Should().Be(isRevealed));
	}

	/// <summary>The pager shows whichever of the page number and the item range are on, and always tells a screen reader the page.</summary>
	[Theory]
	[InlineData(false, false, "")]
	[InlineData(true, false, "1 - 100 of 250")]
	[InlineData(false, true, "Page 1 of 3")]
	[InlineData(true, true, "Page 1 of 31 - 100 of 250")]
	public async Task PagerLabels_AreEachShownOrHidden(bool showRange, bool showNumber, string expected)
	{
		var tree = await RenderBigTreeAsync(250, new PDTreeOptions { ShowChildPageRange = showRange, ShowChildPageNumber = showNumber });

		string.Concat(Pager(tree).QuerySelectorAll("div").Select(label => label.TextContent)).Should().Be(expected);
		Pager(tree).GetAttribute("aria-label").Should().Be("Pages of the items under Big: Page 1 of 3");
	}

	/// <summary>The first and last buttons are drawn from three pages: with two, previous and next do the same.</summary>
	[Theory]
	[InlineData(200, 2)]
	[InlineData(201, 4)]
	public async Task FirstAndLastButtons_AreDrawnFromThreePages(int childCount, int buttons)
	{
		var tree = await RenderBigTreeAsync(childCount);

		PagerButtons(tree).Should().HaveCount(buttons);
	}

	/// <summary>Each button's tooltip says which page it goes to, and only its name when it goes nowhere.</summary>
	[Fact]
	public async Task PagerButtons_SayWhichPageTheyGoTo()
	{
		var tree = await RenderBigTreeAsync(250);

		PagerButtons(tree).Select(button => button.GetAttribute("title")).Should()
			.Equal("First page", "Previous page", "Next page (2 of 3)", "Last page (3 of 3)");
	}

	/// <summary>The pager's buttons take the given class in place of their own look, and the given icons.</summary>
	[Fact]
	public async Task PagerButtons_TakeTheGivenClassAndIcons()
	{
		var tree = await RenderBigTreeAsync(250, new PDTreeOptions
		{
			ChildPagerButtonCssClass = "btn btn-sm",
			FirstPageIconCssClass = "first",
			PreviousPageIconCssClass = "previous",
			NextPageIconCssClass = "next",
			LastPageIconCssClass = "last"
		});

		PagerButtons(tree).Should().AllSatisfy(button => button.ClassName.Should().Be("pdtree-child-pager-button btn btn-sm"));
		PagerButtons(tree).Select(button => button.QuerySelector("i")!.ClassName).Should().Equal("first", "previous", "next", "last");
	}

	/// <summary>With no class given, the pager's buttons have the library's own look.</summary>
	[Fact]
	public async Task PagerButtons_WithNoClassGiven_ArePlain()
	{
		var tree = await RenderBigTreeAsync(250);

		PagerButtons(tree).Should().AllSatisfy(button => button.ClassName.Should().Be("pdtree-child-pager-button plain"));
	}

	/// <summary>The pager is drawn with a leaf node's elements and classes, so a host's CSS for its nodes moves it with them.</summary>
	[Fact]
	public async Task Pager_IsDrawnWithALeafNodesElementsAndClasses()
	{
		var tree = await RenderBigTreeAsync(250);

		tree.FindAll(".pdtreenode > .pdtreenode_header > i.fa-hidden + nav.pdtreenode_content.pdtree-child-pager").Should().ContainSingle();
	}

	/// <summary>
	/// Below nodes that have expanders the pager keeps an expander's width, even in a host that hides a leaf's (.fa-hidden).
	/// </summary>
	[Fact]
	public async Task Pager_BelowNodesWithExpanders_KeepsAnExpandersWidth()
	{
		AddBigNode(250);
		_provider.Items.Add(new("grandchild", "c005", "Grandchild"));
		var tree = RenderItemTree();

		await tree.InvokeAsync(() => tree.Instance.ToggleNodeIsExpandedAsync(Node(tree, "big")));

		tree.FindAll(".pdtreenode_header > i.pdtree-child-pager-gap + nav.pdtree-child-pager").Should().ContainSingle();
		ComponentStylesheet.Declarations("PDTreeChildPager.razor.css", ".pdtree-child-pager-gap").Should().Equal("visibility: hidden;");
	}

	/// <summary>Turning the page scrolls back to the parent's row, unless ScrollToPageStart is off.</summary>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task PagerButtons_ScrollToThePagesStart_WhenAsked(bool scrolls)
	{
		var module = JSInterop.SetupModule(JSInteropVersionHelper.CommonJsUrl);
		module.Mode = JSRuntimeMode.Loose;
		var tree = await RenderBigTreeAsync(250, new PDTreeOptions { ScrollToPageStart = scrolls });

		await ClickPagerButtonAsync(tree, 2);

		tree.WaitForAssertion(() => DrawnChildren(tree)[0].Should().Be("Child 100"));
		var scrolledTo = module.Invocations["scrollIntoViewEx"].Select(call => call.Arguments[0]);
		if (scrolls)
		{
			scrolledTo.Should().Equal($"#tree-node-{Node(tree, "big").Id} > .pdtreenode_header");
		}
		else
		{
			scrolledTo.Should().BeEmpty();
		}
	}

	/// <summary>The top-level nodes have no parent row, so turning their page scrolls to the first of them.</summary>
	[Fact]
	public async Task PagerButtons_AtTheTopLevel_ScrollToTheFirstNodeOnThePage()
	{
		var module = JSInterop.SetupModule(JSInteropVersionHelper.CommonJsUrl);
		module.Mode = JSRuntimeMode.Loose;
		var tree = RenderTopLevelNodes(150, new PDTreeOptions());

		await ClickPagerButtonAsync(tree, 1);

		tree.WaitForAssertion(() => module.Invocations["scrollIntoViewEx"].Select(call => call.Arguments[0]).Should()
			.Equal($"#tree-node-{Node(tree, "t100").Id} > .pdtreenode_header"));
	}

	/// <summary>AllowTopLevelFilter false drops the top-level nodes' filter and keeps the others.</summary>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void AllowTopLevelFilter_DecidesWhetherTheTopLevelOffersOne(bool isAllowed)
	{
		var tree = RenderTopLevelNodes(30, new PDTreeOptions { AllowTopLevelFilter = isAllowed });

		tree.FindAll(".pdtree-child-filter.top-level").Should().HaveCount(isAllowed ? 1 : 0);
	}

	/// <summary>The top-level funnel waits for the pointer as the others do, and names what it filters.</summary>
	[Fact]
	public void TopLevelFunnel_WaitsForThePointer_AndSaysWhatItFilters()
	{
		var tree = RenderTopLevelNodes(30, new PDTreeOptions());

		tree.Find(".pdtree-child-filter.top-level").ClassList.Should().NotContain("revealed");
		tree.Find(".pdtree-child-filter-toggle").GetAttribute("title").Should().Be("Filter the 30 top-level items");
	}

	/// <summary>The box has one clear button, and only while there is a filter to clear.</summary>
	[Fact]
	public async Task ClearButton_IsOfferedOnlyWithAFilterToClear()
	{
		var tree = await RenderBigTreeAsync(250);
		await OpenFilterAsync(tree);
		tree.FindAll(".pdtree-child-filter-clear").Should().BeEmpty();

		await TypeFilterAsync(tree, "child 24");

		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter-box > .pdtree-child-filter-clear").Should().ContainSingle());
	}

	/// <summary>ShowChildFilterCount false hides the count of matches.</summary>
	[Fact]
	public async Task ShowChildFilterCountFalse_HidesTheCount()
	{
		var tree = await RenderBigTreeAsync(250, new PDTreeOptions { ShowChildFilterCount = false });

		await TypeFilterAsync(tree, "child 24");

		tree.WaitForAssertion(() => DrawnChildren(tree).Should().HaveCount(10));
		tree.FindAll(".pdtree-child-filter-count").Should().BeEmpty();
	}

	/// <summary>The filter takes the given placeholder and icons.</summary>
	[Fact]
	public async Task Filter_TakesTheGivenPlaceholderAndIcons()
	{
		var tree = await RenderBigTreeAsync(250, new PDTreeOptions
		{
			ChildFilterPlaceholder = "Find a child",
			ChildFilterIconCssClass = "open-icon",
			ChildFilterClearIconCssClass = "clear-icon"
		});
		tree.FindAll(".pdtree-child-filter-toggle > i.open-icon").Should().ContainSingle();

		await TypeFilterAsync(tree, "child 24");

		tree.Find(".pdtree-child-filter input").GetAttribute("placeholder").Should().Be("Find a child");
		tree.WaitForAssertion(() => tree.FindAll(".pdtree-child-filter-clear > i.clear-icon").Should().ContainSingle());
	}

	/// <summary>The top-level filter takes no height: its margin gives back the row it is drawn over.</summary>
	[Fact]
	public void TopLevelFilter_TakesNoHeight()
		=> ComponentStylesheet.Declarations("PDTreeChildFilter.razor.css", ".pdtree-child-filter.top-level").Should()
			.Contain("height: 1.5em;").And.Contain("margin: 0 0 -1.5em;");

	private IRenderedComponent<PDTree<Item>> RenderTopLevelNodes(int count, PDTreeOptions options)
	{
		_provider.Items.Clear();
		_provider.Items.Add(new("root", null, "Root"));
		for (var i = 0; i < count; i++)
		{
			_provider.Items.Add(new($"t{i:000}", "root", $"Top {i:000}"));
		}

		var tree = RenderItemTree(p => p.Add(x => x.ShowRoot, false).Add(x => x.Options, options));
		tree.WaitForAssertion(() => DrawnTexts(tree).Should().NotBeEmpty());
		return tree;
	}
}

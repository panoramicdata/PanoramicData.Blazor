using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// The main split between the editor and the tabs: remembered and reset by a host that asks, and left out with
/// Options.ShowOutputPanel off.
/// </summary>
public partial class PDStudioTests
{
	private static List<int> PanelSizes(IRenderedComponent<PDStudio> studio)
		=> [.. studio.FindComponents<PDSplitPanel>().Select(panel => panel.Instance.Size)];

	private BunitJSModuleInterop SetupSplitterModule()
	{
		var module = JSInterop.SetupModule("./_content/PanoramicData.Blazor/PDSplitter.razor.js");
		module.Setup<bool>("hasSplitJs").SetResult(true);
		module.SetupVoid("initialize", _ => true).SetVoidResult();
		module.SetupVoid("setSizes", _ => true).SetVoidResult();
		return module;
	}

	private static List<double[]> SizesSet(BunitJSModuleInterop module)
		=> [.. module.Invocations["setSizes"].Select(call => (double[])call.Arguments[1]!)];

	private IRenderedComponent<PDStudio> RenderRememberingStudio(double[]? remembered = null)
		=> RenderStudio(
			new PDStudioOptions { MainSplitSizes = [70, 30] },
			p => p.Add(x => x.MainSplitSizes, remembered).Add(x => x.MainSplitSizesChanged, (double[]? _) => { }));

	/// <summary>
	/// Verifies that sizes given after the first render, as a host gives sizes it reads once the page is live, move the
	/// split to them.
	/// </summary>
	[Fact]
	public void MainSplitSizes_GivenAfterTheFirstRender_MoveTheSplit()
	{
		var module = SetupSplitterModule();
		var studio = RenderRememberingStudio();

		studio.Render(p => p.Add(x => x.MainSplitSizes, [60.0, 40.0]));

		studio.WaitForAssertion(() => SizesSet(module).Should().ContainSingle().Which.Should().Equal(60, 40));
	}

	/// <summary>
	/// Verifies that sizes set back to null, as the host's settings are reset, move the split back to the options' sizes.
	/// </summary>
	[Fact]
	public void MainSplitSizes_SetBackToNull_MoveTheSplitBackToTheOptions()
	{
		var module = SetupSplitterModule();
		var studio = RenderRememberingStudio([60.0, 40.0]);

		studio.Render(p => p.Add(x => x.MainSplitSizes, (double[]?)null));

		studio.WaitForAssertion(() => SizesSet(module).Should().ContainSingle().Which.Should().Equal(70, 30));
	}

	/// <summary>
	/// Verifies that the sizes a drag or a double-click left the split at, handed back by the host, do not set the split
	/// again.
	/// </summary>
	[Fact]
	public async Task SizesFromADragOrAReset_HandedBack_DoNotMoveTheSplitAgain()
	{
		var module = SetupSplitterModule();
		var studio = RenderRememberingStudio();
		var splitter = studio.FindComponent<PDSplitter>();

		await splitter.InvokeAsync(() => splitter.Instance.OnDragEnd([60.5, 39.5]));
		studio.Render(p => p.Add(x => x.MainSplitSizes, [60.5, 39.5]));
		await splitter.InvokeAsync(() => splitter.Instance.OnSizesReset([70, 30]));
		studio.Render(p => p.Add(x => x.MainSplitSizes, (double[]?)null));

		module.VerifyNotInvoke("setSizes");
	}

	/// <summary>
	/// Verifies that without a MainSplitSizesChanged handler the main split is laid out from the options, as before,
	/// and neither reports drags nor resets on a double-click.
	/// </summary>
	[Fact]
	public void WithoutAMainSplitSizesChangedHandler_TheSplitComesFromTheOptions_AndIsNeitherReportedNorReset()
	{
		var studio = RenderStudio(new PDStudioOptions { MainSplitSizes = [70, 30] });

		var splitter = studio.FindComponent<PDSplitter>().Instance;
		PanelSizes(studio).Should().Equal(70, 30);
		splitter.DragEnd.HasDelegate.Should().BeFalse();
		splitter.SizesReset.HasDelegate.Should().BeFalse();
	}

	/// <summary>
	/// Verifies that remembered sizes lay out the split, that a double-click resets it to the options' sizes, and that
	/// sizes that are not two are ignored.
	/// </summary>
	[Theory]
	[InlineData(new[] { 60.0, 40.0 }, new[] { 60, 40 })]
	[InlineData(new[] { 10.0, 20.0, 70.0 }, new[] { 70, 30 })]
	public void MainSplitSizes_LayOutTheSplit_AndADoubleClickResetsToTheOptions(double[] remembered, int[] expected)
	{
		var studio = RenderStudio(
			new PDStudioOptions { MainSplitSizes = [70, 30] },
			p => p.Add(x => x.MainSplitSizes, remembered).Add(x => x.MainSplitSizesChanged, (double[]? _) => { }));

		PanelSizes(studio).Should().Equal(expected);
		studio.FindComponent<PDSplitter>().Instance.DefaultSizes.Should().Equal(70, 30);
	}

	/// <summary>
	/// Verifies that a drag raises MainSplitSizesChanged with the new sizes, and a double-click raises it with null,
	/// meaning the options' sizes, as LeftPanelWidthChanged does for the left panel.
	/// </summary>
	[Fact]
	public async Task ADrag_RaisesTheNewSizes_AndADoubleClick_RaisesNull()
	{
		var raised = new List<double[]?>();
		var studio = RenderStudio(more: p => p.Add(x => x.MainSplitSizesChanged, raised.Add));
		var splitter = studio.FindComponent<PDSplitter>();

		await splitter.InvokeAsync(() => splitter.Instance.OnDragEnd([60.5, 39.5]));
		await splitter.InvokeAsync(() => splitter.Instance.OnSizesReset([75, 25]));

		raised.Should().HaveCount(2);
		raised[0].Should().Equal(60.5, 39.5);
		raised[1].Should().BeNull();
	}

	/// <summary>
	/// Verifies that the bar between the editor and the tabs says how to use it while a double-click resets it, from
	/// the options, and has no tooltip otherwise, as before.
	/// </summary>
	[Fact]
	public void TheMainSplitsBar_HasATooltip_OnlyWhileADoubleClickResetsIt()
	{
		var withoutHandler = RenderStudio();
		withoutHandler.FindComponent<PDSplitter>().Instance.GutterToolTip.Should().BeNull();

		var withHandler = RenderStudio(
			new PDStudioOptions { MainSplitResizeToolTip = "Drag me" },
			p => p.Add(x => x.MainSplitSizesChanged, (double[]? _) => { }));
		withHandler.FindComponent<PDSplitter>().Instance.GutterToolTip.Should().Be("Drag me");
		new PDStudioOptions().MainSplitResizeToolTip.Should().Be("Drag to resize the editor and the tabs, or double-click to give them their usual sizes");
	}

	/// <summary>
	/// Verifies that with Options.ShowOutputPanel off there is no split and no tabs, and the editor fills the main area.
	/// </summary>
	[Fact]
	public void ShowOutputPanel_Off_LeavesOutTheSplitAndTheTabs_AndTheEditorFillsTheMainArea()
	{
		var studio = RenderStudio(new PDStudioOptions { ShowOutputPanel = false });

		studio.FindComponents<PDSplitter>().Should().BeEmpty();
		studio.FindAll(".pd-studio-tabs").Should().BeEmpty();
		studio.Find(".pd-studio-main > .pd-studio-editor-only .pd-studio-editor-container").Should().NotBeNull();
	}

	/// <summary>
	/// Verifies that with Options.ShowOutputPanel off a host's EditorContent still takes the editor's place.
	/// </summary>
	[Fact]
	public void ShowOutputPanel_Off_StillShowsTheHostsEditorContent()
	{
		var studio = RenderStudio(
			new PDStudioOptions { ShowOutputPanel = false },
			p => p.Add(x => x.EditorContent, b => b.AddMarkupContent(0, "<div class=\"panels\">Panels</div>")));

		studio.Find(".pd-studio-editor-only .pd-studio-editor-content .panels").TextContent.Should().Be("Panels");
	}
}

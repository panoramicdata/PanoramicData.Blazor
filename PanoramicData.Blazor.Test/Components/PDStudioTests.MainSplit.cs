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

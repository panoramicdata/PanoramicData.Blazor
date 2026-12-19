using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Each result keeps its own sort (MS-30376): the grid shows one document's result and then another's, so a sort chosen
/// for one must not reorder the other, and coming back to the first shows it sorted as it was left. A new result, as from
/// running the code again, shows in its own order until sorted. Each holds with virtualised rows on and off.
/// </summary>
public partial class PDStudioTests
{
	// In no column's order, so a sort carried over from another result shows in its rows
	private static PDStudioResultSet Networks() => new()
	{
		Columns = [new("network", "text"), new("devices", "integer"), new("region", "text")],
		Rows =
		[
			["Warehouse", 7, "North"],
			["Branch", 2, "South"],
			["Head Office", 12, "East"]
		]
	};

	private static readonly string[] _networksAsGiven = ["Warehouse", "Branch", "Head Office"];

	private static readonly string[] _devicesAsGiven = ["HO-AP-14", "WH2-AP-07", "BN-MX-01"];

	private static readonly string[] _devicesByName = ["BN-MX-01", "HO-AP-14", "WH2-AP-07"];

	private IRenderedComponent<PDStudioResultGrid> RenderGrid(PDStudioResultSet set, bool virtualize)
		=> Render<PDStudioResultGrid>(p => p.Add(x => x.ResultSet, set).Add(x => x.VirtualizeRows, virtualize));

	// A column's drawn values; Virtualize's spacers are rows with no cells
	private static List<string> GridColumn<TComponent>(IRenderedComponent<TComponent> component, int index)
		where TComponent : IComponent
		=> [.. component.FindAll(".pd-studio-grid tbody tr").Where(r => r.Children.Length > 0).Select(r => r.Children[index + 1].TextContent)];

	private static List<string?> AriaSorts<TComponent>(IRenderedComponent<TComponent> component)
		where TComponent : IComponent
		=> [.. component.FindAll(".pd-studio-grid thead th[aria-sort]").Select(th => th.GetAttribute("aria-sort"))];

	private static List<string> SortMarks<TComponent>(IRenderedComponent<TComponent> component)
		where TComponent : IComponent
		=> [.. component.FindAll(".pd-studio-grid-sort").Select(mark => mark.TextContent)];

	private static Task ClickHeadingAsync<TComponent>(IRenderedComponent<TComponent> component, int column)
		where TComponent : IComponent
		=> component.FindAll(".pd-studio-grid-heading")[column].ClickAsync(new MouseEventArgs());

	// Runs the shown document, which then shows the given result
	private async Task RunShownDocumentAsync(IRenderedComponent<PDStudio> studio, PDStudioResultSet set)
	{
		_service.ResultSet = set;
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => studio.Instance.ResultSet.Should().BeSameAs(set));
	}

	/// <summary>
	/// Verifies that a result given after another was sorted shows in its own order, with no column marked as sorted.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ResultSort_AnotherResult_ShowsInItsOwnOrder(bool virtualize)
	{
		var grid = RenderGrid(Devices(), virtualize);
		await ClickHeadingAsync(grid, 0);

		grid.Render(p => p.Add(x => x.ResultSet, Networks()));

		GridColumn(grid, 0).Should().Equal(_networksAsGiven);
		AriaSorts(grid).Should().Equal("none", "none", "none");
		SortMarks(grid).Should().Equal("", "", "");
	}

	/// <summary>
	/// Verifies that two results given in turn each keep the sort chosen for them, with the mark on that column.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ResultSort_EachResultKeepsItsOwnSort(bool virtualize)
	{
		var devices = Devices();
		var networks = Networks();
		var grid = RenderGrid(devices, virtualize);
		await ClickHeadingAsync(grid, 0);
		grid.Render(p => p.Add(x => x.ResultSet, networks));
		await ClickHeadingAsync(grid, 1);
		await ClickHeadingAsync(grid, 1);

		grid.Render(p => p.Add(x => x.ResultSet, devices));

		GridColumn(grid, 0).Should().Equal(_devicesByName);
		AriaSorts(grid).Should().Equal("ascending", "none", "none");
		SortMarks(grid).Should().Equal(" ▲", "", "");

		grid.Render(p => p.Add(x => x.ResultSet, networks));

		GridColumn(grid, 0).Should().Equal("Head Office", "Warehouse", "Branch");
		AriaSorts(grid).Should().Equal("none", "descending", "none");
		SortMarks(grid).Should().Equal("", " ▼", "");
	}

	/// <summary>
	/// Verifies that a new result, as from running the same code again, starts unsorted even though it has the same
	/// columns and rows as the one sorted before it.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ResultSort_ANewResultStartsUnsorted(bool virtualize)
	{
		var grid = RenderGrid(Devices(), virtualize);
		await ClickHeadingAsync(grid, 0);

		grid.Render(p => p.Add(x => x.ResultSet, Devices()));

		GridColumn(grid, 0).Should().Equal(_devicesAsGiven);
		AriaSorts(grid).Should().Equal("none", "none", "none");
	}

	/// <summary>
	/// Verifies the reported case in the studio: sorting one document's result leaves another document's in its own order,
	/// and the first is still sorted when it is chosen again.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ResultSort_EachDocumentKeepsItsOwnSort(bool virtualize)
	{
		var studio = RenderDocuments(new PDStudioOptions { VirtualizeResultRows = virtualize }, _ => { });
		await RunShownDocumentAsync(studio, Devices());
		Choose(studio, "o");
		await RunShownDocumentAsync(studio, Networks());
		Choose(studio, "q");
		await ClickHeadingAsync(studio, 0);

		Choose(studio, "o");

		GridColumn(studio, 0).Should().Equal(_networksAsGiven);
		AriaSorts(studio).Should().Equal("none", "none", "none");

		Choose(studio, "q");

		GridColumn(studio, 0).Should().Equal(_devicesByName);
		AriaSorts(studio).Should().Equal("ascending", "none", "none");
		SortMarks(studio).Should().Equal(" ▲", "", "");
	}

	/// <summary>
	/// Verifies that a document's sort lasts while a document with no result is shown, which takes the grid away.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ResultSort_LastsWhileADocumentWithNoResultIsShown(bool virtualize)
	{
		var studio = RenderDocuments(new PDStudioOptions { VirtualizeResultRows = virtualize }, _ => { });
		await RunShownDocumentAsync(studio, Devices());
		await ClickHeadingAsync(studio, 0);

		Choose(studio, "o");
		studio.FindAll(".pd-studio-grid").Should().BeEmpty();
		Choose(studio, "q");

		GridColumn(studio, 0).Should().Equal(_devicesByName);
		AriaSorts(studio).Should().Equal("ascending", "none", "none");
		SortMarks(studio).Should().Equal(" ▲", "", "");
	}

	/// <summary>
	/// Verifies that running a sorted document's code again shows the new result in its own order.
	/// </summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task ResultSort_RunningAgainShowsTheNewResultUnsorted(bool virtualize)
	{
		var studio = RenderDocuments(new PDStudioOptions { VirtualizeResultRows = virtualize }, _ => { });
		await RunShownDocumentAsync(studio, Devices());
		await ClickHeadingAsync(studio, 0);

		await RunShownDocumentAsync(studio, Devices());

		GridColumn(studio, 0).Should().Equal(_devicesAsGiven);
		AriaSorts(studio).Should().Equal("none", "none", "none");
	}
}

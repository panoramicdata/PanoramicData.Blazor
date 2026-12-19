using System.Globalization;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Virtualised result rows: with <see cref="PDStudioOptions.VirtualizeResultRows"/> on, the grid draws only the rows in
/// view and a few either side, so a large result shows quickly, while it still sorts, marks NULLs and numbers, numbers
/// its rows and raises row clicks. Off, the default, every row is drawn as before.
/// </summary>
public partial class PDStudioTests
{
	private const int _manyRows = 10_000;

	private static readonly PDStudioOptions _virtualized = new() { VirtualizeResultRows = true };

	private static PDStudioResultSet Readings(int count) => new()
	{
		Columns = [new("id", "integer"), new("device", "text"), new("reading", "numeric")],
		Rows = [.. Enumerable.Range(1, count).Select(i => new object?[] { i, $"DEV-{i % 50:D2}", i % 7 == 0 ? null : i * 0.5m })]
	};

	private async Task<IRenderedComponent<PDStudio>> RunAsync(
		PDStudioResultSet set,
		PDStudioOptions options,
		Action<ComponentParameterCollectionBuilder<PDStudio>>? more = null)
	{
		_service.ResultSet = set;
		var studio = RenderStudio(options, more);
		await TypeAsync(studio, "SELECT * FROM readings");
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => studio.FindAll(".pd-studio-grid").Should().ContainSingle());
		return studio;
	}

	// The drawn rows: Virtualize's spacers, before and after them, are rows with no cells.
	private static List<AngleSharp.Dom.IElement> DrawnRows(IRenderedComponent<PDStudio> studio)
		=> [.. studio.FindAll(".pd-studio-grid tbody tr").Where(r => r.Children.Length > 0)];

	private static List<string> DrawnColumn(IRenderedComponent<PDStudio> studio, int index)
		=> [.. DrawnRows(studio).Select(r => r.Children[index + 1].TextContent)];

	private static List<string> DrawnRowNumbers(IRenderedComponent<PDStudio> studio)
		=> [.. DrawnRows(studio).Select(r => r.Children[0].TextContent)];

	/// <summary>Verifies that virtualisation is off unless the host turns it on.</summary>
	[Fact]
	public void VirtualizeResultRows_IsOffByDefault()
	{
		new PDStudioOptions().VirtualizeResultRows.Should().BeFalse();
		Render<PDStudioResultGrid>(p => p.Add(x => x.ResultSet, Devices())).Instance.VirtualizeRows.Should().BeFalse();
	}

	/// <summary>Verifies that with the option off every one of 10,000 rows is drawn, as before, with no spacers.</summary>
	[Fact]
	public async Task VirtualizeResultRows_Off_DrawsEveryRow()
	{
		var studio = await RunAsync(Readings(_manyRows), new PDStudioOptions());

		studio.FindAll(".pd-studio-grid tbody tr").Should().HaveCount(_manyRows).And.OnlyContain(r => r.Children.Length == 4);
		studio.Find(".pd-studio-grid").ClassList.Should().NotContain("pd-studio-grid-virtual");
		studio.FindAll(".pd-studio-grid-sizer").Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that with the option on, PDStudio hands it to the grid, which draws only a window of 10,000 rows from
	/// the first, and that the spacer after them keeps the scroll range of all the rest.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_DrawsOnlyAWindowOfTheRows()
	{
		var studio = await RunAsync(Readings(_manyRows), _virtualized);

		studio.FindComponent<PDStudioResultGrid>().Instance.VirtualizeRows.Should().BeTrue();
		studio.Find(".pd-studio-grid").ClassList.Should().Contain("pd-studio-grid-virtual");
		var drawn = DrawnRowNumbers(studio);
		drawn.Should().NotBeEmpty().And.HaveCountLessThan(_manyRows / 10);
		drawn.Should().Equal(Enumerable.Range(1, drawn.Count).Select(n => n.ToString(CultureInfo.InvariantCulture)));
		DrawnColumn(studio, 0).Should().Equal(drawn, "the result set's own order is kept until a heading is clicked");
		var after = studio.FindAll(".pd-studio-grid tbody tr").Last();
		after.Children.Should().BeEmpty();
		after.GetAttribute("data-blazor-virtualize-reserved-height").Should().MatchRegex(@"^[1-9]\d*(\.\d+)?$");
	}

	/// <summary>
	/// Verifies that sorting covers every row, not only those drawn: descending by id, 10,000 comes first, numbered 1.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_SortsEveryRow()
	{
		var studio = await RunAsync(Readings(_manyRows), _virtualized);
		var heading = () => studio.FindAll(".pd-studio-grid-heading")[0];

		heading().Click();
		heading().Click();

		DrawnColumn(studio, 0).Take(3).Should().Equal("10000", "9999", "9998");
		DrawnRowNumbers(studio).Take(3).Should().Equal("1", "2", "3");
		studio.FindAll("thead th")[1].GetAttribute("aria-sort").Should().Be("descending");
	}

	/// <summary>
	/// Verifies the grid's look with the option on: column types, NULL marked, numbers aligned right, sorting through the
	/// heading, and row numbers that follow the sorted order.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_KeepsTheGridsLookAndSorting()
	{
		var studio = await RunAsync(Devices(), _virtualized);
		var heading = () => studio.FindAll(".pd-studio-grid-heading")[2];

		studio.FindAll(".pd-studio-grid-type").Select(t => t.TextContent).Should().Equal("text", "integer", "timestamp");
		DrawnColumn(studio, 2).Should().Equal("2026-10-21 17:40:00", "NULL", "2026-10-29 06:12:00");
		studio.FindAll("tbody .pd-studio-grid-null").Should().ContainSingle().Which.TextContent.Should().Be("NULL");
		studio.FindAll("tbody .pd-studio-grid-number").Select(c => c.TextContent).Should().Equal("12", "3", "40");

		heading().Click();
		DrawnColumn(studio, 0).Should().Equal("WH2-AP-07", "HO-AP-14", "BN-MX-01");
		DrawnRowNumbers(studio).Should().Equal("1", "2", "3");

		heading().Click();
		DrawnColumn(studio, 0).Should().Equal("BN-MX-01", "HO-AP-14", "WH2-AP-07");

		heading().Click();
		DrawnColumn(studio, 0).Should().Equal("HO-AP-14", "WH2-AP-07", "BN-MX-01");
	}

	/// <summary>
	/// Verifies that stripes follow the row number rather than the row's place among those drawn, which changes as the
	/// grid scrolls.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_StripesEveryOtherRowByItsNumber()
	{
		var studio = await RunAsync(Devices(), _virtualized);

		DrawnRows(studio).Select(r => r.ClassList.Contains("pd-studio-grid-stripe")).Should().Equal(false, true, false);
	}

	/// <summary>
	/// Verifies that a hidden row in the heading holds each column's longest value, and the highest row number, so the
	/// columns keep the widths every row needs rather than changing with the rows drawn.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_ColumnsAreSizedForEveryRow()
	{
		var studio = await RunAsync(Devices(), _virtualized);

		var sizer = studio.Find("thead tr.pd-studio-grid-sizer");
		sizer.GetAttribute("aria-hidden").Should().Be("true");
		sizer.Children.Select(c => c.TextContent).Should().Equal("3", "WH2-AP-07", "12", "2026-10-21 17:40:00");
	}

	/// <summary>Verifies that a NULL is sized as the NULL the grid shows, not as an empty value.</summary>
	[Fact]
	public async Task VirtualizeResultRows_On_SizesANullAsShown()
	{
		var set = new PDStudioResultSet { Columns = [new("note", "text")], Rows = [["a"], [null]] };

		var studio = await RunAsync(set, _virtualized);

		studio.Find("thead tr.pd-studio-grid-sizer").Children.Select(c => c.TextContent).Should().Equal("2", "NULL");
	}

	/// <summary>
	/// Verifies that clicks and Enter on drawn rows still raise the row's index in the result set after sorting, and
	/// that bound rows are still clickable and focusable.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_RowClickAndEnterRaiseTheResultSetRow()
	{
		var studio = await RunAsync(Devices(), _virtualized, p => p.Add(x => x.OnResultRowClick, (PDStudioResultRowClickEventArgs e) => _rowClicks.Add(e)));
		studio.FindAll(".pd-studio-grid-heading")[1].Click();

		DrawnRows(studio).Should().OnlyContain(r => r.ClassList.Contains("pd-studio-grid-clickable") && r.GetAttribute("tabindex") == "0");
		DrawnRows(studio)[0].Click();
		DrawnRows(studio)[2].KeyDown(new KeyboardEventArgs { Key = "Enter" });

		_rowClicks.Select(c => c.RowIndex).Should().Equal(1, 2);
		_rowClicks.Select(c => c.GetValue("device")).Should().Equal("WH2-AP-07", "BN-MX-01");
	}

	private const string _gridScript = "./_content/PanoramicData.Blazor/PDStudioResultGrid.razor.js";

	private bool GridScriptImported()
		=> JSInterop.Invocations.Any(i => i.Identifier == "import" && Equals(i.Arguments.FirstOrDefault(), _gridScript));

	/// <summary>
	/// Verifies that virtualised rows a host handles clicks on, which Tab moves between, get the script that carries Tab
	/// past the last row drawn, given the grid.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_ClickableRows_LoadTheTabScript()
	{
		var module = JSInterop.SetupModule(_gridScript);
		module.SetupVoid("initialize", _ => true);

		var studio = await RunAsync(Devices(), _virtualized, p => p.Add(x => x.OnResultRowClick, (PDStudioResultRowClickEventArgs e) => _rowClicks.Add(e)));

		studio.WaitForAssertion(() => module.VerifyInvoke("initialize").Arguments.Should().ContainSingle()
			.Which.Should().BeOfType<ElementReference>());
	}

	/// <summary>
	/// Verifies that the script is not loaded where Tab has no rows to move between, or every row is drawn: rows no click is
	/// bound to, or the option off.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_TabScript_OnlyForVirtualizedClickableRows()
	{
		await RunAsync(Devices(), _virtualized);
		await RunAsync(Devices(), new PDStudioOptions(), p => p.Add(x => x.OnResultRowClick, (PDStudioResultRowClickEventArgs e) => _rowClicks.Add(e)));

		GridScriptImported().Should().BeFalse();
	}

	/// <summary>Verifies that the script lets go of the grid when the grid goes.</summary>
	[Fact]
	public async Task VirtualizeResultRows_TabScript_IsReleasedWithTheGrid()
	{
		var module = JSInterop.SetupModule(_gridScript);
		module.SetupVoid("initialize", _ => true);
		module.SetupVoid("dispose", _ => true);
		var studio = await RunAsync(Devices(), _virtualized, p => p.Add(x => x.OnResultRowClick, (PDStudioResultRowClickEventArgs e) => _rowClicks.Add(e)));
		studio.WaitForAssertion(() => module.VerifyInvoke("initialize"));

		await DisposeComponentsAsync();

		module.VerifyInvoke("dispose").Arguments.Should().ContainSingle().Which.Should().BeOfType<ElementReference>();
	}

	/// <summary>Verifies that a result with no rows still says so with the option on.</summary>
	[Fact]
	public async Task VirtualizeResultRows_On_NoRowsStillSaysSo()
	{
		var studio = await RunAsync(new PDStudioResultSet { Columns = [new("id", "bigint")] }, _virtualized);

		studio.Find(".pd-studio-grid-empty").TextContent.Should().Be("No rows");
	}

	/// <summary>
	/// Verifies the case the option is for: switching back to a document whose result holds 10,000 rows draws only a
	/// window of them, from its first row.
	/// </summary>
	[Fact]
	public async Task VirtualizeResultRows_On_SwitchingBackToALargeResultDrawsOnlyAWindow()
	{
		_service.ResultSet = Readings(_manyRows);
		var studio = RenderDocuments(_virtualized, _ => { });
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => studio.FindAll(".pd-studio-grid").Should().ContainSingle());

		Choose(studio, "o");
		studio.FindAll(".pd-studio-grid").Should().BeEmpty();
		Choose(studio, "q");

		var drawn = DrawnRowNumbers(studio);
		drawn.Should().NotBeEmpty().And.HaveCountLessThan(_manyRows / 10);
		DrawnColumn(studio, 0)[0].Should().Be("1");
	}

	/// <summary>
	/// Verifies that when the grid is given another result, as when a host shows another document's, it draws the new
	/// rows and sizes its columns for them, rather than keeping the first result's.
	/// </summary>
	[Fact]
	public void VirtualizeResultRows_On_AnotherResultReplacesTheRowsAndSizes()
	{
		var grid = Render<PDStudioResultGrid>(p => p.Add(x => x.ResultSet, Devices()).Add(x => x.VirtualizeRows, true));

		grid.Render(p => p.Add(x => x.ResultSet, Readings(2)));

		grid.FindAll("tbody tr").Where(r => r.Children.Length > 0).Select(r => r.Children[1].TextContent).Should().Equal("1", "2");
		grid.Find("thead tr.pd-studio-grid-sizer").Children.Select(c => c.TextContent).Should().Equal("2", "1", "DEV-01", "0.5");
	}
}

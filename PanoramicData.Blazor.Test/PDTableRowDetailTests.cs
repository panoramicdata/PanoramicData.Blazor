using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Exceptions;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Tests the optional expandable row detail of <see cref="PDTable{TItem}"/> (issue #422).
/// </summary>
public class PDTableRowDetailTests : BunitContext
{
	private readonly RefreshRowProvider _provider = new(3);

	/// <summary>Sets up the rendering context.</summary>
	public PDTableRowDetailTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		Services.AddPanoramicDataBlazor();
	}

	private static RefreshRow Row(int id) => new(id, id switch { 1 => "Alpha", 2 => "Beta", 3 => "Gamma", _ => "Delta" });

	private static void IdColumn(RenderTreeBuilder builder)
	{
		builder.OpenComponent<PDColumn<RefreshRow>>(0);
		builder.AddAttribute(1, nameof(PDColumn<RefreshRow>.Id), nameof(RefreshRow.Id));
		builder.AddAttribute(2, nameof(PDColumn<RefreshRow>.Field), (System.Linq.Expressions.Expression<Func<RefreshRow, object>>)(row => row.Id));
		builder.CloseComponent();
	}

	private static RenderFragment<RefreshRow> DetailText => row => builder =>
	{
		builder.OpenElement(0, "span");
		builder.AddAttribute(1, "class", "detail-content");
		builder.AddContent(2, $"Detail of {row.Name}");
		builder.CloseElement();
	};

	private IRenderedComponent<PDTable<RefreshRow>> RenderTable(
		RenderFragment<RefreshRow>? detail,
		bool checkboxes = false,
		string tableClass = "",
		int rows = 3,
		bool twoColumns = true,
		EventCallback<TableRowDetailEventArgs<RefreshRow>>? changed = null,
		bool allowEdit = false)
	{
		_provider.Rows = [.. Enumerable.Range(1, rows).Select(Row)];
		var table = Render<PDTable<RefreshRow>>(p =>
		{
			p.Add(x => x.Id, "golden")
				.Add(x => x.DataProvider, _provider)
				.Add(x => x.KeyField, r => r.Id)
				.Add(x => x.SelectionMode, TableSelectionMode.Multiple)
				.Add(x => x.ShowCheckboxes, checkboxes)
				.Add(x => x.TableClass, tableClass)
				.Add(x => x.ShowPager, false)
				.Add(x => x.AllowEdit, allowEdit)
				.Add(x => x.ChildContent, b =>
				{
					RefreshColumns.Name(b, sortable: true);
					if (twoColumns)
					{
						IdColumn(b);
					}
				});
			if (detail is not null)
			{
				p.Add(x => x.RowDetailTemplate, detail);
			}

			if (changed is { } callback)
			{
				p.Add(x => x.RowDetailExpandedChanged, callback);
			}
		});
		table.WaitForAssertion(() => table.FindAll("tbody tr.pdtablerow").Should().HaveCount(rows));
		return table;
	}

	/// <summary>The body rows in order, as "row:Name" or "detail:Name" for a detail row.</summary>
	private static List<string> BodyRows(IRenderedComponent<PDTable<RefreshRow>> table)
		=> [.. table.FindAll("tbody > tr").Select(tr => tr.ClassList.Contains("pdtablerow-detail")
			? "detail:" + tr.TextContent.Trim().Replace("Detail of ", string.Empty, StringComparison.Ordinal)
			: "row:" + tr.QuerySelector("td")!.TextContent.Trim())];

	/// <summary>
	/// Normalises line endings and drops the CSS isolation scope attribute, whose generated name is not part of
	/// the component's behaviour and may differ between build machines.
	/// </summary>
	private static string Normalise(string markup)
		=> System.Text.RegularExpressions.Regex.Replace(markup.Replace("\r\n", "\n", StringComparison.Ordinal), " b-[a-z0-9]{10}(?=[ />])", string.Empty);

	// AC1 ------------------------------------------------------------------------------------------------------

	/// <summary>
	/// Without a <see cref="PDTable{TItem}.RowDetailTemplate"/> the table renders exactly the markup it rendered
	/// before row details existed.
	/// </summary>
	/// <param name="name">The golden markup to compare against.</param>
	[Theory]
	[InlineData(nameof(PDTableGoldenMarkup.Plain))]
	[InlineData(nameof(PDTableGoldenMarkup.Checkboxes))]
	[InlineData(nameof(PDTableGoldenMarkup.Nodata))]
	[InlineData(nameof(PDTableGoldenMarkup.Striped))]
	public void NoTemplate_RendersTheSameMarkupAsBefore(string name)
	{
		var (rows, checkboxes, tableClass, expected) = name switch
		{
			nameof(PDTableGoldenMarkup.Plain) => (3, false, "", PDTableGoldenMarkup.Plain),
			nameof(PDTableGoldenMarkup.Checkboxes) => (3, true, "", PDTableGoldenMarkup.Checkboxes),
			nameof(PDTableGoldenMarkup.Nodata) => (0, false, "", PDTableGoldenMarkup.Nodata),
			_ => (4, false, "table-striped", PDTableGoldenMarkup.Striped),
		};
		_provider.Rows = [.. Enumerable.Range(1, rows).Select(Row)];

		var table = Render<PDTable<RefreshRow>>(p => p
			.Add(x => x.Id, "golden")
			.Add(x => x.DataProvider, _provider)
			.Add(x => x.KeyField, r => r.Id)
			.Add(x => x.SelectionMode, TableSelectionMode.Multiple)
			.Add(x => x.ShowCheckboxes, checkboxes)
			.Add(x => x.TableClass, tableClass)
			.Add(x => x.ShowPager, false)
			.Add(x => x.ChildContent, b => RefreshColumns.Name(b, sortable: false)));
		table.WaitForAssertion(() => table.FindAll("tbody tr.pdtablerow").Should().HaveCount(rows));

		Normalise(table.Markup).Should().Be(Normalise(expected));
	}

	/// <summary>Without a template, marking a row expanded renders nothing extra.</summary>
	[Fact]
	public async Task NoTemplate_ExpandingARow_RendersNoDetailRow()
	{
		var table = RenderTable(detail: null);

		await table.InvokeAsync(() => table.Instance.ExpandRowDetail(Row(2)));

		table.FindAll("tr.pdtablerow-detail").Should().BeEmpty();
		BodyRows(table).Should().Equal("row:Alpha", "row:Beta", "row:Gamma");
	}

	/// <summary>With a template but nothing expanded, the body holds only the data rows.</summary>
	[Fact]
	public void Template_NothingExpanded_RendersNoDetailRow()
	{
		var table = RenderTable(DetailText);

		table.FindAll("tr.pdtablerow-detail").Should().BeEmpty();
		table.Instance.IsRowDetailExpanded(Row(1)).Should().BeFalse();
	}

	// AC2 ------------------------------------------------------------------------------------------------------

	/// <summary>An expanded row is followed directly by one detail row whose cell spans every column.</summary>
	[Fact]
	public async Task Expanded_RendersOneDetailRowDirectlyAfterItsRow()
	{
		var table = RenderTable(DetailText);

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		BodyRows(table).Should().Equal("row:Alpha", "row:Beta", "detail:Beta", "row:Gamma");
		var cells = table.Find("tr.pdtablerow-detail").Children;
		cells.Should().ContainSingle();
		cells[0].GetAttribute("colspan").Should().Be("2");
		cells[0].QuerySelector(".detail-content")!.TextContent.Should().Be("Detail of Beta");
	}

	/// <summary>The detail cell also spans the checkbox column when it is shown.</summary>
	[Fact]
	public async Task Expanded_WithCheckboxes_SpansTheCheckboxColumnToo()
	{
		var table = RenderTable(DetailText, checkboxes: true);

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));

		var headerCells = table.FindAll("thead > tr > th").Count;
		headerCells.Should().Be(3);
		table.Find("tr.pdtablerow-detail > td").GetAttribute("colspan").Should().Be("3");
	}

	/// <summary>The detail row is not a data row, so row selectors and row counts ignore it.</summary>
	[Fact]
	public async Task Expanded_DetailRowIsNotADataRow()
	{
		var table = RenderTable(DetailText);

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));

		var detail = table.Find("tr.pdtablerow-detail");
		detail.ClassList.Should().NotContain("pdtablerow");
		detail.HasAttribute("id").Should().BeFalse();
		table.FindAll("tbody tr.pdtablerow").Should().HaveCount(3);
	}

	// AC3 ------------------------------------------------------------------------------------------------------

	/// <summary>Toggling twice expands and then collapses the row.</summary>
	[Fact]
	public async Task Toggle_ExpandsThenCollapses()
	{
		var table = RenderTable(DetailText);

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));
		table.Instance.IsRowDetailExpanded(Row(2)).Should().BeTrue();

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));
		table.Instance.IsRowDetailExpanded(Row(2)).Should().BeFalse();
		table.FindAll("tr.pdtablerow-detail").Should().BeEmpty();
	}

	/// <summary>Several rows can be expanded at once, each with its own detail.</summary>
	[Fact]
	public async Task SeveralRowsCanBeExpandedAtOnce()
	{
		var table = RenderTable(DetailText);

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(3)));

		BodyRows(table).Should().Equal("row:Alpha", "detail:Alpha", "row:Beta", "row:Gamma", "detail:Gamma");
	}

	/// <summary>Expand and collapse set the state directly and are idempotent; expansion is keyed, not by reference.</summary>
	[Fact]
	public async Task ExpandAndCollapse_AreKeyedAndIdempotent()
	{
		var table = RenderTable(DetailText);

		await table.InvokeAsync(() => table.Instance.ExpandRowDetail(Row(2)));
		await table.InvokeAsync(() => table.Instance.ExpandRowDetail(Row(2)));
		BodyRows(table).Should().Equal("row:Alpha", "row:Beta", "detail:Beta", "row:Gamma");
		table.Instance.IsRowDetailExpanded(new RefreshRow(2, "Another copy")).Should().BeTrue();

		await table.InvokeAsync(() => table.Instance.CollapseRowDetail(Row(2)));
		await table.InvokeAsync(() => table.Instance.CollapseRowDetail(Row(2)));
		table.FindAll("tr.pdtablerow-detail").Should().BeEmpty();
	}

	/// <summary>Toggling raises <see cref="PDTable{TItem}.RowDetailExpandedChanged"/> with the item and its new state.</summary>
	[Fact]
	public async Task Toggle_RaisesExpandedChanged()
	{
		var raised = new List<(int Id, bool Expanded)>();
		var callback = EventCallback.Factory.Create<TableRowDetailEventArgs<RefreshRow>>(this, args => raised.Add((args.Item.Id, args.IsExpanded)));
		var table = RenderTable(DetailText, changed: callback);

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		raised.Should().Equal((2, true), (2, false));
	}

	/// <summary>A button in a column template can toggle its row without selecting it.</summary>
	[Fact]
	public async Task ToggleButtonInAColumnTemplate_ExpandsTheRow()
	{
		_provider.Rows = [Row(1), Row(2)];
		IRenderedComponent<PDTable<RefreshRow>>? table = null;
		table = Render<PDTable<RefreshRow>>(p => p
			.Add(x => x.DataProvider, _provider)
			.Add(x => x.KeyField, r => r.Id)
			.Add(x => x.SelectionMode, TableSelectionMode.Single)
			.Add(x => x.ShowPager, false)
			.Add(x => x.RowDetailTemplate, DetailText)
			.Add(x => x.ChildContent, b =>
			{
				b.OpenComponent<PDColumn<RefreshRow>>(0);
				b.AddAttribute(1, nameof(PDColumn<RefreshRow>.Id), "Toggle");
				b.AddAttribute(2, nameof(PDColumn<RefreshRow>.Template), (RenderFragment<RefreshRow>)(row => tb =>
				{
					tb.OpenElement(0, "button");
					tb.AddAttribute(1, "class", "toggle");
					tb.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => table!.Instance.ToggleRowDetailAsync(row)));
					tb.AddEventStopPropagationAttribute(3, "onclick", true);
					tb.AddEventStopPropagationAttribute(4, "onmouseup", true);
					tb.CloseElement();
				}));
				b.CloseComponent();
			}));
		table.WaitForAssertion(() => table.FindAll("tbody tr.pdtablerow").Should().HaveCount(2));

		await table.FindAll("button.toggle")[1].ClickAsync(new MouseEventArgs());

		table.FindAll("tbody > tr")[2].ClassList.Should().Contain("pdtablerow-detail");
		table.Instance.Selection.Should().BeEmpty();
	}

	// AC4 ------------------------------------------------------------------------------------------------------

	/// <summary>A refresh keeps expanded rows that are still present and drops those that have gone.</summary>
	[Fact]
	public async Task Refresh_KeepsPresentRowsExpanded_AndDropsRemovedOnes()
	{
		var table = RenderTable(DetailText);
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		_provider.Rows.RemoveAll(r => r.Id == 2);
		await table.InvokeAsync(() => table.Instance.RefreshAsync());

		BodyRows(table).Should().Equal("row:Alpha", "detail:Alpha", "row:Gamma");
		table.Instance.IsRowDetailExpanded(Row(2)).Should().BeFalse();

		// The dropped row does not come back expanded if it reappears.
		_provider.Rows.Insert(1, Row(2));
		await table.InvokeAsync(() => table.Instance.RefreshAsync());
		BodyRows(table).Should().Equal("row:Alpha", "detail:Alpha", "row:Beta", "row:Gamma");
	}

	/// <summary>Sorting keeps an expanded row expanded, with its detail following it to its new position.</summary>
	[Fact]
	public async Task Sort_KeepsTheRowExpanded()
	{
		var table = RenderTable(DetailText);
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));

		await table.InvokeAsync(() => table.Instance.SortAsync(new SortCriteria(nameof(RefreshRow.Name), SortDirection.Descending)));

		BodyRows(table).Should().Equal("row:Gamma", "row:Beta", "row:Alpha", "detail:Alpha");
	}

	/// <summary>Paging away and back keeps a row expanded.</summary>
	[Fact]
	public async Task Paging_KeepsTheRowExpanded()
	{
		_provider.Rows = [.. Enumerable.Range(1, 4).Select(Row)];
		var table = Render<PDTable<RefreshRow>>(p => p
			.Add(x => x.DataProvider, _provider)
			.Add(x => x.KeyField, r => r.Id)
			.Add(x => x.PageCriteria, new PageCriteria(1, 2))
			.Add(x => x.RowDetailTemplate, DetailText)
			.Add(x => x.ChildContent, b => RefreshColumns.Name(b, sortable: false)));
		table.WaitForAssertion(() => table.FindAll("tbody tr.pdtablerow").Should().HaveCount(2));
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));

		await table.InvokeAsync(() => table.Instance.PageAsync(new PageCriteria(2, 2)));
		BodyRows(table).Should().Equal("row:Gamma", "row:Delta");

		await table.InvokeAsync(() => table.Instance.PageAsync(new PageCriteria(1, 2)));
		BodyRows(table).Should().Equal("row:Alpha", "detail:Alpha", "row:Beta");
	}

	/// <summary>
	/// When an earlier expanded row goes, a later row's detail keeps its own component instance rather than being
	/// handed the instance that belonged to the removed row.
	/// </summary>
	[Fact]
	public async Task Refresh_RemovingAnEarlierExpandedRow_KeepsEachDetailWithItsRow()
	{
		RenderFragment<RefreshRow> detail = row => builder =>
		{
			builder.OpenComponent<DetailProbe>(0);
			builder.AddAttribute(1, nameof(DetailProbe.Item), row);
			builder.CloseComponent();
		};
		var table = RenderTable(detail);
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		_provider.Rows.RemoveAll(r => r.Id == 1);
		await table.InvokeAsync(() => table.Instance.RefreshAsync());

		var probes = table.FindComponents<DetailProbe>();
		probes.Should().ContainSingle();
		probes[0].Instance.InitialItemId.Should().Be(2);
	}

	// AC5 ------------------------------------------------------------------------------------------------------

	/// <summary>Mouse events in a detail row do not select the parent row or clear the selection.</summary>
	[Fact]
	public async Task MouseInDetailRow_DoesNotChangeTheSelection()
	{
		var table = RenderTable(DetailText);
		await table.FindAll("tbody tr.pdtablerow")[0].MouseUpAsync(new MouseEventArgs { Button = 0 });
		table.Instance.Selection.Should().Equal("1");
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		var content = table.Find("tr.pdtablerow-detail .detail-content");
		await content.MouseDownAsync(new MouseEventArgs { Button = 0 });
		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").MouseUpAsync(new MouseEventArgs { Button = 0 }));
		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").ClickAsync(new MouseEventArgs()));
		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").DoubleClickAsync(new MouseEventArgs()));

		table.Instance.Selection.Should().Equal("1");
	}

	/// <summary>Clicking in the detail row of the selected row does not start an edit of that row.</summary>
	[Fact]
	public async Task ClickInDetailRow_DoesNotStartAnEdit()
	{
		var table = RenderTable(DetailText, allowEdit: true);
		await table.FindAll("tbody tr.pdtablerow")[1].MouseUpAsync(new MouseEventArgs { Button = 0 });
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").MouseUpAsync(new MouseEventArgs { Button = 0 }));
		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").DoubleClickAsync(new MouseEventArgs()));
		await Task.Delay(400, Xunit.TestContext.Current.CancellationToken);

		table.Instance.IsEditing.Should().BeFalse();
		table.Instance.Selection.Should().Equal("2");
	}

	/// <summary>Keys pressed inside a detail row do not move the selection or start an edit.</summary>
	[Fact]
	public async Task KeysInDetailRow_DoNotReachTheTable()
	{
		var keys = 0;
		_provider.Rows = [Row(1), Row(2), Row(3)];
		var table = Render<PDTable<RefreshRow>>(p => p
			.Add(x => x.DataProvider, _provider)
			.Add(x => x.KeyField, r => r.Id)
			.Add(x => x.SelectionMode, TableSelectionMode.Single)
			.Add(x => x.AllowEdit, true)
			.Add(x => x.ShowPager, false)
			.Add(x => x.KeyDown, EventCallback.Factory.Create<KeyboardEventArgs>(this, () => keys++))
			.Add(x => x.RowDetailTemplate, DetailText)
			.Add(x => x.ChildContent, b => RefreshColumns.Name(b, sortable: false)));
		table.WaitForAssertion(() => table.FindAll("tbody tr.pdtablerow").Should().HaveCount(3));
		await table.FindAll("tbody tr.pdtablerow")[1].MouseUpAsync(new MouseEventArgs { Button = 0 });
		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(2)));

		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").KeyDownAsync(new KeyboardEventArgs { Code = "ArrowDown", Key = "ArrowDown" }));
		await DispatchIfHandledAsync(() => table.Find("tr.pdtablerow-detail .detail-content").KeyDownAsync(new KeyboardEventArgs { Code = "F2", Key = "F2" }));

		table.Instance.Selection.Should().Equal("2");
		table.Instance.IsEditing.Should().BeFalse();
		keys.Should().Be(0);
	}

	/// <summary>
	/// Dispatches an event, treating "no handler for this event" as the event doing nothing, which is what a
	/// browser does when nothing listens for it.
	/// </summary>
	private static async Task DispatchIfHandledAsync(Func<Task> dispatch)
	{
		try
		{
			await dispatch();
		}
		catch (MissingEventHandlerException)
		{
			// Nothing on the detail row or above it handles the event, so it has no effect.
		}
	}

	// AC6 ------------------------------------------------------------------------------------------------------

	/// <summary>
	/// Expanding a row leaves the data rows' markup unchanged, so only the stylesheet decides their banding.
	/// </summary>
	[Fact]
	public async Task Striped_ExpandingARow_LeavesTheDataRowsUnchanged()
	{
		var table = RenderTable(DetailText, tableClass: "table-striped", rows: 4);
		var before = table.FindAll("tbody tr.pdtablerow").Select(tr => tr.OuterHtml).ToList();

		await table.InvokeAsync(() => table.Instance.ToggleRowDetailAsync(Row(1)));

		var after = table.FindAll("tbody tr.pdtablerow").Select(tr => tr.OuterHtml).ToList();
		after.Select(StripHandlerIds).Should().Equal(before.Select(StripHandlerIds));
	}

	/// <summary>
	/// The stylesheet re-bands striped rows by their position among data rows only, and only in a body that holds
	/// a detail row, so an expanded row does not shift the banding of the rows after it.
	/// </summary>
	/// <param name="declaration">A selector or declaration the stylesheet must contain.</param>
	[Theory]
	[InlineData(".table-striped > tbody:has(> tr.pdtablerow-detail) > tr:is(.pdtablerow, .pdtablerow-detail) > *")]
	[InlineData(".table-striped > tbody:has(> tr.pdtablerow-detail) > tr.pdtablerow:nth-child(odd of .pdtablerow) > *")]
	[InlineData("--bs-table-accent-bg: var(--bs-table-striped-bg);")]
	[InlineData("--bs-table-bg-type: var(--bs-table-striped-bg);")]
	[InlineData(".table-hover.table-striped > tbody:has(> tr.pdtablerow-detail) > tr.pdtablerow:hover > *")]
	[InlineData(".table-hover > tbody > tr.pdtablerow-detail:hover > *")]
	[InlineData(".table-striped > tbody > tr.pdtablerow:nth-child(odd of .pdtablerow) + tr.pdtablerow-detail > *")]
	[InlineData(".table > tbody > tr.pdtablerow:has(+ tr.pdtablerow-detail) > *")]
	public void Stylesheet_RebandsStripedRowsAroundDetailRows(string declaration)
		=> File.ReadAllText(FindStylesheet()).Should().Contain(declaration);

	private static string StripHandlerIds(string html)
		=> System.Text.RegularExpressions.Regex.Replace(html, "blazor:on[a-z]+=\"\\d+\"", "blazor:handler");

	private static string FindStylesheet()
	{
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PanoramicData.Blazor", "PDTable.razor.css")))
		{
			dir = dir.Parent;
		}

		return Path.Combine(dir!.FullName, "PanoramicData.Blazor", "PDTable.razor.css");
	}

	// Validation -----------------------------------------------------------------------------------------------

	/// <summary>A row detail template needs a key field to remember which rows are expanded.</summary>
	[Fact]
	public void Template_WithoutKeyField_Throws()
	{
		var render = () => Render<PDTable<RefreshRow>>(p => p
			.Add(x => x.DataProvider, _provider)
			.Add(x => x.ShowPager, false)
			.Add(x => x.RowDetailTemplate, DetailText)
			.Add(x => x.ChildContent, b => RefreshColumns.Name(b, sortable: false)));

		render.Should().Throw<PDTableException>();
	}

	/// <summary>Detail state is ignored for items without a key field (nothing throws).</summary>
	[Fact]
	public void IsRowDetailExpanded_WithoutKeyField_IsFalse()
	{
		var table = Render<PDTable<RefreshRow>>(p => p
			.Add(x => x.DataProvider, _provider)
			.Add(x => x.ShowPager, false)
			.Add(x => x.ChildContent, b => RefreshColumns.Name(b, sortable: false)));

		table.Instance.IsRowDetailExpanded(Row(1)).Should().BeFalse();
	}


	/// <summary>A detail component that remembers which item it was first created for.</summary>
	private sealed class DetailProbe : ComponentBase
	{
		/// <summary>Gets or sets the item shown.</summary>
		[Parameter] public RefreshRow Item { get; set; } = null!;

		/// <summary>Gets the key of the item this instance was created for.</summary>
		public int InitialItemId { get; private set; }

		/// <inheritdoc/>
		protected override void OnInitialized() => InitialItemId = Item.Id;
	}
}

using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Column filters on the file table of <see cref="PDFileExplorer"/>, and the sort and filters an application gives
/// for each folder.
/// </summary>
public partial class PDFileExplorerTests
{
	private static PDColumn<FileExplorerItem> TableColumn(IRenderedComponent<PDFileExplorer> cut, string id)
		=> Table(cut).Instance.Columns.Single(c => c.Id == id);

	// Applies a filter to a column the way the column's filter pop-up does
	private static async Task FilterColumnAsync(IRenderedComponent<PDFileExplorer> cut, string columnId, FilterTypes type, string value)
	{
		var column = TableColumn(cut, columnId);
		column.Filter.FilterType = type;
		column.Filter.Value = value;
		var filter = Table(cut).FindComponents<PDFilter>().Single(f => ReferenceEquals(f.Instance.Filter, column.Filter));
		await cut.InvokeAsync(() => filter.Instance.FilterChanged.InvokeAsync(column.Filter));
	}

	private static string FilterText(IRenderedComponent<PDFileExplorer> cut, string columnId, FilterTypes type, string value)
		=> new Filter(type, TableColumn(cut, columnId).Filter.Key, value).ToString();

	/// <summary>Without filters the table offers none, and is given the application's provider and the folder path as now.</summary>
	[Fact]
	public async Task FiltersOff_TheTableIsUnchanged()
	{
		var cut = RenderExplorer();

		await NavigateAsync(cut, "/Docs");

		Table(cut).FindComponents<PDFilter>().Should().BeEmpty();
		Table(cut).Instance.DataProvider.Should().BeSameAs(_provider);
		Table(cut).Instance.SearchText.Should().Be("/Docs");
		_provider.Requests.Last().Should().Be("/Docs");
	}

	/// <summary>With filters on, every data column offers a filter and the icon column does not.</summary>
	[Fact]
	public void FiltersOn_EveryDataColumnOffersAFilter()
	{
		var cut = RenderExplorer(p => p.Add(x => x.AllowTableFilters, true));

		Table(cut).Instance.Columns.Where(c => c.Filterable).Select(c => c.Id)
			.Should().Equal("Name", "Type", "Size", "Created", "Modified");
	}

	/// <summary>A filter shows only the matching items of the open folder, keeps the parent folder row, and is reported.</summary>
	[Fact]
	public async Task ApplyingAFilter_ShowsOnlyTheMatchingItems_AndKeepsTheParentRow()
	{
		var reported = new List<string>();
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.TableFiltersChanged, s => reported.Add(s)));
		await NavigateAsync(cut, "/Docs");

		await FilterColumnAsync(cut, "Name", FilterTypes.Equals, "a.docx");

		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "a.docx"));
		_provider.Requests.Last().Should().Be("/Docs");
		reported.Should().Equal(FilterText(cut, "Name", FilterTypes.Equals, "a.docx"));
		cut.Instance.TableFilterText.Should().Be(reported.Single());
	}

	/// <summary>Changing folder lists the new folder by its path and leaves the filters as they were, unreported.</summary>
	[Fact]
	public async Task ChangingFolder_ListsItByPath_AndLeavesTheFiltersAlone()
	{
		var reported = new List<string>();
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.TableFiltersChanged, s => reported.Add(s)));
		await NavigateAsync(cut, "/Docs");
		await FilterColumnAsync(cut, "Size", FilterTypes.GreaterThan, "1000");
		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "b.xlsx"));

		await NavigateAsync(cut, "/Media");

		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "pic.png"));
		_provider.Requests.Last().Should().Be("/Media");
		TableColumn(cut, "Size").Filter.Value.Should().Be("1000");
		TableColumn(cut, "Name").Filter.Value.Should().BeEmpty();
		reported.Should().ContainSingle();
	}

	/// <summary>The view an application gives for a folder sorts and filters it before it loads, with one fetch and no events.</summary>
	[Fact]
	public async Task FolderView_IsAppliedBeforeTheFolderLoads()
	{
		string? docsFilters = null;
		var sorts = new List<SortCriteria>();
		var reported = new List<string>();
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.TableSortChanged, s => sorts.Add(s))
			.Add(x => x.TableFiltersChanged, s => reported.Add(s))
			.Add(x => x.GetFolderTableView, path => path == "/Docs"
				? new FileExplorerTableView(new SortCriteria("Size", SortDirection.Descending), docsFilters)
				: null));
		docsFilters = FilterText(cut, "Size", FilterTypes.GreaterThan, "100");
		var requestsBefore = _provider.Requests.Count;

		await NavigateAsync(cut, "/Docs");

		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "b.xlsx", "a.docx"));
		_provider.Requests.Skip(requestsBefore).Count(r => r == "/Docs").Should().Be(1);
		cut.WaitForAssertion(() => TableColumn(cut, "Size").Filter.Value.Should().Be("100"));
		Table(cut).Find("th#Size").InnerHtml.Should().Contain("fa-sort-down");
		cut.Instance.TableFilterText.Should().Be(docsFilters);
		sorts.Should().BeEmpty();
		reported.Should().BeEmpty();
	}

	/// <summary>A folder with no view of its own opens with the starting sort and no filters.</summary>
	[Fact]
	public async Task FolderWithNoView_OpensWithTheStartingSortAndNoFilters()
	{
		string? docsFilters = null;
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.TableSortCriteria, new SortCriteria("Modified", SortDirection.Descending))
			.Add(x => x.GetFolderTableView, path => path == "/Docs"
				? new FileExplorerTableView(new SortCriteria("Size", SortDirection.Ascending), docsFilters)
				: null));
		docsFilters = FilterText(cut, "Name", FilterTypes.Equals, "a.docx");
		await NavigateAsync(cut, "/Docs");
		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "a.docx"));

		await NavigateAsync(cut, "/Media");

		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "pic.png"));
		(Table(cut).Instance.SortCriteria.Key, Table(cut).Instance.SortCriteria.Direction)
			.Should().Be(("Modified", SortDirection.Descending));
		cut.Instance.TableFilterText.Should().BeEmpty();
		cut.WaitForAssertion(() => TableColumn(cut, "Name").Filter.Value.Should().BeEmpty());
	}

	/// <summary>A view whose sort names no column falls back to the starting sort.</summary>
	[Fact]
	public async Task FolderView_WithAnUnknownSortColumn_UsesTheStartingSort()
	{
		var cut = RenderExplorer(p => p
			.Add(x => x.GetFolderTableView, _ => new FileExplorerTableView(new SortCriteria("Nope", SortDirection.Descending), null)));

		await NavigateAsync(cut, "/Docs");

		(Table(cut).Instance.SortCriteria.Key, Table(cut).Instance.SortCriteria.Direction)
			.Should().Be(("Name", SortDirection.Ascending));
		RowNames(cut).Should().Equal("..", "Sub", "a.docx", "b.xlsx");
	}

	/// <summary>Without filters, a folder's view still sets its sort, and its filters are ignored.</summary>
	[Fact]
	public async Task FolderView_WithFiltersOff_SetsOnlyTheSort()
	{
		var cut = RenderExplorer(p => p
			.Add(x => x.GetFolderTableView, _ => new FileExplorerTableView(new SortCriteria("Size", SortDirection.Descending), "name:a.docx")));

		await NavigateAsync(cut, "/Docs");

		RowNames(cut).Should().Equal("..", "Sub", "b.xlsx", "a.docx");
		cut.Instance.TableFilterText.Should().BeEmpty();
		_provider.Requests.Last().Should().Be("/Docs");
	}

	/// <summary>Clearing the filters shows every item again and reports that there are none.</summary>
	[Fact]
	public async Task ClearTableFilters_ShowsEveryItem_AndReportsNoFilters()
	{
		var reported = new List<string>();
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.TableFiltersChanged, s => reported.Add(s)));
		await NavigateAsync(cut, "/Docs");
		await FilterColumnAsync(cut, "Name", FilterTypes.Equals, "a.docx");
		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "a.docx"));

		await cut.InvokeAsync(() => cut.Instance.ClearTableFiltersAsync());

		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "Sub", "a.docx", "b.xlsx"));
		reported.Last().Should().BeEmpty();
		cut.Instance.TableFilterText.Should().BeEmpty();
		cut.WaitForAssertion(() => TableColumn(cut, "Name").Filter.Value.Should().BeEmpty());
	}

	/// <summary>With no filters set, clearing them does nothing and reports nothing.</summary>
	[Fact]
	public async Task ClearTableFilters_WithNoFilters_DoesNothing()
	{
		var reported = new List<string>();
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.TableFiltersChanged, s => reported.Add(s)));
		await NavigateAsync(cut, "/Docs");
		var requestsBefore = _provider.Requests.Count;

		await cut.InvokeAsync(() => cut.Instance.ClearTableFiltersAsync());

		reported.Should().BeEmpty();
		_provider.Requests.Should().HaveCount(requestsBefore);
	}

	/// <summary>A failing view callback is reported, and the folder still opens, with the starting sort and no filters.</summary>
	[Fact]
	public async Task FolderView_ThatThrows_IsReported_AndTheFolderOpensWithTheDefaults()
	{
		var failure = new InvalidOperationException("view failed");
		var cut = RenderExplorer(p => p
			.Add(x => x.AllowTableFilters, true)
			.Add(x => x.GetFolderTableView, path => path == "/Docs" ? throw failure : null));

		await NavigateAsync(cut, "/Docs");

		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("..", "Sub", "a.docx", "b.xlsx"));
		_exceptions.Should().Contain(failure);
		Table(cut).Instance.SortCriteria.Key.Should().Be("Name");
		cut.Instance.TableFilterText.Should().BeEmpty();
	}

	/// <summary>When the folder cannot be read for a filter's values, the failure is reported and no values are offered.</summary>
	[Fact]
	public async Task FilterValues_WhenTheFolderCannotBeRead_AreEmpty_AndTheFailureIsReported()
	{
		var cut = RenderExplorer(p => p.Add(x => x.AllowTableFilters, true));
		await NavigateAsync(cut, "/Docs");
		var failure = new InvalidOperationException("folder unreadable");
		_provider.BeforeAnswer = _ => throw failure;
		var name = TableColumn(cut, "Name");
		var filter = Table(cut).FindComponents<PDFilter>().Single(f => ReferenceEquals(f.Instance.Filter, name.Filter));

		var values = await cut.InvokeAsync(() => filter.Instance.FetchValuesAsync!(new Filter()));

		values.Should().BeEmpty();
		_exceptions.Should().Contain(failure);
	}

	/// <summary>The Size filter lists sizes as the column shows them.</summary>
	[Fact]
	public async Task SizeFilterValues_ReadAsTheColumnShowsThem()
	{
		var cut = RenderExplorer(p => p.Add(x => x.AllowTableFilters, true));
		await NavigateAsync(cut, "/Docs");
		var size = TableColumn(cut, "Size");
		var filter = Table(cut).FindComponents<PDFilter>().Single(f => ReferenceEquals(f.Instance.Filter, size.Filter));
		var shownInTheColumn = Table(cut).FindAll("td span[title$=' bytes']")
			.Select(s => s.TextContent.Trim())
			.Where(t => t.Length > 0);

		var values = await cut.InvokeAsync(() => filter.Instance.FetchValuesAsync!(new Filter()));

		values.Select(filter.Instance.FilterValueDisplayFunc!).Should().BeEquivalentTo(shownInTheColumn);
	}

	/// <summary>The Type filter lists file types as the column shows them.</summary>
	[Fact]
	public async Task TypeFilterValues_ReadAsTheColumnShowsThem()
	{
		var cut = RenderExplorer(p => p.Add(x => x.AllowTableFilters, true));
		await NavigateAsync(cut, "/Docs");
		var type = TableColumn(cut, "Type");
		var filter = Table(cut).FindComponents<PDFilter>().Single(f => ReferenceEquals(f.Instance.Filter, type.Filter));

		var values = await cut.InvokeAsync(() => filter.Instance.FetchValuesAsync!(new Filter()));

		values.Select(filter.Instance.FilterValueDisplayFunc!).Should().BeEquivalentTo("DOCX File", "XLSX File");
		Table(cut).Markup.Should().Contain("DOCX File").And.Contain("XLSX File");
	}

	/// <summary>A filter's suggested values come from the open folder's items only.</summary>
	[Fact]
	public async Task FilterValues_ComeFromTheOpenFolderOnly()
	{
		var cut = RenderExplorer(p => p.Add(x => x.AllowTableFilters, true));
		await NavigateAsync(cut, "/Docs");
		var name = TableColumn(cut, "Name");
		var filter = Table(cut).FindComponents<PDFilter>().Single(f => ReferenceEquals(f.Instance.Filter, name.Filter));

		var values = await cut.InvokeAsync(() => filter.Instance.FetchValuesAsync!(new Filter()));

		values.Should().BeEquivalentTo("Sub", "a.docx", "b.xlsx");
	}
}

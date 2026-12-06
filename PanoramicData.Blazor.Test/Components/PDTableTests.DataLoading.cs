using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Data loading, sorting and paging tests for <see cref="PDTable{TItem}"/>.
/// </summary>
public partial class PDTableTests
{
	/// <summary>BeforeFetch, AfterFetch, Ready and ItemsLoaded are all called around the first load.</summary>
	[Fact]
	public void The_first_load_raises_its_callbacks_and_lets_items_be_modified()
	{
		var events = new List<string>();
		var table = RenderTable(p => p
			.Add(x => x.BeforeFetch, () => events.Add("before"))
			.Add(x => x.AfterFetch, () => events.Add("after"))
			.Add(x => x.Ready, () => events.Add("ready"))
			.Add(x => x.ItemsLoaded, items => items.RemoveAt(0)));

		events.Should().Equal("before", "after", "ready");
		table.Instance.ItemsToDisplay.Select(i => i.Name).Should().Equal("Beta", "Gamma");
		table.Instance.IsBusy.Should().BeFalse();
		table.Instance.IsCancelled.Should().BeFalse();
	}

	/// <summary>With AutoLoad off nothing is fetched until a refresh is asked for.</summary>
	[Fact]
	public async Task AutoLoad_off_waits_for_a_refresh()
	{
		var ready = 0;
		var table = RenderTable(p => p
			.Add(x => x.AutoLoad, false)
			.Add(x => x.Ready, () => ready++), waitForRows: false);

		ready.Should().Be(1);
		_provider.Requests.Should().BeEmpty();

		await table.InvokeAsync(table.Instance.RefreshAsync);
		table.Instance.ItemsToDisplay.Should().HaveCount(3);
	}

	/// <summary>A provider failure is passed to the exception handler rather than thrown.</summary>
	[Fact]
	public void A_provider_failure_reaches_the_exception_handler()
	{
		_provider.FailWith(new InvalidOperationException("boom"));
		Exception? caught = null;
		RenderTable(p => p.Add(x => x.ExceptionHandler, ex => caught = ex), waitForRows: false);

		caught.Should().BeOfType<InvalidOperationException>().Which.Message.Should().Be("boom");
	}

	/// <summary>A table with no data provider reports the problem through the exception handler.</summary>
	[Fact]
	public void A_missing_data_provider_reaches_the_exception_handler()
	{
		var caught = new List<Exception>();
		Render<PDTable<Item>>(parameters => parameters
			.Add(p => p.ExceptionHandler, ex => caught.Add(ex)));

		caught.Should().NotBeEmpty();
	}

	/// <summary>HandleExceptionAsync logs and forwards an exception to the handler.</summary>
	[Fact]
	public async Task HandleExceptionAsync_forwards_to_the_handler()
	{
		Exception? caught = null;
		var table = RenderTable(p => p.Add(x => x.ExceptionHandler, ex => caught = ex));
		var error = new InvalidOperationException("forwarded");

		await table.InvokeAsync(() => table.Instance.HandleExceptionAsync(error));

		caught.Should().BeSameAs(error);
	}

	/// <summary>The search text parameter is passed to the provider.</summary>
	[Fact]
	public void SearchText_is_sent_to_the_provider()
	{
		RenderTable(p => p.Add(x => x.SearchText, "Be"));

		_provider.Requests.Last().SearchText.Should().Be("Be");
	}

	/// <summary>Enable, Disable, SetEnabled and SetStateHasChanged update the rendered state.</summary>
	[Fact]
	public async Task Enable_and_disable_update_the_markup()
	{
		var table = RenderTable();

		await table.InvokeAsync(table.Instance.Disable);
		table.Find("div.pdtable").ClassList.Should().Contain("disabled");
		await table.InvokeAsync(table.Instance.Enable);
		table.Find("div.pdtable").ClassList.Should().NotContain("disabled");
		await table.InvokeAsync(() => table.Instance.SetEnabled(false));
		await table.InvokeAsync(table.Instance.SetStateHasChanged);
		table.Find("div.pdtable").ClassList.Should().Contain("disabled");
	}

	/// <summary>CancelAsync cancels a fetch in progress, which the provider sees through its token.</summary>
	[Fact]
	public async Task CancelAsync_cancels_the_fetch_in_progress()
	{
		var table = RenderTable();
		var gate = _provider.HoldFetches();

		var refresh = table.InvokeAsync(table.Instance.RefreshAsync);
		table.WaitForAssertion(() => table.Instance.IsBusy.Should().BeTrue());
		await table.InvokeAsync(table.Instance.CancelAsync);
		table.Instance.IsCancelled.Should().BeTrue();

		gate.SetResult();
		await refresh;
		_provider.LastToken.IsCancellationRequested.Should().BeTrue();
		table.Instance.IsBusy.Should().BeFalse();
	}

	/// <summary>CancelAsync with nothing in progress does nothing.</summary>
	[Fact]
	public async Task CancelAsync_when_idle_does_nothing()
	{
		var table = RenderTable();

		await table.InvokeAsync(table.Instance.CancelAsync);

		table.Instance.IsCancelled.Should().BeFalse();
	}

	/// <summary>Changing the page on the page criteria refetches that page and raises PageChanged.</summary>
	[Fact]
	public async Task Changing_the_page_refetches_and_raises_PageChanged()
	{
		var criteria = new PageCriteria(1, 2);
		var pages = new List<uint>();
		var table = RenderTable(p => p
			.Add(x => x.PageCriteria, criteria)
			.Add(x => x.PageChanged, c => pages.Add(c.Page)));
		criteria.TotalCount.Should().Be(3);
		Names(table).Should().Equal("Alpha", "Beta");

		await table.InvokeAsync(() => criteria.Page = 2);

		table.WaitForAssertion(() => Names(table).Should().Equal("Gamma"));
		pages.Should().Equal(2u);
	}

	/// <summary>A PageChanged handler that fails is passed to ExceptionHandler, rather than ending the circuit.</summary>
	[Fact]
	public async Task A_failing_PageChanged_handler_is_passed_to_ExceptionHandler()
	{
		static void FailToChangePage() => throw new InvalidOperationException("Paging failed");
		var criteria = new PageCriteria(1, 2);
		var failures = new List<Exception>();
		var table = RenderTable(p => p
			.Add(x => x.PageCriteria, criteria)
			.Add(x => x.PageChanged, _ => FailToChangePage())
			.Add(x => x.ExceptionHandler, failures.Add));

		await table.InvokeAsync(() => criteria.Page = 2);

		table.WaitForAssertion(() => failures.Should().ContainSingle().Which.Message.Should().Be("Paging failed"));
	}

	/// <summary>Changing the page size refetches and raises PageSizeChanged.</summary>
	[Fact]
	public async Task Changing_the_page_size_refetches_and_raises_PageSizeChanged()
	{
		var criteria = new PageCriteria(1, 2);
		var sizes = new List<uint>();
		var table = RenderTable(p => p
			.Add(x => x.PageCriteria, criteria)
			.Add(x => x.PageSizeChanged, c => sizes.Add(c.PageSize)));

		await table.InvokeAsync(() => criteria.PageSize = 10);

		table.WaitForAssertion(() => Names(table).Should().HaveCount(3));
		sizes.Should().Equal(10u);
	}

	/// <summary>After disposal the table no longer follows its page criteria.</summary>
	[Fact]
	public async Task Disposal_unsubscribes_from_the_page_criteria()
	{
		var criteria = new PageCriteria(1, 2);
		var table = RenderTable(p => p.Add(x => x.PageCriteria, criteria));
		var requests = _provider.Requests.Count;

		await table.Instance.DisposeAsync();
		criteria.Page = 2;

		_provider.Requests.Should().HaveCount(requests);
	}

	/// <summary>A table given a different DataProvider instance shows that provider's rows (#147).</summary>
	[Fact]
	public void A_different_DataProvider_reloads_the_table()
	{
		var table = RenderTable();
		var other = OtherProvider();

		table.Render(p => p.Add(x => x.DataProvider, other));

		table.WaitForAssertion(() => Names(table).Should().Equal("Delta", "Epsilon", "Zeta", "Eta"));
		other.Requests.Should().ContainSingle();
	}

	/// <summary>Passing the same DataProvider instance again does not refetch.</summary>
	[Fact]
	public void The_same_DataProvider_again_does_not_refetch()
	{
		var table = RenderTable();
		var requests = _provider.Requests.Count;

		table.Render(p => p.Add(x => x.DataProvider, _provider));

		_provider.Requests.Should().HaveCount(requests);
	}

	/// <summary>
	/// A different DataProvider goes back to the first page with a single fetch, and raises PageChanged once (#147).
	/// </summary>
	[Fact]
	public async Task A_different_DataProvider_goes_back_to_the_first_page_with_one_fetch()
	{
		var criteria = new PageCriteria(1, 2);
		var pages = new List<uint>();
		var table = RenderTable(p => p
			.Add(x => x.PageCriteria, criteria)
			.Add(x => x.PageChanged, c => pages.Add(c.Page)));
		await table.InvokeAsync(() => criteria.Page = 2);
		table.WaitForAssertion(() => Names(table).Should().Equal("Gamma"));
		var other = OtherProvider();

		table.Render(p => p.Add(x => x.DataProvider, other));

		table.WaitForAssertion(() => Names(table).Should().Equal("Delta", "Epsilon"));
		criteria.Page.Should().Be(1u);
		other.Requests.Should().ContainSingle().Which.Skip.Should().Be(0);
		pages.Should().Equal(2u, 1u);
	}

	/// <summary>
	/// A different DataProvider clears the selection and the expanded row details, even when the table retains its
	/// selection, because their keys belong to the other provider's rows (#147).
	/// </summary>
	[Fact]
	public async Task A_different_DataProvider_clears_the_selection_and_row_details()
	{
		RenderFragment<Item> detail = item => builder => builder.AddContent(0, item.Name);
		var selectionChanges = 0;
		var table = RenderTable(p => p
			.Add(x => x.SelectionMode, TableSelectionMode.Single)
			.Add(x => x.RetainSelectionOnPage, true)
			.Add(x => x.RetainSelectionOnRefresh, true)
			.Add(x => x.RowDetailTemplate, detail)
			.Add(x => x.SelectionChanged, () => selectionChanges++));
		await table.InvokeAsync(() => table.Instance.SelectItemAsync("1"));
		await table.InvokeAsync(() => table.Instance.ExpandRowDetail(table.Instance.ItemsToDisplay[0]));
		selectionChanges = 0;

		table.Render(p => p.Add(x => x.DataProvider, OtherProvider()));

		table.WaitForAssertion(() => Names(table).Should().Equal("Delta", "Epsilon", "Zeta", "Eta"));
		table.Instance.Selection.Should().BeEmpty();
		selectionChanges.Should().Be(1);
		table.Instance.ItemsToDisplay.Should().OnlyContain(i => !table.Instance.IsRowDetailExpanded(i));
	}

	/// <summary>A table that has not loaded yet does not load for a new DataProvider; a refresh then uses it.</summary>
	[Fact]
	public async Task A_table_that_has_not_loaded_does_not_load_for_a_new_DataProvider()
	{
		var table = RenderTable(p => p.Add(x => x.AutoLoad, false), waitForRows: false);
		var other = OtherProvider();

		table.Render(p => p.Add(x => x.DataProvider, other));

		other.Requests.Should().BeEmpty();
		await table.InvokeAsync(table.Instance.RefreshAsync);
		Names(table).Should().Equal("Delta", "Epsilon", "Zeta", "Eta");
		_provider.Requests.Should().BeEmpty();
	}

	/// <summary>A second provider whose rows reuse the default provider's keys.</summary>
	private static ItemProvider OtherProvider()
	{
		var provider = new ItemProvider();
		provider.Items.Clear();
		provider.Items.AddRange(
		[
			new() { Id = 1, Name = "Delta", Score = 40 },
			new() { Id = 2, Name = "Epsilon", Score = 50 },
			new() { Id = 3, Name = "Zeta", Score = 60 },
			new() { Id = 4, Name = "Eta", Score = 70 }
		]);
		return provider;
	}
}

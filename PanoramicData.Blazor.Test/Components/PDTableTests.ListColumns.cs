using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Services;
using System.Linq.Expressions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests of <see cref="PDTable{TItem}"/> columns bound to a list, and of sorting a column by another field (#402).
/// </summary>
public partial class PDTableTests
{
	private static Col TagsColumn()
		=> new("col-tags", x => x.Tags) { Extra = { [nameof(PDColumn<Item>.Filterable)] = true, [nameof(PDColumn<Item>.FilterKey)] = "tags" } };

	/// <summary>
	/// Verifies that a list column's filter values are its elements, each once, rather than each row's combination of
	/// them, whether the provider supports filtering or is queried directly.
	/// </summary>
	[Fact]
	public async Task Filter_values_of_a_list_column_are_its_elements()
	{
		var table = RenderTable(columns: [TagsColumn()]);
		var plain = Render<PDTable<Item>>(parameters => parameters
			.Add(p => p.DataProvider, new ListDataProviderService<Item>(_provider.Items))
			.Add(p => p.ChildContent, Columns([TagsColumn()])));
		plain.WaitForAssertion(() => plain.FindComponents<PDFilter>().Should().ContainSingle());

		var fromProvider = await table.InvokeAsync(() => table.FindComponent<PDFilter>().Instance.FetchValuesAsync!(new Filter()));
		var fromPlain = await plain.InvokeAsync(() => plain.FindComponent<PDFilter>().Instance.FetchValuesAsync!(new Filter()));

		fromProvider.Should().Equal("Demo", "Production");
		fromPlain.Should().Equal("Demo", "Production");
	}

	/// <summary>
	/// Verifies that when a filter provider returns each row's list as one value, the filter still offers each element
	/// once.
	/// </summary>
	[Fact]
	public async Task Filter_values_returned_as_lists_are_offered_per_element()
	{
		var table = Render<PDTable<Item>>(parameters => parameters
			.Add(p => p.DataProvider, new ListValuesProvider(_provider))
			.Add(p => p.ChildContent, Columns([TagsColumn()])));
		table.WaitForAssertion(() => table.FindComponents<PDFilter>().Should().ContainSingle());

		var values = await table.InvokeAsync(() => table.FindComponent<PDFilter>().Instance.FetchValuesAsync!(new Filter()));

		values.Should().Equal("Demo", "Production");
	}

	/// <summary>
	/// Verifies that the table's data provider is told the list column's filter type, so the filter offers the list
	/// operators.
	/// </summary>
	[Fact]
	public void A_list_column_filters_as_a_list()
		=> RenderTable(columns: [TagsColumn()]).FindComponent<PDFilter>().Instance.DataType.Should().Be(FilterDataTypes.List);

	/// <summary>
	/// Verifies that a column with a SortField sorts by that field rather than the one it shows, both for the rows and
	/// for the request its filter values are fetched with.
	/// </summary>
	[Fact]
	public async Task A_column_with_a_SortField_sorts_by_it()
	{
		Expression<Func<Item, object>> byScore = x => x.Score;
		var column = TagsColumn();
		column.Extra[nameof(PDColumn<Item>.SortField)] = byScore;
		var table = RenderTable(columns: [column]);

		await table.InvokeAsync(() => table.Find("th#col-tags span.pd-sort").ClickAsync(new MouseEventArgs()));

		_provider.Requests[^1].SortFieldExpression.Should().BeSameAs(byScore);
		table.WaitForAssertion(() => Names(table).Should().Equal("Gamma", "Beta", "Alpha"));

		await table.InvokeAsync(() => table.FindComponent<PDFilter>().Instance.FetchValuesAsync!(new Filter()));

		_provider.Requests[^1].SortFieldExpression.Should().BeSameAs(byScore);
	}

	/// <summary>A filter provider that returns each row's tags as a single value, as some providers do.</summary>
	private sealed class ListValuesProvider(ItemProvider inner) : IDataProviderService<Item>, IFilterProviderService<Item>
	{
		public IDictionary<string, string> KeyPropertyMappings => inner.KeyPropertyMappings;

		public Task<DataResponse<Item>> GetDataAsync(DataRequest<Item> request, CancellationToken cancellationToken)
			=> inner.GetDataAsync(request, cancellationToken);

		public Task<object[]> GetDistinctValuesAsync(DataRequest<Item> request, Expression<Func<Item, object>> field)
		{
			ArgumentNullException.ThrowIfNull(request);
			var fn = field.Compile();
			return Task.FromResult<object[]>([.. inner.Items.Select(fn)]);
		}

		public Task<OperationResponse> CreateAsync(Item item, CancellationToken cancellationToken)
			=> inner.CreateAsync(item, cancellationToken);

		public Task<OperationResponse> DeleteAsync(Item item, CancellationToken cancellationToken)
			=> inner.DeleteAsync(item, cancellationToken);

		public Task<OperationResponse> UpdateAsync(Item item, IDictionary<string, object?> delta, CancellationToken cancellationToken)
			=> inner.UpdateAsync(item, delta, cancellationToken);
	}
}

using AwesomeAssertions;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;
using System.Linq.Expressions;

namespace PanoramicData.Blazor.Test.Extensions;

/// <summary>
/// Tests that filters on a list property match its elements, in both the queryable extensions and
/// <see cref="DataProviderBase{T}"/>'s predicates (#402).
/// </summary>
public class ListFilterTests
{
	private static readonly Tagged[] _items =
	[
		new() { Id = 1, Tags = ["Demo", "Production"], Codes = ["A1"], Scores = [10, 20] },
		new() { Id = 2, Tags = ["Production"], Codes = ["B2"], Scores = [30] },
		new() { Id = 3, Tags = [], Codes = [], Scores = [] },
		new() { Id = 4, Tags = null, Codes = null, Scores = null },
		new() { Id = 5, Tags = ["Build server"], Codes = ["A1", "B2"], Scores = [20] }
	];

	private readonly TaggedProvider _provider = new();

	private static string Queried(Filter filter)
		=> string.Join(",", _items.AsQueryable().ApplyFilter(filter).Select(i => i.Id));

	private string Predicated(Filter filter)
		=> string.Join(",", _items.AsQueryable().Where(_provider.ApplyFilter((Expression<Func<Tagged, bool>>?)null, filter)).Select(i => i.Id));

	/// <summary>
	/// Verifies that each operator offered for a list matches on the list's elements, an empty or missing list
	/// counting as having none of them, in both the queryable extensions and the provider's predicates.
	/// </summary>
	/// <param name="filterType">The operator.</param>
	/// <param name="key">The filter key, naming the list property.</param>
	/// <param name="value">The filter value.</param>
	/// <param name="expected">The ids of the matching items, in order.</param>
	[Theory]
	[InlineData(FilterTypes.Equals, "tags", "Demo", "1")]
	[InlineData(FilterTypes.DoesNotEqual, "tags", "Demo", "2,3,4,5")]
	[InlineData(FilterTypes.In, "tags", "Demo|Build server", "1,5")]
	[InlineData(FilterTypes.In, "tags", "Staging|Production", "1,2")]
	[InlineData(FilterTypes.NotIn, "tags", "Demo|Build server", "2,3,4")]
	[InlineData(FilterTypes.IsEmpty, "tags", "", "3,4")]
	[InlineData(FilterTypes.IsNotEmpty, "tags", "", "1,2,5")]
	[InlineData(FilterTypes.Equals, "codes", "B2", "2,5")]
	[InlineData(FilterTypes.NotIn, "codes", "A1", "2,3,4")]
	[InlineData(FilterTypes.Equals, "scores", "20", "1,5")]
	[InlineData(FilterTypes.In, "scores", "30|10", "1,2")]
	public void A_list_filter_matches_on_the_elements(FilterTypes filterType, string key, string value, string expected)
	{
		Queried(new Filter(filterType, key, value)).Should().Be(expected);
		Predicated(new Filter(filterType, key, value)).Should().Be(expected);
	}

	/// <summary>
	/// Verifies that a list property's distinct values are its elements, each once, in order, rather than the lists
	/// themselves (#402).
	/// </summary>
	[Fact]
	public async Task The_distinct_values_of_a_list_are_its_elements()
	{
		(await _provider.GetDistinctValuesAsync(new DataRequest<Tagged>(), x => x.Tags!))
			.Should().Equal("Build server", "Demo", "Production");
		(await _provider.GetDistinctValuesAsync(new DataRequest<Tagged>(), x => x.Scores!))
			.Should().Equal(10, 20, 30);
	}

	private sealed class Tagged
	{
		public int Id { get; set; }

		public List<string>? Tags { get; set; }

		public string[]? Codes { get; set; }

		public IEnumerable<int>? Scores { get; set; }
	}

	private sealed class TaggedProvider : DataProviderBase<Tagged>
	{
		public override Task<DataResponse<Tagged>> GetDataAsync(DataRequest<Tagged> request, CancellationToken cancellationToken)
		{
			ArgumentNullException.ThrowIfNull(request);
			cancellationToken.ThrowIfCancellationRequested();
			return Task.FromResult(new DataResponse<Tagged>([.. _items], _items.Length));
		}
	}
}

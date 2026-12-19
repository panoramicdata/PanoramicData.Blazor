using System.Runtime.CompilerServices;

namespace PanoramicData.Blazor.Helpers;

/// <summary>
/// The sort chosen for each result set <see cref="PDStudioResultGrid"/> shows, so each keeps its own: a grid shown
/// another result, and then this one again, shows it as it was left, and a new result shows in its own order.
/// </summary>
/// <remarks>
/// Held weakly, so a sort lasts exactly as long as its result set. <see cref="PDStudioResults"/> gives its grid one of
/// these, as it stays while the grid goes for a document with no result; a grid used on its own keeps its own.
/// </remarks>
internal sealed class StudioResultSorts
{
	private readonly ConditionalWeakTable<PDStudioResultSet, StudioResultSort> _sorts = [];

	/// <summary>Returns the sort chosen for a result set, or null while it is in its own order.</summary>
	/// <param name="resultSet">The result set shown.</param>
	public StudioResultSort? Of(PDStudioResultSet resultSet) => _sorts.TryGetValue(resultSet, out var sort) ? sort : null;

	/// <summary>Keeps the sort chosen for a result set; null returns it to its own order.</summary>
	/// <param name="resultSet">The result set shown.</param>
	/// <param name="sort">The sort chosen, or null for none.</param>
	public void Set(PDStudioResultSet resultSet, StudioResultSort? sort)
	{
		if (sort is null)
		{
			_sorts.Remove(resultSet);
			return;
		}

		_sorts.AddOrUpdate(resultSet, sort);
	}
}

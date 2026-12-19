namespace PanoramicData.Blazor.Helpers;

/// <summary>
/// How <see cref="PDStudioResultGrid"/> sorts one result set's rows: by a column, given by its index, and in which direction.
/// </summary>
/// <param name="Column">The index of the column sorted by.</param>
/// <param name="Descending">Whether the largest values come first.</param>
internal sealed record StudioResultSort(int Column, bool Descending);

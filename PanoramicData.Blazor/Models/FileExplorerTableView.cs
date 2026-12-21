namespace PanoramicData.Blazor.Models;

/// <summary>
/// How a <see cref="PDFileExplorer"/> shows a folder in its file table: the sort and the column filters.
/// </summary>
/// <param name="Sort">The column and direction to sort by, or null for the explorer's starting sort.</param>
/// <param name="FilterText">The column filters, as the table writes them, or null or empty for none.</param>
public sealed record FileExplorerTableView(SortCriteria? Sort, string? FilterText);

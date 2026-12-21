namespace PanoramicData.Blazor.Services;

/// <summary>
/// Lists a file explorer's current folder from the application's data provider, then applies the file table's column
/// filters to that folder's items, so the folder path and the filters never share a request's search text.
/// </summary>
/// <param name="folderProvider">The application's data provider, which reads a request's search text as a folder path.</param>
/// <param name="getFolderPath">Gets the path of the folder to list.</param>
internal sealed class FileExplorerFilteringDataProvider(
	IDataProviderService<FileExplorerItem> folderProvider,
	Func<string> getFolderPath) : DataProviderBase<FileExplorerItem>
{
	/// <summary>
	/// Gets the application's data provider that the folder is listed from.
	/// </summary>
	public IDataProviderService<FileExplorerItem> FolderProvider { get; } = folderProvider;

	public override Task<OperationResponse> CreateAsync(FileExplorerItem item, CancellationToken cancellationToken)
		=> FolderProvider.CreateAsync(item, cancellationToken);

	public override Task<OperationResponse> DeleteAsync(FileExplorerItem item, CancellationToken cancellationToken)
		=> FolderProvider.DeleteAsync(item, cancellationToken);

	public override Task<OperationResponse> UpdateAsync(FileExplorerItem item, IDictionary<string, object?> delta, CancellationToken cancellationToken)
		=> FolderProvider.UpdateAsync(item, delta, cancellationToken);

	/// <summary>
	/// Lists the current folder, keeping the request's sort, then applies the column filters held in the request's
	/// search text, and its paging.
	/// </summary>
	public override async Task<DataResponse<FileExplorerItem>> GetDataAsync(DataRequest<FileExplorerItem> request, CancellationToken cancellationToken)
	{
		var folderRequest = new DataRequest<FileExplorerItem>
		{
			ForceUpdate = request.ForceUpdate,
			ResponseFilter = request.ResponseFilter,
			SearchText = getFolderPath(),
			SortDirection = request.SortDirection,
			SortFieldExpression = request.SortFieldExpression
		};

		var response = await FolderProvider.GetDataAsync(folderRequest, cancellationToken).ConfigureAwait(false);
		var filtered = ApplyColumnFilters(response.Items.AsQueryable(), request.SearchText).ToList();

		IEnumerable<FileExplorerItem> page = filtered;
		if (request.Skip is int skip)
		{
			page = page.Skip(skip);
		}

		if (request.Take is int take)
		{
			page = page.Take(take);
		}

		return new DataResponse<FileExplorerItem>([.. page], filtered.Count);
	}

	/// <summary>
	/// Returns the distinct values of a field across the filtered folder. Folders have no size, so the Size filter
	/// offers the sizes of files only.
	/// </summary>
	public override async Task<object[]> GetDistinctValuesAsync(DataRequest<FileExplorerItem> request, Expression<Func<FileExplorerItem, object>> field)
	{
		if (field.GetPropertyName() != nameof(FileExplorerItem.FileSize))
		{
			return await base.GetDistinctValuesAsync(request, field).ConfigureAwait(false);
		}

		var response = await GetDataAsync(request, CancellationToken.None).ConfigureAwait(false);
		return [.. response.Items
			.Where(x => x.EntryType == FileExplorerItemType.File)
			.Select(x => x.FileSize)
			.Distinct()
			.Order()
			.Cast<object>()];
	}

	private IQueryable<FileExplorerItem> ApplyColumnFilters(IQueryable<FileExplorerItem> items, string? filterText)
		=> string.IsNullOrWhiteSpace(filterText)
			? items
			: ApplyFilters(items, Filter.ParseMany(filterText, KeyPropertyMappings));
}

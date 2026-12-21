using System.IO;

namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDFileExplorerPage
{
	private string? _deepLinkPath;
	private readonly string[] _virtualFolders = ["/Library", "/Users"];
	private static readonly TestFileSystemDataProvider _testFileSystemDataProvider = new();
	private readonly TestFileSystemDataProvider _dataProvider = _testFileSystemDataProvider;
	private IPreviewProvider? _previewProvider;

	// Read-only indicator demo state
	private enum ReadOnlyMode { Text, IconLock, IconEye, IconBan }
	private ReadOnlyMode _readOnlyMode = ReadOnlyMode.IconLock;
	private string _readOnlyPostfix = "(ro)";
	private string? _readOnlyIconClass = "fa fa-solid fa-lock text-warning";
	protected bool ShowBadge { get; set; } = true;
	protected ReadOnlyIndicatorPosition IndicatorPosition { get; set; } = ReadOnlyIndicatorPosition.Before;

	// Right-click demo state: unticked, the table follows RightClickSelectsItem, as by default
	protected bool TableSelectsRow { get; set; }
	protected bool TreeMarksMenuTarget { get; set; }
	private bool? TableRightClickSelectsRowValue => TableSelectsRow ? true : null;
	private string? _treeMenuResult;

	// Shows which folder the tree's menu acted on, as a host's own item would find it
	private void OnTreeContextMenuClick(MenuItemEventArgs args)
		=> _treeMenuResult = $"Tree menu: {args.MenuItem.Text} on {(args.Context as FileExplorerItem)?.Path}";

	// Menus and double-click demo state: ticked, so the demo's own separator shows only where it separates
	protected bool TidySeparators { get; set; } = true;
	private string? _fileResult;

	// A host could open the file in a new browser tab when Ctrl, or Cmd on a Mac, was held
	private void OnFileDoubleClick(TableRowMouseEventArgs<FileExplorerItem> args)
		=> _fileResult = args.MouseArgs.CtrlKey || args.MouseArgs.MetaKey
			? $"Double-clicked {args.Item.Path} with Ctrl or Cmd: a host could open it in a new tab"
			: $"Double-clicked {args.Item.Path}";

	// Column filters demo state: each folder's sort and filters, kept as an application would keep them
	private readonly Dictionary<string, FileExplorerTableView> _folderViews = [];
	protected bool TableFiltersOn { get; set; }
	private string? _filtersResult;

	private Func<string, FileExplorerTableView?>? FolderTableView => TableFiltersOn ? GetFolderTableView : null;

	private FileExplorerTableView? GetFolderTableView(string folderPath) => _folderViews.GetValueOrDefault(folderPath);

	private void OnTableSortChanged(SortCriteria sort)
		=> UpdateFolderView(view => view with { Sort = sort });

	private void OnTableFiltersChanged(string filterText)
	{
		UpdateFolderView(view => view with { FilterText = filterText });
		_filtersResult = filterText.Length == 0 ? "No filters" : $"Filters: {filterText}";
	}

	private void UpdateFolderView(Func<FileExplorerTableView, FileExplorerTableView> change)
	{
		if (FileExplorer?.FolderPath is { Length: > 0 } folderPath)
		{
			_folderViews[folderPath] = change(_folderViews.GetValueOrDefault(folderPath) ?? new FileExplorerTableView(null, null));
		}
	}

	private Task ClearTableFiltersAsync() => FileExplorer?.ClearTableFiltersAsync() ?? Task.CompletedTask;

	protected PDFileExplorer? FileExplorer { get; set; }

	/// <summary>
	/// Injected javascript interop object.
	/// </summary>
	[Inject] public IJSRuntime JSRuntime { get; set; } = null!;

	/// <summary>
	/// Injected navigation manager.
	/// </summary>
	[Inject] protected NavigationManager NavigationManager { get; set; } = null!;

	[CascadingParameter] protected EventManager? EventManager { get; set; }

	private void SetReadOnlyMode(ReadOnlyMode mode)
	{
		_readOnlyMode = mode;
		_readOnlyPostfix = "(ro)";
		_readOnlyIconClass = mode switch
		{
			ReadOnlyMode.IconLock => "fa fa-solid fa-lock text-warning",
			ReadOnlyMode.IconEye => "fa fa-solid fa-eye",
			ReadOnlyMode.IconBan => "fa fa-solid fa-ban text-danger",
			_ => null
		};
	}

	private string GetDownloadUrl(FileExplorerItem item)
	{
		if (item.EntryType == FileExplorerItemType.File)
		{
			// in real world scenarios you would calculate the download url as <mime>:<filename>:<url>
			// using the real mime type and file name of the item.

			// in this demo the content is either a webm or markdown reference file
			if (Path.GetExtension(item.Path) == ".md")
			{
				return $"text/markdown:{item.Path}:" + NavigationManager.ToAbsoluteUri($"/files/Download?path={item.Path}").ToString();
			}

			return $"application/octet-stream:{Path.ChangeExtension(item.Name, ".webm")}:" + NavigationManager.ToAbsoluteUri($"/files/Download?path={item.Path}").ToString();
		}

		return string.Empty;
	}

	protected override void OnInitialized()
	{
		var uri = new Uri(NavigationManager.Uri);
		var query = QueryHelpers.ParseQuery(uri.Query);
		if (query.TryGetValue("path", out var pathQueryStrings) && pathQueryStrings.Count > 0)
		{
			_deepLinkPath = pathQueryStrings[0];
		}
	}

	protected override void OnAfterRender(bool firstRender)
	{
		if (firstRender && FileExplorer != null)
		{
			_previewProvider = new DemoPreviewProvider { FileExplorer = FileExplorer };
		}
	}

	private void OnFolderChanged(FileExplorerItem folder) => NavigationManager.SetUri(new Dictionary<string, object> { { "path", $"{folder.Path}" } });

	private string ItemPathToShow { get; set; } = "/Library/Templates/word_template.docx";

	private string? _showItemResult;

	// Opens the file's folder once and selects the file, without opening each folder on the way
	private async Task ShowItemAsync()
	{
		var isFound = await FileExplorer!.NavigateToItemAsync(ItemPathToShow).ConfigureAwait(true);
		_showItemResult = isFound ? "Selected" : "Not found: the deepest folder found is open";
	}

	private string FolderPathToOpen { get; set; } = "/Library/Templates";

	private string? _openFolderResult;

	// Opens the folder itself once, without first showing the folder holding it
	private async Task OpenFolderAsync()
	{
		var isFound = await FileExplorer!.NavigateToFolderAsync(FolderPathToOpen).ConfigureAwait(true);
		_openFolderResult = isFound ? "Opened" : "Not found: the deepest folder found is open";
	}

	private async Task OnReady()
	{
		if (!string.IsNullOrWhiteSpace(_deepLinkPath))
		{
			await FileExplorer!.NavigateToAsync(_deepLinkPath).ConfigureAwait(true);
			_deepLinkPath = string.Empty;
		}
	}

	public async Task OnTableDownloadRequest(TableSelectionEventArgs<FileExplorerItem> args)
	{
		// Method A (not used): read the file bytes, convert them to base64 and pass them to the
		// 'downloadFile' javascript function - this works up to file sizes of 125MB, a limit
		// imposed by System.Text.Json (04/08/20)

		// Method B: to avoid size limit and conversion to base64 - use javascript to get from controller method

		// demo downloads the either MD or WEBM file
		foreach (var item in args.Items)
		{
			if (Path.GetExtension(item.Path) != ".md")
			{
				item.Name = Path.ChangeExtension(item.Name, ".webm");
			}
		}

		try
		{
			await JSRuntime.InvokeVoidAsync("panoramicDataDemo.downloadFiles", args).ConfigureAwait(false);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
		}
	}

	public static void OnUploadRequest(DropZoneEventArgs args)
	{
		// example of canceling an upload request
		if (args.Files.Any(x => System.IO.Path.GetExtension(x.Name) == ".zip"))
		{
			args.Cancel = true;
			args.CancelReason = "ZIP Archive files can not be uploaded.";
		}
	}

	public void OnUploadStarted(DropZoneUploadEventArgs args)
	{
		// add example additional field to pass with upload
		if (FileExplorer != null)
		{
			args.FormFields.Add("sessionId", FileExplorer.SessionId);
		}
	}

	public async Task OnUploadCompleted(DropZoneUploadCompletedEventArgs args)
	{
		// need to add to data provider as file not really uploaded to physical drive
		if (args.Success)
		{
			await _dataProvider.CreateAsync(new FileExplorerItem
			{
				DateCreated = DateTimeOffset.Now,
				DateModified = DateTimeOffset.Now,
				EntryType = FileExplorerItemType.File,
				FileSize = args.Size,
				Name = args.Name,
				Path = $"{args.Path.TrimEnd('/')}/{args.Name}"
			}, CancellationToken.None).ConfigureAwait(true);
		}
	}

	public void OnUpdateToolbarState(List<ToolbarItem> items)
	{
		// add custom toolbar button - if not already created
		var createFileButton = items.Find(x => x.Key == "create-file");
		if (createFileButton == null)
		{
			items.Insert(3, new ToolbarSeparator());
			items.Insert(4, new ToolbarButton
			{
				Key = "create-file",
				Text = "New File",
				ToolTip = "Create a new file",
				CssClass = "btn-secondary",
				IconCssClass = "fas fa-fw fa-file-medical",
				TextCssClass = "d-none d-lg-inline"
			});
		}
		else
		{
			// update state - can only create file if folder allows items to be added
			createFileButton.IsEnabled = FileExplorer!.GetTreeSelectedFolder()?.CanAddItems == true;
		}
	}

	public async Task OnToolbarClick(string key)
	{
		// example of a custom action
		if (key == "create-file")
		{
			await CreateFile().ConfigureAwait(true);
		}
	}

	public void OnUpdateTableContextMenuState(MenuItemsEventArgs args)
	{
		// add custom toolbar button
		var createFileButton = args.MenuItems.Find(x => x.Key == "create-file");
		if (createFileButton == null)
		{
			// not existing - so create
			createFileButton = new MenuItem { Key = "create-file", Text = "New File", IconCssClass = "fas fa-fw fa-file-medical" };
			args.MenuItems.Insert(3, createFileButton);
		}

		// update custom item state - enabled only when no selection and folder allows items to be added
		var folderItem = FileExplorer!.GetTreeSelectedFolder();
		if (FileExplorer?.SelectedFilesAndFolders.Length == 0 && folderItem?.CanAddItems == true)
		{
			createFileButton.IsVisible = true;
			args.Cancel = false;
		}
		else
		{
			createFileButton.IsVisible = false;
		}

		UpdatePropertiesMenuItem(args.MenuItems);
	}

	// A group of the demo's own at the end of the menu, after a separator shown as placed: with TidyMenuSeparators the
	// explorer then hides it where it would not separate two visible items
	private void UpdatePropertiesMenuItem(List<MenuItem> items)
	{
		var properties = items.Find(x => x.Key == "properties");
		if (properties == null)
		{
			properties = new MenuItem { Key = "properties", Text = "Properties", IconCssClass = "fas fa-fw fa-info-circle" };
			items.AddRange([new MenuItem { Key = "properties-separator", IsSeparator = true }, properties]);
		}

		items.Single(x => x.Key == "properties-separator").IsVisible = true;
		var selectionCount = FileExplorer?.SelectedFilesAndFolders.Length ?? 0;
		properties.IsVisible = selectionCount > 0;
		properties.IsDisabled = selectionCount > 1;
		properties.ToolTip = selectionCount > 1 ? "Choose one item to see its properties" : string.Empty;
	}

	public async Task OnTableContextMenuClick(MenuItemEventArgs args)
	{
		if (args.MenuItem.Key == "create-file")
		{
			await CreateFile().ConfigureAwait(true);
		}
		else if (args.MenuItem.Key == "properties")
		{
			_fileResult = $"Properties of {FileExplorer?.SelectedFilesAndFolders.FirstOrDefault()}";
		}
	}

	private async Task CreateFile()
	{
		var newName = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.txt";
		var newPath = $"{FileExplorer?.FolderPath}/{newName}";

		var result = await _dataProvider.CreateAsync(new FileExplorerItem
		{
			Name = newName,
			Path = newPath,
			EntryType = FileExplorerItemType.File,
			FileSize = 100,
			DateCreated = DateTimeOffset.UtcNow,
			DateModified = DateTimeOffset.UtcNow
		}, CancellationToken.None).ConfigureAwait(true);

		if (result.Success && FileExplorer != null)
		{
			await FileExplorer.RefreshTableAsync().ConfigureAwait(true);
			await FileExplorer.RefreshToolbarAsync().ConfigureAwait(true);
		}
	}

	private static IconInfo? GetBadgeIconCssClass(FileExplorerItem item)
	{
		return item.IsReadOnly
			? new IconInfo { CssCls = "fas fa-fw fa-ban text-danger", ToolTip = "Read Only" }
			: null;
	}

	private IconInfo? GetBadgeIconCssClassToggleable(FileExplorerItem item)
	{
		return ShowBadge ? GetBadgeIconCssClass(item) : null;
	}


	private static string GetIconCssClass(FileExplorerItem item)
	{
		if (item.EntryType == FileExplorerItemType.Directory && item.Name != "..")
		{
			if (item.Path == "/Sharepoint")
			{
				return "icon-sharepoint";
			}

			if (item.Path == "/Library")
			{
				return "fas fa-book";
			}

			if (item.Path == "/Users")
			{
				return "fas fa-users";
			}

			if (item.Path == "/")
			{
				return "fas fa-server";
			}

			if (item.ParentPath == "/")
			{
				return "fas fa-hdd";
			}

		}

		return TestFileSystemDataProvider.GetIconClass(item);
	}

	private int OnTreeSort(FileExplorerItem item1, FileExplorerItem item2)
	{
		// shift Library folder to top
		if (_virtualFolders.Contains(item1.Path) && !_virtualFolders.Contains(item2.Path))
		{
			return -1;
		}
		else if (!_virtualFolders.Contains(item1.Path) && _virtualFolders.Contains(item2.Path))
		{
			return 1;
		}

		return item1.Name.CompareTo(item2.Name);
	}
}

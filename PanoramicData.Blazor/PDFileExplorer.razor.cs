using PanoramicData.Blazor.Helpers;
using PanoramicData.Blazor.PreviewProviders;

namespace PanoramicData.Blazor;

/// <summary>
/// File explorer component with tree/table navigation, uploads, preview, and context actions.
/// </summary>
/// <remarks>
/// When the application gives an <see cref="ExceptionHandler"/>, a failure in any of the explorer's event handlers, or
/// in the tree and table inside it, is passed to it instead of ending the Blazor circuit.
/// </remarks>
public partial class PDFileExplorer : IAsyncDisposable, IHandleEvent
{
	private static int _idSequence;
	private int _itemNavigation;
	private SortCriteria _tableSort = new("Name", SortDirection.Ascending);
	private string _tableFilterText = string.Empty;
	private FileExplorerFilteringDataProvider? _filteringProvider;
	private readonly MenuItem _menuOpen = new() { Text = "Open", IconCssClass = "fas fa-fw fa-folder-open" };
	private readonly MenuItem _menuDownload = new() { Text = "Download", IconCssClass = "fas fa-fw fa-file-download" };
	private readonly MenuItem _menuNewFolder = new() { Text = "New Folder", IconCssClass = "fas fa-fw fa-plus" };
	private readonly MenuItem _menuUploadFiles = new() { Text = "Upload Files", IconCssClass = "fas fa-fw fa-upload" };
	private readonly MenuItem _menuSep1 = new() { IsSeparator = true };
	private readonly MenuItem _menuRename = new() { Text = "Rename", IconCssClass = "fas fa-fw fa-pencil-alt" };
	private readonly MenuItem _menuSep2 = new() { IsSeparator = true };
	private readonly MenuItem _menuCopy = new() { Text = "Copy", IconCssClass = "fas fa-fw fa-copy" };
	private readonly MenuItem _menuCut = new() { Text = "Cut", IconCssClass = "fas fa-fw fa-cut" };
	private readonly MenuItem _menuPaste = new() { Text = "Paste", IconCssClass = "fas fa-fw fa-paste" };
	private readonly MenuItem _menuSep3 = new() { IsSeparator = true };
	private readonly MenuItem _menuDelete = new() { Text = "Delete", IconCssClass = "fas fa-fw fa-trash-alt" };
	private readonly List<FileExplorerItem> _copyPayload = [];
	private readonly Dictionary<string, CachedResult<Task<DataResponse<FileExplorerItem>>>> _conflictCache = [];
	private readonly List<FileExplorerItem> _conflicts = [];
	private int _batchCount;
	private int _batchProgress;
	private long _batchTotalBytes;
	private long _batchTotalBytesSent;
	private readonly Dictionary<string, double> _batchFiles = [];
	private bool _moveCopyPayload;
	private TreeNode<FileExplorerItem>? _selectedNode;
	private PDModal? DeleteDialog { get; set; } = null!;
	private PDModal? ConflictDialog { get; set; } = null!;
	private PDModal? ProgressDialog { get; set; } = null!;
	private IJSObjectReference? _commonModule;
	private ToolbarButton? _previewPanelButton;
	private FileExplorerItem? _previewItem;

	/// <summary>
	/// Gets or sets the current folder path.
	/// </summary>
	public string FolderPath { get; set; } = string.Empty;

	/// <summary>
	/// Gets the folder tree, set by the markup.
	/// </summary>
	internal PDTree<FileExplorerItem>? Tree { get; set; }

	/// <summary>
	/// Gets the file table, set by the markup.
	/// </summary>
	internal PDTable<FileExplorerItem>? Table { get; set; }

	/// <summary>
	/// Gets the upload dialog, set by the markup.
	/// </summary>
	internal PDModal? UploadDialog { get; set; }

	/// <summary>
	/// Gets the drop zone of the upload dialog, set by the markup.
	/// </summary>
	internal PDDropZone DropZone1 { get; set; } = null!;

	/// <summary>
	/// Gets the drop zone over the file table, set by the markup.
	/// </summary>
	internal PDDropZone DropZone2 { get; set; } = null!;

	/// <summary>
	/// Gets the splitter between the tree, table and preview panels, set by the markup.
	/// </summary>
	internal PDSplitter? Splitter { get; set; }

	private int InitialPreviewSize => PreviewPanel == FilePreviewModes.OptionalOff ? 0 : 1;

	private static bool IsParentDirectoryItem(FileExplorerItem item) => item.EntryType == FileExplorerItemType.Directory && item.Name == "..";

	/// <summary>
	/// Gets the unique component identifier.
	/// </summary>
	public string Id { get; private set; } = string.Empty;

	/// <summary>
	/// Gets whether a navigation operation is currently in progress.
	/// </summary>
	public bool IsNavigating { get; private set; }

	/// <summary>
	/// Gets whether the preview panel is currently visible.
	/// </summary>
	public bool PreviewPanelVisible { get; private set; } = true;

	/// <summary>
	/// Gets the logical session identifier used by this component instance.
	/// </summary>
	public string SessionId { get; private set; } = Guid.NewGuid().ToString();

	/// <summary>
	/// Returns display text for a file explorer item.
	/// </summary>
	/// <param name="item">Item to render.</param>
	/// <returns>Display name.</returns>
	public static string GetItemDisplayName(FileExplorerItem? item) =>
		item is null
			? string.Empty
			: item.Name;

	/// <summary>
	/// Determines whether the read-only indicator should be shown for an item.
	/// </summary>
	/// <param name="item">Item to evaluate.</param>
	/// <returns>True when read-only indicator should be displayed.</returns>
	public static bool ShouldShowReadOnlyIndicator(FileExplorerItem? item) =>
		item is not null && item.Name != ".." && item.IsReadOnly;

	/// <summary>
	/// Determines whether read-only items should use icon-based indicators.
	/// </summary>
	/// <returns>True when a read-only icon class is configured.</returns>
	public bool UseReadOnlyIcon() => !string.IsNullOrWhiteSpace(ReadOnlyIconClass);


	#region Inject
	/// <summary>
	/// Gets or sets the overlay service used during long-running operations.
	/// </summary>
	[Inject] public IBlockOverlayService BlockOverlayService { get; set; } = null!;

	/// <summary>
	/// Gets or sets JavaScript runtime used by this component.
	/// </summary>
	[Inject] public IJSRuntime JSRuntime { get; set; } = null!;

	#endregion

	#region Parameters

	/// <summary>
	/// Determines whether the user may drag items.
	/// </summary>
	[Parameter] public bool AllowDrag { get; set; } = true;

	/// <summary>
	/// Determines whether the user may drop dragged items onto other items.
	/// </summary>
	[Parameter] public bool AllowDrop { get; set; } = true;

	/// <summary>
	/// Determines whether the user may rename items.
	/// </summary>
	[Parameter] public bool AllowRename { get; set; } = true;

	/// <summary>
	/// Determines whether the to rename items when conflicting with existing items.
	/// </summary>
	[Parameter] public bool AllowRenameConflicts { get; set; }

	/// <summary>
	/// Determines whether the file table offers column filters on Name, Type, Size, Created and Modified.
	/// </summary>
	/// <remarks>
	/// The application's <see cref="DataProvider"/> is still asked for the folder by path; the filters are applied to
	/// that folder's items.
	/// </remarks>
	[Parameter] public bool AllowTableFilters { get; set; }

	/// <summary>
	/// Determines whether the first node is automatically expanded on load.
	/// </summary>
	[Parameter] public bool AutoExpand { get; set; }

	/// <summary>
	/// Gets or sets a delegate to be called before an item is renamed.
	/// </summary>
	[Parameter] public EventCallback<RenameArgs> BeforeRename { get; set; }

	/// <summary>
	/// Gets or sets the button sizes.
	/// </summary>
	[Parameter] public ButtonSizes ButtonSize { get; set; } = ButtonSizes.Medium;

	/// <summary>
	/// Sets the Table column configuration.
	/// </summary>
	[Parameter]
	public List<PDColumnConfig> ColumnConfig { get; set; } =
		[
			new PDColumnConfig { Id = "Icon", Title = "" },
			new PDColumnConfig { Id = "Name", Title = "Name" },
			new PDColumnConfig { Id = "Type", Title = "Type" },
			new PDColumnConfig { Id = "Size", Title = "Size" },
			new PDColumnConfig { Id = "Modified", Title = "Modified" }
		];

	/// <summary>
	/// Determines the action taken when copying conflicting named items into a folder.
	/// </summary>
	[Parameter] public ConflictResolutions ConflictResolution { get; set; } = ConflictResolutions.Prompt;

	/// <summary>
	/// Gets or sets CSS classes to append.
	/// </summary>
	[Parameter] public string CssClass { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets callback that allows host app to perform custom move or copy operations.
	/// </summary>
	[Parameter] public EventCallback<CustomMoveCopyArgs> CustomMoveCopy { get; set; }

	/// <summary>
	/// Sets the IDataProviderService instance to use to fetch data.
	/// </summary>
	[Parameter] public IDataProviderService<FileExplorerItem> DataProvider { get; set; } = null!;

	/// <summary>
	/// Sets the date format.
	/// </summary>
	[Parameter] public string DateFormat { get; set; } = "yyyy-MM-dd HH:mm";

	/// <summary>
	/// Event called whenever the user requests to delete one or more items.
	/// </summary>
	[Parameter] public EventCallback<DeleteArgs> DeleteRequest { get; set; }

	/// <summary>
	/// Function that calculates and returns the download url for the given item.
	/// </summary>
	[Parameter] public Func<FileExplorerItem, string?> DownloadUrlFunc { get; set; } = (_) => null;

	/// <summary>
	/// An optional array of paths to be excluded.
	/// </summary>
	[Parameter] public string[] ExcludedPaths { get; set; } = [];

	/// <summary>
	/// Gets or sets a delegate to be called if an exception occurs.
	/// </summary>
	[Parameter] public EventCallback<Exception> ExceptionHandler { get; set; }

	/// <summary>
	/// Gets or sets an optional semi-colon delimited list of wild card patterns to filter filenames by.
	/// </summary>
	/// <remarks>* matches 0 or more characters and ? matches exactly one character.</remarks>
	[Parameter] public string FilenamePattern { get; set; } = "";

	/// <summary>
	/// Event raised whenever the current folder changes.
	/// </summary>
	[Parameter] public EventCallback<FileExplorerItem> FolderChanged { get; set; }

	/// <summary>
	/// Provides an optional function that allows a bagde icon CSS class to be provided for items.
	/// </summary>
	[Parameter] public Func<FileExplorerItem, IconInfo?>? GetItemBadgeCssClass { get; set; }

	/// <summary>
	/// Gets the sort and column filters to open a folder with, given the folder's path, or null for the starting sort
	/// and no filters.
	/// </summary>
	/// <remarks>
	/// Called each time a folder is opened, before its items load. Neither <see cref="TableSortChanged"/> nor
	/// <see cref="TableFiltersChanged"/> is raised for the view it returns. When not set, the sort and filters carry
	/// over from one folder to the next.
	/// </remarks>
	[Parameter] public Func<string, FileExplorerTableView?>? GetFolderTableView { get; set; }

	/// <summary>
	/// Provides a function that determines the CSS class for a given item.
	/// </summary>
	[Parameter] public Func<FileExplorerItem, string>? GetItemCssClass { get; set; }

	/// <summary>
	/// Provides a function that determines the icon CSS class for a given item.
	/// </summary>
	[Parameter] public Func<FileExplorerItem, string>? GetItemIconCssClass { get; set; }

	/// <summary>
	/// Determines whether folders are always grouped together and shown first.
	/// </summary>
	[Parameter] public bool GroupFolders { get; set; } = true;

	/// <summary>
	/// Event raised whenever the user double clicks on a file.
	/// </summary>
	[Parameter] public EventCallback<FileExplorerItem> ItemDoubleClick { get; set; }

	/// <summary>
	/// Event raised whenever <see cref="ItemDoubleClick"/> is, straight after it, with the file and the mouse state of the
	/// double-click, so a host can tell whether Ctrl or the Meta key was held, such as to open the file in a new tab.
	/// </summary>
	[Parameter] public EventCallback<TableRowMouseEventArgs<FileExplorerItem>> FileDoubleClick { get; set; }

	/// <summary>
	/// Gets or sets the maximum file upload size in MB.
	/// </summary>
	[Parameter] public int UploadMaxSize { get; set; } = 256;

	/// <summary>
	/// Event called whenever a move or copy operation is subject to conflicts.
	/// </summary>
	[Parameter] public EventCallback<MoveCopyArgs> MoveCopyConflict { get; set; }

	/// <summary>
	/// Gets or sets the default name for new folders.
	/// </summary>
	[Parameter] public string NewFolderName { get; set; } = "New Folder";

	/// <summary>
	/// Gets or sets an optional File Preview provider. Defaults to a <see cref="FileExplorerPreviewProvider"/>
	/// bound to this explorer. A supplied <see cref="FileExplorerPreviewProvider"/> whose
	/// <see cref="FileExplorerPreviewProvider.FileExplorer"/> is not set is bound to this explorer when it
	/// initializes; any other supplied provider is used as given.
	/// </summary>
	[Parameter] public IPreviewProvider PreviewProvider { get; set; } = new FileExplorerPreviewProvider();

	/// <summary>
	/// Preview Panel mode.
	/// </summary>
	[Parameter] public FilePreviewModes PreviewPanel { get; set; } = FilePreviewModes.Off;

	/// <summary>
	/// Gets or sets string to append after a Read-Only items name.
	/// </summary>
	[Parameter] public string ReadOnlyPostfix { get; set; } = "(ro)";

	/// <summary>
	/// Gets or sets the CSS class for the read-only icon (e.g., "fa fa-solid fa-lock").
	/// When set, this icon is used instead of ReadOnlyPostfix text.
	/// </summary>
	[Parameter] public string? ReadOnlyIconClass { get; set; }

	/// <summary>
	/// Gets or sets the position of the read-only indicator relative to the file/folder name.
	/// Default is After for backward compatibility with the text postfix behavior.
	/// Use Before for better visual alignment when multiple items have indicators.
	/// </summary>
	[Parameter] public ReadOnlyIndicatorPosition ReadOnlyIndicatorPosition { get; set; } = ReadOnlyIndicatorPosition.After;

	/// <summary>
	/// Gets or sets an event callback raised when the component has perform all it initialization.
	/// </summary>
	[Parameter] public EventCallback Ready { get; set; }

	/// <summary>
	/// Gets or sets whether right clicking on an item selects it?
	/// </summary>
	[Parameter] public bool RightClickSelectsItem { get; set; } = true;

	/// <summary>
	/// Gets or sets whether a right-click on a row of the file table selects it, as in Windows Explorer: a row that is not
	/// selected becomes the only one selected, and a row already in the selection keeps the whole selection. Null, the
	/// default, follows <see cref="RightClickSelectsItem"/> exactly as before. Set to true, a row's menu also keeps New
	/// Folder and Upload Files, and a file row's menu offers Paste when something is copied, all acting on the open folder,
	/// so they can be reached when the table has no empty space to right-click.
	/// </summary>
	[Parameter] public bool? TableRightClickSelectsRow { get; set; }

	/// <summary>
	/// Gets or sets whether a right-click on a folder in the tree selects it, and so opens it. Null, the default, follows
	/// <see cref="RightClickSelectsItem"/>.
	/// </summary>
	[Parameter] public bool? TreeRightClickSelectsItem { get; set; }

	/// <summary>
	/// Gets or sets whether a right-click in the tree that does not select marks the folder under the pointer as the
	/// target of the tree's menu instead, as the folder pane of Windows Explorer does. The folder takes the
	/// <c>menu-target</c> class until the menu closes, the selection and the open folder stay as they were, every item of
	/// the menu acts on the marked folder, and <see cref="UpdateTreeContextState"/> and <see cref="TreeContextMenuClick"/>
	/// are given it as their Context. New Folder expands the folder and renames the new folder in place, without opening
	/// it. A menu opened without a right-click acts on the selected folder. False by default.
	/// </summary>
	[Parameter] public bool TreeRightClickMarksMenuTarget { get; set; }

	/// <summary>
	/// Gets or sets whether, after <see cref="UpdateTableContextState"/> or <see cref="UpdateTreeContextState"/> has run,
	/// the explorer sets the visibility of every separator in that menu, its own and the application's: a separator shows
	/// only between two visible items, so never first, last or beside another. An application can then place separators
	/// between its groups and leave their visibility alone. False by default, when only the explorer's own separators are
	/// set, before the application's handler runs.
	/// </summary>
	[Parameter] public bool TidyMenuSeparators { get; set; }

	/// <summary>
	/// Determines whether the navigate up to the parent folder button is visible or not.
	/// </summary>
	[Parameter] public bool ShowNavigateUpButton { get; set; } = true;

	/// <summary>
	/// Determines where sub-folders show an entry (..) to allow navigation to the parent folder.
	/// </summary>
	[Parameter] public bool ShowParentFolder { get; set; } = true;

	/// <summary>
	/// Determines whether the toolbar is visible.
	/// </summary>
	[Parameter] public bool ShowToolbar { get; set; } = true;

	/// <summary>
	/// Determines whether the upload progress dialog is shown.
	/// </summary>
	[Parameter] public bool ShowUploadProgressDialog { get; set; } = true;

	/// <summary>
	/// Determines when the upload progress dialog is shown.
	/// </summary>
	/// <remarks>The dialog is shown when the number of files to upload exceeds the threshold.
	/// ShowUploadProgressDialog must be set to true.</remarks>
	[Parameter] public int UploadProgressDialogThreshold { get; set; } = 1;

	/// <summary>
	/// Event raises whenever the selection changes.
	/// </summary>
	[Parameter] public EventCallback<FileExplorerItem[]> SelectionChanged { get; set; }

	/// <summary>
	/// Sets the allowed selection modes.
	/// </summary>
	[Parameter] public TableSelectionMode SelectionMode { get; set; } = TableSelectionMode.Multiple;

	/// <summary>
	/// Determines whether the context menu is available.
	/// </summary>
	[Parameter] public bool ShowContextMenu { get; set; } = true;

	/// <summary>
	/// Determines whether file entries should be listed.
	/// </summary>
	[Parameter] public bool ShowFiles { get; set; } = true;

	/// <summary>
	/// Sets the size (humanizer) format.
	/// </summary>
	[Parameter] public string SizeFormat { get; set; } = "#,0 KB";

	/// <summary>
	/// Event raised whenever the user clicks on a context menu item from the table.
	/// </summary>
	[Parameter] public EventCallback<MenuItemEventArgs> TableContextMenuClick { get; set; }

	/// <summary>
	/// Sets the Table context menu items.
	/// </summary>
	[Parameter]
	public List<MenuItem> TableContextItems { get; set; } = [];

	/// <summary>
	/// Event raised when user requests to download one or more files.
	/// </summary>
	[Parameter] public EventCallback<TableSelectionEventArgs<FileExplorerItem>> TableDownloadRequest { get; set; }

	/// <summary>
	/// Event raised whenever the user changes or clears a column filter on the file table, giving the filters as the
	/// table writes them, or an empty string when there are none.
	/// </summary>
	[Parameter] public EventCallback<string> TableFiltersChanged { get; set; }

	/// <summary>
	/// Gets the file table's column filters, as the table writes them, or an empty string when there are none.
	/// </summary>
	public string TableFilterText => _tableFilterText;

	/// <summary>
	/// Event raised whenever the user sorts the file table by a column.
	/// </summary>
	[Parameter] public EventCallback<SortCriteria> TableSortChanged { get; set; }

	/// <summary>
	/// Gets or sets the column and direction the file table is first sorted by. Name, ascending, when not set.
	/// </summary>
	/// <remarks>Read once, when the explorer initializes. The key is a column id, such as Name or Modified.</remarks>
	[Parameter] public SortCriteria? TableSortCriteria { get; set; }

	/// <summary>
	/// Event raised whenever the user clicks on a toolbar button.
	/// </summary>
	[Parameter] public EventCallback<string> ToolbarClick { get; set; }

	/// <summary>
	/// Sets the Table context menu items.
	/// </summary>
	[Parameter]
	public List<ToolbarItem> ToolbarItems { get; set; } = [];

	/// <summary>
	/// Event raised whenever the user clicks on a context menu item from the tree.
	/// </summary>
	[Parameter] public EventCallback<MenuItemEventArgs> TreeContextMenuClick { get; set; }

	/// <summary>
	/// Sets the Tree context menu items.
	/// </summary>
	[Parameter] public List<MenuItem> TreeContextItems { get; set; } = [];

	/// <summary>
	/// Optional sort function to use on sibling tree nodes.
	/// </summary>
	[Parameter] public Comparison<FileExplorerItem>? TreeSort { get; set; }

	/// <summary>
	/// Gets or sets how the folder tree pages and filters its nodes, and how its pager and filter look. Unset uses the app-wide
	/// options, as <see cref="PDTree{TItem}.Options"/> does.
	/// </summary>
	[Parameter] public PDTreeOptions? TreeOptions { get; set; }

	/// <summary>
	/// Event raised whenever a file upload completes.
	/// </summary>
	[Parameter] public EventCallback<DropZoneUploadCompletedEventArgs> UploadCompleted { get; set; }

	/// <summary>
	/// Event raised periodically during a file upload.
	/// </summary>
	[Parameter] public EventCallback<DropZoneUploadProgressEventArgs> UploadProgress { get; set; }

	/// <summary>
	/// Event raised whenever the user drops one or more files on to the file explorer.
	/// </summary>
	[Parameter] public EventCallback<DropZoneEventArgs> UploadRequest { get; set; }

	/// <summary>
	/// Event raised whenever a file upload starts.
	/// </summary>
	[Parameter] public EventCallback<DropZoneUploadEventArgs> UploadStarted { get; set; }

	/// <summary>
	/// URL where files are uploaded.
	/// </summary>
	[Parameter] public string? UploadUrl { get; set; }

	/// <summary>
	/// Upload timeout in seconds.
	/// </summary>
	[Parameter] public int UploadTimeout { get; set; } = 60;

	/// <summary>
	/// Event raised whenever the table context menu may need updating.
	/// </summary>
	[Parameter] public EventCallback<MenuItemsEventArgs> UpdateTableContextState { get; set; }

	/// <summary>
	/// Event raised whenever the toolbar may need updating.
	/// </summary>
	[Parameter] public EventCallback<List<ToolbarItem>> UpdateToolbarState { get; set; }

	/// <summary>
	/// Event raised whenever the tree context menu may need updating.
	/// </summary>
	[Parameter] public EventCallback<MenuItemsEventArgs> UpdateTreeContextState { get; set; }

	#endregion

	/// <summary>
	/// Validates parameter constraints.
	/// </summary>
	protected override void OnParametersSet()
	{
		if (string.IsNullOrWhiteSpace(NewFolderName))
		{
			throw new ArgumentException("The NewFolderName parameter cannot be null or whitespace.");
		}
	}

	/// <summary>
	/// Initializes static menu and identifier state.
	/// </summary>
	/// <returns>A completed task.</returns>
	protected override Task OnInitializedAsync()
	{
		Id = $"pdfe{Interlocked.Increment(ref _idSequence)}";
		_tableSort = InitialTableSort(TableSortCriteria);

		// bind the default provider (or a supplied, unbound FileExplorerPreviewProvider) to this explorer,
		// and use any other supplied provider exactly as given
		if (PreviewProvider is FileExplorerPreviewProvider { FileExplorer: null } fileExplorerPreviewProvider)
		{
			fileExplorerPreviewProvider.FileExplorer = this;
		}

		TableContextItems.AddRange(
		[
			_menuOpen,
			_menuDownload,
			_menuNewFolder,
			_menuSep1,
			_menuRename,
			_menuSep2,
			_menuCopy,
			_menuCut,
			_menuPaste,
			_menuSep3,
			_menuDelete
		]);

		TreeContextItems.AddRange(
		[
			_menuNewFolder,
			_menuRename,
			_menuSep2,
			_menuCopy,
			_menuCut,
			_menuPaste,
			_menuSep3,
			_menuDelete
		]);

		return Task.CompletedTask;
	}

	/// <summary>
	/// Initializes JavaScript modules and first-render UI state.
	/// </summary>
	/// <param name="firstRender">True on first render; otherwise false.</param>
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender)
		{
			return;
		}

		var isTouchDevice = false;
		try
		{
			_commonModule = await JSRuntime.InvokeAsync<IJSObjectReference>("import", JSInteropVersionHelper.CommonJsUrl).ConfigureAwait(true);
			isTouchDevice = await _commonModule.InvokeAsync<bool>("isTouchDevice").ConfigureAwait(true);
		}
		catch
		{
			// Without the module the explorer works, with the toolbar for a mouse
		}

		AddToolbarItems(isTouchDevice);

		if (PreviewPanel == FilePreviewModes.OptionalOff)
		{
			PreviewPanelVisible = false;
		}

		SetUpDialogButtons();

		// The toolbar state comes from the application, so a failure there is passed on rather than ending the circuit
		try
		{
			await RefreshToolbarAsync().ConfigureAwait(true);
		}
		catch (Exception ex) when (ExceptionHandler.HasDelegate)
		{
			await ComponentExceptionGuard.ReportAsync(ExceptionHandler, ex).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Handles an event as <see cref="ComponentBase"/> does, passing a failure to <see cref="ExceptionHandler"/> when
	/// the application gives one.
	/// </summary>
	Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg)
		=> ComponentExceptionGuard.HandleEventAsync(callback, arg, ExceptionHandler, StateHasChanged);

	/// <summary>
	/// The handler given to the tree and table: the explorer's own, which passes a failure on to the application's,
	/// only when the application has given one, so that without one a failure behaves as it always has.
	/// </summary>
	private EventCallback<Exception> ChildExceptionHandler
		=> ExceptionHandler.HasDelegate ? EventCallback.Factory.Create<Exception>(this, OnException) : default;

	/// <summary>
	/// Adds the explorer's own toolbar buttons, and its upload menu items when uploads are possible.
	/// </summary>
	private void AddToolbarItems(bool isTouchDevice)
	{
		ToolbarItems.Add(new ToolbarButton { Key = "navigate-up", ToolTip = "Navigate up to parent folder", IconCssClass = "fas fa-fw fa-arrow-up", CssClass = "btn-secondary d-none d-lg-inline", TextCssClass = "d-none d-lg-inline", IsVisible = ShowNavigateUpButton });
		if (isTouchDevice)
		{
			ToolbarItems.Add(new ToolbarButton { Key = "open", Text = "Open", ToolTip = "Navigate into folder", IconCssClass = "fas fa-fw fa-folder-open", CssClass = "btn-secondary", TextCssClass = "d-none d-lg-inline" });
		}

		ToolbarItems.Add(new ToolbarButton { Key = "refresh", Text = "Refresh", ToolTip = "Refreshes the current folder", IconCssClass = "fas fa-fw fa-sync-alt", CssClass = "btn-secondary", TextCssClass = "d-none d-lg-inline" });

		if (PreviewPanel == FilePreviewModes.OptionalOff || PreviewPanel == FilePreviewModes.OptionalOn)
		{
			_previewPanelButton = new ToolbarButton { Key = "preview", Text = "Preview", ToolTip = "Toggles display of the Preview panel", IconCssClass = "fas fa-fw fa-eye", CssClass = "btn-secondary", TextCssClass = "d-none d-lg-inline" };
			ToolbarItems.Add(_previewPanelButton);
		}

		ToolbarItems.Add(new ToolbarButton { Key = "create-folder", Text = "New Folder", ToolTip = "Create a new folder", IconCssClass = "fas fa-fw fa-folder-plus", CssClass = "btn-secondary", TextCssClass = "d-none d-lg-inline" });
		ToolbarItems.Add(new ToolbarButton { Key = "delete", Text = "Delete", ToolTip = "Delete the selected files and folders", IconCssClass = "fas fa-fw fa-trash-alt", CssClass = "btn-danger", ShiftRight = true, TextCssClass = "d-none d-lg-inline" });

		if (!string.IsNullOrWhiteSpace(UploadUrl))
		{
			TableContextItems.Insert(1, _menuUploadFiles);
			TreeContextItems.Insert(0, _menuUploadFiles);
			ToolbarItems.Insert(2, new ToolbarButton { Key = "upload", Text = "Upload", ToolTip = "Upload one or more files", IconCssClass = "fas fa-fw fa-upload", CssClass = "btn-secondary", TextCssClass = "d-none d-lg-inline" });
		}
	}

	/// <summary>
	/// Gives the delete, conflict and upload dialogs the buttons the explorer needs.
	/// </summary>
	private void SetUpDialogButtons()
	{
		if (DeleteDialog != null)
		{
			DeleteDialog.Buttons.Clear();
			DeleteDialog.Buttons.AddRange(
			[
				new ToolbarButton { Key="yes", Text = "Yes", CssClass = "btn-danger", IconCssClass = "fas fa-fw fa-check", ShiftRight = true },
				new ToolbarButton { Key="no", Text = "No", CssClass = "btn-primary", IconCssClass = "fas fa-fw fa-times" },
			]);
		}

		// add third button needed for conflict resolution
		if (ConflictDialog != null)
		{
			ConflictDialog.Buttons.Clear();
			ConflictDialog.Buttons.AddRange(
			[
				new ToolbarButton { Text = "Overwrite", CssClass = "btn-danger", IconCssClass = "fas fa-fw fa-save", ShiftRight = true },
				new ToolbarButton { Text = "Rename", CssClass = "btn-primary", IconCssClass = "fas fa-fw fa-pen-square" },
				new ToolbarButton { Text = "Skip", CssClass = "btn-secondary", IconCssClass = "fas fa-fw fa-forward" },
				new ToolbarButton { Text = "Cancel", CssClass = "btn-secondary", IconCssClass = "fas fa-fw fa-times" }
			]);
		}

		// set up buttons on upload dialog
		if (UploadDialog != null)
		{
			UploadDialog!.Buttons.First(x => x.Key == "Yes").IsVisible = false;
			if (UploadDialog!.Buttons.First(x => x.Key == "No") is ToolbarButton btn)
			{
				btn.ShiftRight = true;
				btn.Text = "Close";
				btn.CssClass = "btn-primary";
			}
		}
	}

	/// <summary>
	/// Gets or sets file items.
	/// </summary>
	public FileExplorerItem[]? FileItems
	{
		get
		{
			return Table?.ItemsToDisplay.ToArray();
		}
	}

	/// <summary>
	/// Gets the tree root node.
	/// </summary>
	public TreeNode<FileExplorerItem>? TreeRootNode => Tree?.RootNode;

	/// <summary>
	/// Attempts to navigate down to the given path.
	/// </summary>
	/// <param name="path">The relative path from root to the intended folder.</param>
	public async Task NavigateToAsync(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return;
		}

		IsNavigating = true;

		// must start from root
		if (FolderPath != "/")
		{
			await NavigateFolderAsync("/").ConfigureAwait(true);
		}

		// descend folder by folder
		var parts = path.Split(["/"], StringSplitOptions.RemoveEmptyEntries);
		for (var i = 0; i < parts.Length; i++)
		{
			var subPath = "/" + string.Join("/", parts.Take(i + 1));
			await NavigateFolderAsync(subPath).ConfigureAwait(true);
		}

		IsNavigating = false;
	}

	/// <summary>
	/// Opens the folder holding the given file or folder and selects it in the table. Unlike
	/// <see cref="NavigateToAsync(string)"/>, which opens each folder on the way in turn, the folders above it are only
	/// loaded into the tree, so the table loads once and <see cref="FolderChanged"/> is raised once.
	/// </summary>
	/// <param name="itemPath">The path of the file or folder to show, such as "/Docs/a.docx".</param>
	/// <returns>
	/// True when the item was found and selected. False when it was not, in which case the deepest folder found on the
	/// way to it is open.
	/// </returns>
	public async Task<bool> NavigateToItemAsync(string itemPath)
	{
		if (string.IsNullOrWhiteSpace(itemPath) || Tree?.RootNode.Find("/") is not { } rootNode)
		{
			return false;
		}

		// The root itself is in no folder
		var segments = itemPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
		if (segments.Length == 0)
		{
			return false;
		}

		// A later call supersedes this one: each stops at its next step once it is no longer the latest
		var navigation = ++_itemNavigation;
		IsNavigating = true;
		try
		{
			return await OpenFolderAsync(rootNode, segments[..^1], navigation).ConfigureAwait(true)
				&& navigation == _itemNavigation
				&& await SelectTableItemAsync("/" + string.Join('/', segments)).ConfigureAwait(true);
		}
		finally
		{
			if (navigation == _itemNavigation)
			{
				IsNavigating = false;
			}
		}
	}

	/// <summary>
	/// Opens the given folder, as choosing it in the tree does. As with <see cref="NavigateToItemAsync(string)"/>, the
	/// folders above it are only loaded into the tree, so the table loads once and <see cref="FolderChanged"/> is raised
	/// once, for the folder itself.
	/// </summary>
	/// <param name="folderPath">The path of the folder to open, such as "/Docs/Sub"; "/" opens the root.</param>
	/// <returns>
	/// True when the folder was found and opened. False when it was not, in which case the deepest folder found on the
	/// way to it is open.
	/// </returns>
	public async Task<bool> NavigateToFolderAsync(string folderPath)
	{
		if (string.IsNullOrWhiteSpace(folderPath) || Tree?.RootNode.Find("/") is not { } rootNode)
		{
			return false;
		}

		var navigation = ++_itemNavigation;
		IsNavigating = true;
		try
		{
			return await OpenFolderAsync(rootNode, folderPath.Split('/', StringSplitOptions.RemoveEmptyEntries), navigation).ConfigureAwait(true)
				&& navigation == _itemNavigation;
		}
		finally
		{
			if (navigation == _itemNavigation)
			{
				IsNavigating = false;
			}
		}
	}

	/// <summary>
	/// Loads each folder on the way into the tree, then opens the deepest one found, and returns whether every folder
	/// was found. Returns false without opening anything once a later navigation has started.
	/// </summary>
	private async Task<bool> OpenFolderAsync(TreeNode<FileExplorerItem> rootNode, string[] folderNames, int navigation)
	{
		var (folderNode, isFound) = await LoadFolderNodesAsync(rootNode, folderNames, navigation).ConfigureAwait(true);
		if (navigation != _itemNavigation)
		{
			return false;
		}

		if (Tree!.SelectedNode != folderNode)
		{
			await Tree.SelectNode(folderNode, false).ConfigureAwait(true);
		}

		await ScrollIntoViewAsync(() => Tree.ScrollNodeIntoViewAsync(folderNode)).ConfigureAwait(true);
		return isFound;
	}

	/// <summary>
	/// Scrolls something into view. Scrolling only helps the eye, so a browser that cannot do it, or a connection that
	/// has closed, is no reason to fail.
	/// </summary>
	private static async Task ScrollIntoViewAsync(Func<Task> scroll)
	{
		try
		{
			await scroll().ConfigureAwait(true);
		}
		catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
		{
			// Left where it is
		}
	}

	/// <summary>
	/// Loads each folder below the given node into the tree in turn, without selecting any of them, and returns the
	/// deepest one found and whether every folder was found. It stops early once a later navigation has started.
	/// </summary>
	private async Task<(TreeNode<FileExplorerItem> Node, bool IsFound)> LoadFolderNodesAsync(TreeNode<FileExplorerItem> node, string[] folderNames, int navigation)
	{
		for (var i = 0; i < folderNames.Length && navigation == _itemNavigation; i++)
		{
			await Tree!.LoadChildNodesAsync(node).ConfigureAwait(true);
			var childPath = "/" + string.Join('/', folderNames.Take(i + 1));
			if (node.Nodes?.Find(x => x.Key == childPath) is not { } child)
			{
				return (node, false);
			}

			node = child;
		}

		return (node, true);
	}

	/// <summary>
	/// Selects the row with the given path, as a click on it would, and scrolls it into view, when the table shows it.
	/// </summary>
	private async Task<bool> SelectTableItemAsync(string path)
	{
		if (Table is null || !Table.ItemsToDisplay.Any(x => x.Path == path))
		{
			return false;
		}

		await Table.SelectItemAsync(path).ConfigureAwait(true);
		await ScrollIntoViewAsync(() => Table.ScrollItemIntoViewAsync(path)).ConfigureAwait(true);
		return true;
	}

	/// <summary>
	/// Forces the tree component of the file explorer to be refreshed.
	/// </summary>
	public async Task RefreshTreeAsync() => await Tree!.RefreshAsync().ConfigureAwait(true);

	/// <summary>
	/// Refreshes the tree and table panes.
	/// </summary>
	public async Task RefreshAllAsync()
	{
		await RefreshTreeAsync().ConfigureAwait(true);
		await RefreshTableAsync().ConfigureAwait(true);
	}

	/// <summary>
	/// Forces the table component of the file explorer to be refreshed.
	/// </summary>
	public async Task RefreshTableAsync()
	{
		if (Table is null)
		{
			throw new InvalidOperationException("_table should not be null.");
		}

		Table.Selection.Clear();
		_previewItem = null;

		// explicitly state the search text, else the fetch uses the previous value as OnParametersSet has not yet run
		await Table.RefreshAsync(TableSearchText).ConfigureAwait(true);
		StateHasChanged();
	}

	/// <summary>
	/// Clears every column filter on the file table and lists the folder again, raising <see cref="TableFiltersChanged"/>.
	/// </summary>
	public async Task ClearTableFiltersAsync()
	{
		if (_tableFilterText.Length == 0)
		{
			return;
		}

		_tableFilterText = string.Empty;
		await TableFiltersChanged.InvokeAsync(_tableFilterText).ConfigureAwait(true);
		await RefreshTableAsync().ConfigureAwait(true);
	}

	/// <summary>
	/// Forces the toolbar component of the file explorer to be refreshed.
	/// </summary>
	public async Task RefreshToolbarAsync()
	{
		UpdateSelectionToolbarItems(Table!.GetSelectedItems());
		UpdateFolderToolbarItems(Tree?.SelectedNode);

		// preview button
		if (_previewPanelButton != null)
		{
			_previewPanelButton.IconCssClass = PreviewPanelVisible ? "fas fa-fw fa-eye-slash" : "fas fa-fw fa-eye";
		}

		// allow application to alter toolbar state
		await UpdateToolbarState.InvokeAsync(ToolbarItems).ConfigureAwait(true);
	}

	private void UpdateSelectionToolbarItems(FileExplorerItem[] selectedItems)
	{
		// open button
		if (FindToolbarItem("open") is { } openButton)
		{
			openButton.IsEnabled = selectedItems.Length == 1 && selectedItems[0].EntryType == FileExplorerItemType.Directory;
		}

		// delete button
		if (FindToolbarItem("delete") is { } deleteButton)
		{
			deleteButton.IsEnabled = Table!.Selection.Count > 0
				&& selectedItems.All(x => x.CanDelete)
				&& !selectedItems.Any(IsParentDirectoryItem);
		}
	}

	private void UpdateFolderToolbarItems(TreeNode<FileExplorerItem>? selectedNode)
	{
		// up button
		if (FindToolbarItem("navigate-up") is { } upButton)
		{
			upButton.IsEnabled = selectedNode?.ParentNode?.ParentNode != null;
			upButton.IsVisible = ShowNavigateUpButton;
		}

		// create folder and upload buttons - act on selected folder
		var canAddToFolder = selectedNode?.Data?.CanAddItems == true;
		if (FindToolbarItem("create-folder") is { } createFolderButton)
		{
			createFolderButton.IsEnabled = canAddToFolder;
		}

		if (FindToolbarItem("upload") is { } uploadButton)
		{
			uploadButton.IsEnabled = canAddToFolder;
		}
	}

	private ToolbarItem? FindToolbarItem(string key) => ToolbarItems.Find(x => x.Key == key);

	/// <summary>
	/// Gets the paths of all currently selected files and folders in the table view.
	/// </summary>
	public string[] SelectedFilesAndFolders
	{
		get
		{
			return [.. Table!.Selection];
		}
	}

	/// <summary>
	/// Gets the folder currently selected in the tree view.
	/// </summary>
	public FileExplorerItem? GetTreeSelectedFolder() => Tree?.SelectedNode?.Data;

	private string GetCssClass(FileExplorerItem item)
	{
		var defaultCss = $"{(item.IsHidden ? "file-hidden" : "")} {(item.IsSystem ? "file-system" : "")} {(item.IsReadOnly ? "file-readonly" : "")}";
		if (GetItemCssClass != null)
		{
			return GetItemCssClass(item) ?? defaultCss;
		}

		return defaultCss;
	}

	/// <summary>
	/// Returns icon CSS class for a file explorer item.
	/// </summary>
	/// <param name="item">Item to evaluate.</param>
	/// <returns>CSS class string for the item icon.</returns>
	public string GetIconCssClass(FileExplorerItem? item)
	{
		if (item != null)
		{
			// allow app supplied icon css
			var cssClass = GetItemIconCssClass is null ? null : GetItemIconCssClass(item);

			if (cssClass is null)
			{
				return item.EntryType == FileExplorerItemType.File ? "far fa-fw fa-file" : "fa fa-fw fa-folder";
			}

			if (cssClass.Length == 0)
			{
				return "far fa-fw fa-hidden fa-file";
			}

			return cssClass;
		}

		return string.Empty;
	}

	/// <summary>
	/// Disposes JavaScript resources held by the component.
	/// </summary>
	public async ValueTask DisposeAsync()
	{
		try
		{
			GC.SuppressFinalize(this);
			if (_commonModule != null)
			{
				await _commonModule.DisposeAsync().ConfigureAwait(true);
			}
		}
		catch
		{
			// Too bad...
		}
	}
}

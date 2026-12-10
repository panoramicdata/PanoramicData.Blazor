namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that provides a modal file open/save dialog backed by a <see cref="PDFileExplorer"/>.
/// </summary>
public partial class PDFileModal
{
	/// <summary>
	/// Gets the underlying modal dialog component.
	/// </summary>
	public PDModal Modal { get; private set; } = null!;

	private const string _cancelKey = "Cancel";
	private const string _cancelAllKey = "CancelAll";

	private bool _showOpen;
	private bool _showFiles = true;
	private bool _folderSelect;
	private string _filenamePattern = string.Empty;
	private FileExplorerItem? _currentFolderItem;
	private PDModal ModalConfirm { get; set; } = null!;
	private string _modalTitle = string.Empty;

	// Why SaveAsRefusal turned the name down, shown until the name or the folder changes
	private string? _saveAsRefusalText;
	private PDFileExplorer FileExplorer { get; set; } = null!;
	private readonly List<ToolbarItem> _toolbarItems = [];
	private readonly ToolbarTextBox _filenameTextbox = new() { Key = "Filename", Label = "File name", Width = "100%" };
	private readonly ToolbarButton _cancelButton = new() { Key = _cancelKey, Text = "Cancel", CssClass = "btn-secondary", IconCssClass = "fas fa-fw fa-times" };
	private readonly ToolbarButton _cancelAllButton = new() { Key = _cancelAllKey, CssClass = "btn-secondary", IsVisible = false };
	private readonly ToolbarButton _okButton = new() { Key = "OK", Text = "OK", CssClass = "btn-primary", ShiftRight = true, IsEnabled = false };
	private readonly List<ToolbarItem> _confirmToolbarItems = [];
	private readonly ToolbarButton _overwriteButton = new() { Key = "Yes", Text = "Yes - Overwrite", CssClass = "btn-danger", IconCssClass = "fas fa-fw fa-save", ShiftRight = true };
	private readonly ToolbarButton _noButton = new() { Key = "No", Text = "No", CssClass = "btn-secondary", IconCssClass = "fas fa-fw fa-times" };

	/// <summary>
	/// When set, called for each folder the user navigates to or selects. Return false to prevent selection.
	/// </summary>
	[Parameter] public Func<FileExplorerItem, bool>? CanSelectFolder { get; set; }

	/// <summary>
	/// Gets or sets whether the modal should close when the escape key is pressed.
	/// </summary>
	[Parameter] public bool CloseOnEscape { get; set; } = true;

	/// <summary>
	/// Gets or sets the data provider for the file explorer.
	/// </summary>
	[Parameter] public IDataProviderService<FileExplorerItem> DataProvider { get; set; } = null!;

	/// <summary>
	/// Gets or sets a collection of paths to exclude from the file explorer.
	/// </summary>
	[Parameter] public string[] ExcludedPaths { get; set; } = [];

	/// <summary>
	/// Gets or sets the CSS height of the file explorer area.
	/// </summary>
	[Parameter] public string Height { get; set; } = "400px";

	/// <summary>
	/// A function to get the CSS class for a given file explorer item.
	/// </summary>
	[Parameter] public Func<FileExplorerItem, string>? GetItemIconCssClass { get; set; }

	/// <summary>
	/// Gets or sets the text for the 'Open' button.
	/// </summary>
	[Parameter] public string OpenButtonText { get; set; } = "Open";

	/// <summary>
	/// Gets or sets the icon CSS class for the 'Open' button.
	/// </summary>
	[Parameter] public string OpenButtonIconCssClass { get; set; } = "fas fa-fw fa-folder-open";

	/// <summary>
	/// Gets or sets the text for the 'Save' button.
	/// </summary>
	[Parameter] public string SaveButtonText { get; set; } = "Save";

	/// <summary>
	/// Gets or sets the icon CSS class for the 'Save' button.
	/// </summary>
	[Parameter] public string SaveButtonIconCssClass { get; set; } = "fas fa-fw fa-save";

	/// <summary>
	/// Gets or sets whether to show the context menu in the file explorer.
	/// </summary>
	[Parameter] public bool ShowContextMenu { get; set; }

	/// <summary>
	/// Gets or sets whether to show the 'Navigate Up' button in the file explorer.
	/// </summary>
	[Parameter] public bool ShowNavigateUpButton { get; set; } = true;

	/// <summary>
	/// Gets or sets whether to show the toolbar in the file explorer.
	/// </summary>
	[Parameter] public bool ShowToolbar { get; set; }

	/// <summary>
	/// Gets or sets the title of the modal when in 'Open' mode.
	/// </summary>
	[Parameter] public string OpenTitle { get; set; } = "File Open";

	/// <summary>
	/// Gets or sets the title of the modal when in 'Save' mode.
	/// </summary>
	[Parameter] public string SaveTitle { get; set; } = "File Save";

	/// <summary>
	/// Gets or sets the size of the modal.
	/// </summary>
	[Parameter] public ModalSizes Size { get; set; } = ModalSizes.Large;

	/// <summary>
	/// Gets or sets the size of every button in the dialog: the explorer's toolbar, the foot of the modal and its overwrite confirmation.
	/// </summary>
	[Parameter] public ButtonSizes ButtonSize { get; set; } = ButtonSizes.Medium;

	/// <summary>
	/// Gets or sets the icon on the buttons that dismiss the dialog: Cancel, and No when asked whether to overwrite.
	/// Also taken when the dialog is shown, so it may be set on the instance just before.
	/// </summary>
	[Parameter] public string CancelButtonIconCssClass { get; set; } = "fas fa-fw fa-times";

	/// <summary>
	/// Gets or sets the text of the dialog's Cancel button, such as "Skip" while saving several files one after another;
	/// No, when asked whether to overwrite, keeps its own. Also taken when the dialog is shown, so it may be set on the
	/// instance just before.
	/// </summary>
	[Parameter] public string CancelButtonText { get; set; } = "Cancel";

	/// <summary>
	/// Gets or sets the text of a second dismissing button, after Cancel, that a host can tell apart from it, such as
	/// "Skip All" to stop asking about the files still to save; null or blank, the default, shows no such button. Choosing
	/// it gives <see cref="CancelAllResult"/>. Also taken when the dialog is shown, so it may be set on the instance just
	/// before.
	/// </summary>
	[Parameter] public string? CancelAllButtonText { get; set; }

	/// <summary>
	/// Gets or sets the icon of the button set by <see cref="CancelAllButtonText"/>. Also taken when the dialog is shown,
	/// so it may be set on the instance just before.
	/// </summary>
	[Parameter] public string CancelAllButtonIconCssClass { get; set; } = "fas fa-fw fa-times";

	/// <summary>
	/// Gets the result given to <see cref="ModalHidden"/>, and returned by the methods that wait for the user, when the
	/// button set by <see cref="CancelAllButtonText"/> is chosen. Cancel gives an empty string instead. It never starts
	/// with "/", so it can never be a path.
	/// </summary>
	public static string CancelAllResult { get; } = "<cancel-all>";

	/// <summary>
	/// Gets or sets a check made when a name is confirmed in Save mode, given the full path the dialog would return. Text,
	/// such as why that file cannot be used, keeps the dialog open showing it beside the file name, without asking whether
	/// to overwrite, until the name or the folder changes; null or blank carries on as usual. Null, the default, checks
	/// nothing.
	/// </summary>
	[Parameter] public Func<string, string?>? SaveAsRefusal { get; set; }

	/// <summary>
	/// Gets or sets the icon shown before the text from <see cref="SaveAsRefusal"/>, in the same colour, such as
	/// "fa-regular fa-fw fa-circle-xmark"; null or blank, the default, shows no icon. Read whenever the text is shown, so it
	/// may be set on the instance just before the dialog is.
	/// </summary>
	[Parameter] public string? SaveAsRefusalIconCssClass { get; set; }

	/// <summary>
	/// Gets or sets whether the modal should hide when the background is clicked.
	/// </summary>
	[Parameter] public bool HideOnBackgroundClick { get; set; }

	/// <summary>
	/// An event callback that is invoked when the modal is hidden by one of its buttons, given the chosen path, an empty
	/// string for Cancel, or <see cref="CancelAllResult"/> for the button set by <see cref="CancelAllButtonText"/>.
	/// </summary>
	[Parameter] public EventCallback<string> ModalHidden { get; set; }

	/// <summary>
	/// Optional sort function to use on sibling tree nodes.
	/// </summary>
	[Parameter] public Comparison<FileExplorerItem>? TreeSort { get; set; }

	/// <summary>
	/// Gets or sets the CSS class for the read-only icon (e.g., "fa fa-solid fa-lock").
	/// When set, this icon is used instead of ReadOnlyPostfix text.
	/// </summary>
	[Parameter] public string? ReadOnlyIconClass { get; set; }

	/// <summary>
	/// Gets or sets the position of the read-only indicator relative to the filename.
	/// Default is After for backward compatibility.
	/// </summary>
	[Parameter] public ReadOnlyIndicatorPosition ReadOnlyIndicatorPosition { get; set; } = ReadOnlyIndicatorPosition.After;

	private string GetOpenResult() => _folderSelect
			? (FileExplorer.SelectedFilesAndFolders.Length == 1 ? FileExplorer.SelectedFilesAndFolders[0] : FileExplorer.FolderPath)
			: SaveAsPath;

	// The folder shown joined with the file name
	private string SaveAsPath => $"{FileExplorer.FolderPath.TrimEnd('/')}/{_filenameTextbox.Value}";

	private void OnFolderChanged(FileExplorerItem item)
	{
		_currentFolderItem = item;
		_saveAsRefusalText = null;
		if (!_showFiles)
		{
			_okButton.IsEnabled =
				!string.IsNullOrEmpty(FileExplorer.FolderPath) &&
				(CanSelectFolder == null || CanSelectFolder(item));
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized()
	{
		// create toolbar contents
		_toolbarItems.AddRange([
			_filenameTextbox,
			_okButton,
			_cancelButton,
			_cancelAllButton
		]);

		_confirmToolbarItems.AddRange([
			_overwriteButton,
			_noButton
		]);

		// wire up filename events
		_filenameTextbox.KeypressEvent = true;
		_filenameTextbox.ValueChanged = OnFilenameChanged;
		_filenameTextbox.Keypress = OnFilenameKeypress;
	}

	/// <inheritdoc />
	protected override void OnParametersSet() => ApplyCancelButton();

	// Again as the dialog is shown, for a host that sets these on the instance rather than as parameters
	private void ApplyCancelButton()
	{
		_cancelButton.Text = CancelButtonText;
		_cancelButton.IconCssClass = CancelButtonIconCssClass;
		_noButton.IconCssClass = CancelButtonIconCssClass;
		_cancelAllButton.Text = CancelAllButtonText ?? string.Empty;
		_cancelAllButton.IconCssClass = CancelAllButtonIconCssClass;
		_cancelAllButton.IsVisible = !string.IsNullOrWhiteSpace(CancelAllButtonText);
	}

	// What Cancel and Cancel All give, or null for a button that does not dismiss the dialog
	private static string? DismissalResult(string key) => key switch
	{
		_cancelKey => string.Empty,
		_cancelAllKey => CancelAllResult,
		_ => null
	};

	private string? GetItemIconCssClassInternal(FileExplorerItem item) => GetItemIconCssClass is null ? null : GetItemIconCssClass(item);

	/// <summary>
	/// Shows the dialog in Open mode for any file, starting at the root, and returns once the user has dismissed it.
	/// </summary>
	public Task ShowOpenAsync() => ShowOpenAsync(false, "", "");

	/// <summary>
	/// Shows the dialog in Open mode, for any file or for a folder, starting at the root, and returns once the user
	/// has dismissed it.
	/// </summary>
	public Task ShowOpenAsync(bool folderSelect) => ShowOpenAsync(folderSelect, "", "");

	/// <summary>
	/// Shows the dialog in Open mode, starting at the root, and returns once the user has dismissed it.
	/// </summary>
	public Task ShowOpenAsync(bool folderSelect, string filenamePattern) => ShowOpenAsync(folderSelect, filenamePattern, "");

	/// <summary>
	/// Shows the dialog in Open mode and returns once the user has dismissed it.
	/// </summary>
	public async Task ShowOpenAsync(bool folderSelect, string filenamePattern, string initialFolder)
	{
		PrepareOpen(folderSelect, filenamePattern);

		// show the modal
		await Modal.ShowAsync().ConfigureAwait(true);

		// default to the given folder, or the root
		var folder = string.IsNullOrWhiteSpace(initialFolder) ? "/" : initialFolder;
		if (string.Equals(FileExplorer.FolderPath, folder, StringComparison.Ordinal))
		{
			// navigating to the current folder does nothing, so reload it to apply the new file / folder mode
			await FileExplorer.RefreshTableAsync().ConfigureAwait(true);
		}
		else
		{
			await FileExplorer.NavigateToAsync(folder).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Shows the dialog in Open mode for any file and waits for the user to select one, returning the selected path.
	/// </summary>
	public Task<string> ShowOpenAndWaitResultAsync() => ShowOpenAndWaitResultAsync(false, "");

	/// <summary>
	/// Shows the dialog in Open mode, for any file or for a folder, and waits for the user to select one, returning
	/// the selected path.
	/// </summary>
	public Task<string> ShowOpenAndWaitResultAsync(bool folderSelect) => ShowOpenAndWaitResultAsync(folderSelect, "");

	/// <summary>
	/// Shows the dialog in Open mode and waits for the user to select a file, returning the selected path.
	/// </summary>
	public async Task<string> ShowOpenAndWaitResultAsync(bool folderSelect, string filenamePattern)
	{
		PrepareOpen(folderSelect, filenamePattern);

		// refresh the current folder contents
		await FileExplorer.RefreshTableAsync().ConfigureAwait(true);

		var userAction = await Modal.ShowAndWaitResultAsync().ConfigureAwait(true);

		return DismissalResult(userAction) ?? GetOpenResult();
	}

	/// <summary>
	/// Provides the ability to force a refresh of the both the file explorer tree and the files table
	/// </summary>
	public async Task RefreshFileExplorerAsync() => await FileExplorer.RefreshAllAsync().ConfigureAwait(true);

	/// <summary>
	/// Shows the dialog in Save As mode, with no initial file, and returns once the user has dismissed it.
	/// </summary>
	public Task ShowSaveAsAsync() => ShowSaveAsAsync("", "");

	/// <summary>
	/// Shows the dialog in Save As mode, for any file, and returns once the user has dismissed it.
	/// </summary>
	public Task ShowSaveAsAsync(string initialFilename) => ShowSaveAsAsync(initialFilename, "");

	/// <summary>
	/// Shows the dialog in Save As mode and returns once the user has dismissed it.
	/// </summary>
	public async Task ShowSaveAsAsync(string initialFilename, string filenamePattern)
	{
		PrepareSaveAs(initialFilename, filenamePattern);

		await Modal.ShowAsync().ConfigureAwait(true);

		await NavigateToSaveAsFolderAsync(initialFilename).ConfigureAwait(true);
	}

	/// <summary>
	/// Shows the dialog in Save As mode, with no initial file, and waits for the user to confirm a filename,
	/// returning the selected path.
	/// </summary>
	public Task<string> ShowSaveAsAndWaitResultAsync() => ShowSaveAsAndWaitResultAsync("", "");

	/// <summary>
	/// Shows the dialog in Save As mode, for any file, and waits for the user to confirm a filename, returning the
	/// selected path.
	/// </summary>
	public Task<string> ShowSaveAsAndWaitResultAsync(string initialFilename) => ShowSaveAsAndWaitResultAsync(initialFilename, "");

	/// <summary>
	/// Shows the dialog in Save As mode and waits for the user to confirm a filename, returning the selected path.
	/// </summary>
	public async Task<string> ShowSaveAsAndWaitResultAsync(string initialFilename, string filenamePattern)
	{
		PrepareSaveAs(initialFilename, filenamePattern);

		await NavigateToSaveAsFolderAsync(initialFilename).ConfigureAwait(true);

		do
		{
			var userAction = await Modal.ShowAndWaitResultAsync().ConfigureAwait(true);
			if (DismissalResult(userAction) is { } dismissed)
			{
				return dismissed;
			}
		}
		while (IsSaveAsRefused() || !await ConfirmOverwriteAsync().ConfigureAwait(true));

		return SaveAsPath;
	}

	/// <summary>
	/// Sets the dialog up to open a file, or to select a folder.
	/// </summary>
	private void PrepareOpen(bool folderSelect, string filenamePattern)
	{
		_showOpen = true;
		_showFiles = !folderSelect;
		_folderSelect = folderSelect;
		_filenamePattern = filenamePattern;
		_modalTitle = OpenTitle;
		_saveAsRefusalText = null;
		ApplyCancelButton();
		_filenameTextbox.Value = "";
		_okButton.IsEnabled = folderSelect && !string.IsNullOrEmpty(FileExplorer.FolderPath);
		_filenameTextbox.IsVisible = false;
		_okButton.Text = OpenButtonText;
		_okButton.IconCssClass = OpenButtonIconCssClass;
		StateHasChanged();
	}

	/// <summary>
	/// Sets the dialog up to save a file, starting with the given name, if any.
	/// </summary>
	private void PrepareSaveAs(string initialFilename, string filenamePattern)
	{
		_showOpen = false;
		_showFiles = true;
		_filenamePattern = filenamePattern;
		_modalTitle = SaveTitle;
		_saveAsRefusalText = null;
		ApplyCancelButton();
		if (!string.IsNullOrWhiteSpace(initialFilename))
		{
			_filenameTextbox.Value = FileExplorerItem.GetNameFromPath(initialFilename);
			_okButton.IsEnabled = true;
		}

		_filenameTextbox.IsVisible = true;
		_okButton.Text = SaveButtonText;
		_okButton.IconCssClass = SaveButtonIconCssClass;
		StateHasChanged();
	}

	/// <summary>
	/// Shows the initial file's location, or the root when there is no initial file.
	/// </summary>
	private Task NavigateToSaveAsFolderAsync(string initialFilename)
		=> FileExplorer.NavigateToAsync(string.IsNullOrWhiteSpace(initialFilename) ? "/" : initialFilename);

	/// <summary>
	/// Returns whether the entered file name can be saved: either no file has it, or the user agrees to overwrite it.
	/// </summary>
	private async Task<bool> ConfirmOverwriteAsync()
		=> !IsExistingFile()
			|| await ModalConfirm.ShowAndWaitResultAsync().ConfigureAwait(true) == "Yes";

	private bool IsExistingFile()
		=> Array.Exists(FileExplorer.FileItems ?? [], x => x.EntryType == FileExplorerItemType.File && x.Name == _filenameTextbox.Value);

	/// <summary>
	/// Asks the host whether the path to save to may be used, showing its reason when not, so no overwrite is asked for a
	/// name it would refuse.
	/// </summary>
	private bool IsSaveAsRefused()
	{
		var refusal = SaveAsRefusal?.Invoke(SaveAsPath);
		_saveAsRefusalText = string.IsNullOrWhiteSpace(refusal) ? null : refusal;
		StateHasChanged();
		return _saveAsRefusalText is not null;
	}

	/// <summary>
	/// The path to save to, or null to keep the dialog open: the host refused the name, or the user would not overwrite.
	/// </summary>
	private async Task<string?> ConfirmSaveAsAsync()
	{
		if (IsSaveAsRefused())
		{
			return null;
		}

		if (IsExistingFile())
		{
			// prompt user for over write
			await Modal.HideAsync().ConfigureAwait(true);
			var confirmation = await ModalConfirm.ShowAndWaitResultAsync().ConfigureAwait(true);
			if (confirmation == "No")
			{
				await Modal.ShowAsync().ConfigureAwait(true);
				return null;
			}
		}

		return SaveAsPath;
	}

	private async Task OnButtonClick(string text)
	{
		// null keeps the dialog open
		var result = DismissalResult(text) ?? (_showOpen ? GetOpenResult() : await ConfirmSaveAsAsync().ConfigureAwait(true));
		if (result is null)
		{
			return;
		}

		// inform caller of result and hide modal
		try
		{
			await this.InvokeAsync(async () => await ModalHidden.InvokeAsync(result).ConfigureAwait(true));
		}
		catch
		{
			// a failing ModalHidden handler is the caller's problem, and must not leave the dialog open
		}

		await Modal.HideAsync().ConfigureAwait(true);
	}

	// A refusal was for the name it was given, so another name clears it; typing reaches here from the toolbar, which
	// renders only itself
	private void SetFilename(string value)
	{
		if (value == _filenameTextbox.Value)
		{
			return;
		}

		_filenameTextbox.Value = value;
		if (_saveAsRefusalText is not null)
		{
			_saveAsRefusalText = null;
			StateHasChanged();
		}
	}

	private void OnSelectionChanged(FileExplorerItem[] selection)
	{
		SetFilename(selection.Length == 1 && selection[0].EntryType == FileExplorerItemType.File ? selection[0].Name : string.Empty);
		if (_showFiles)
		{
			_okButton.IsEnabled = !string.IsNullOrWhiteSpace(_filenameTextbox.Value);
		}
		else
		{
			_okButton.IsEnabled = selection.Length switch
			{
				0 => IsCurrentFolderSelectable(),
				1 => IsSelectableFolder(selection[0]),
				_ => false
			};
		}
	}

	private bool IsCurrentFolderSelectable()
		=> !string.IsNullOrEmpty(FileExplorer.FolderPath)
			&& (CanSelectFolder == null || (_currentFolderItem != null && CanSelectFolder(_currentFolderItem)));

	private bool IsSelectableFolder(FileExplorerItem item)
		=> item.EntryType == FileExplorerItemType.Directory
			&& item.Name != ".."
			&& (CanSelectFolder == null || CanSelectFolder(item));

	private async Task OnItemDoubleClick(FileExplorerItem item)
	{
		if (item.EntryType == FileExplorerItemType.File)
		{
			SetFilename(item.Name);
			await Modal.OnButtonClick(new KeyedEventArgs<MouseEventArgs>(_okButton.Key)).ConfigureAwait(true);
		}
	}

	private void OnFilenameChanged(string value)
	{
		SetFilename(value);
		_okButton.IsEnabled = !string.IsNullOrWhiteSpace(_filenameTextbox.Value);
	}

	private void OnFilenameKeypress(KeyboardEventArgs args)
	{
		if (args.Code == "Enter" && !string.IsNullOrWhiteSpace(_filenameTextbox.Value))
		{
			Task.Run(async () => await this.InvokeAsync(async () => await Modal.OnButtonClick(new KeyedEventArgs<MouseEventArgs>(_okButton.Key)).ConfigureAwait(true)).ConfigureAwait(true)).ConfigureAwait(true);
		}
	}
}

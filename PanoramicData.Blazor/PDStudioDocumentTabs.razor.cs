namespace PanoramicData.Blazor;

/// <summary>
/// The strip of a <see cref="PDStudio"/>'s documents: one tab each, raising an event for every gesture; the host decides
/// what each does.
/// </summary>
public partial class PDStudioDocumentTabs : IAsyncDisposable
{
	private const string ModulePath = "./_content/PanoramicData.Blazor/PDStudioDocumentTabs.razor.js";

	private ElementReference _scroller;
	private ElementReference _renameInput;
	private IJSObjectReference? _module;
	private DotNetObjectReference<PDStudioDocumentTabs>? _reference;
	private string? _revealedKey;
	private string? _focusKey;
	private bool _focusRename;
	private bool _disposed;
	private string? _dragging;
	private string? _renaming;
	private string[] _hiddenBefore = [];
	private string[] _hiddenAfter = [];

	// The documents given, less any with a repeated or missing key, which would end the circuit as the tabs render
	private IReadOnlyList<PDStudioDocument> _documents = [];

	// @ref targets
	private ElementReference Scroller
	{
		get => _scroller;
		set => _scroller = value;
	}

	private ElementReference RenameInput
	{
		get => _renameInput;
		set => _renameInput = value;
	}

	[Inject] private IJSRuntime JSRuntime { get; set; } = null!;

	[Inject] private ILogger<PDStudioDocumentTabs> Logger { get; set; } = null!;

	/// <summary>Gets or sets the documents, in the order their tabs show.</summary>
	[Parameter] public IReadOnlyList<PDStudioDocument> Documents { get; set; } = [];

	/// <summary>Gets or sets the key of the chosen document.</summary>
	[Parameter] public string? ChosenKey { get; set; }

	/// <summary>Gets or sets the key of the document running, whose dot pulses; null when none runs.</summary>
	[Parameter] public string? RunningKey { get; set; }

	/// <summary>Gets or sets each document's last run's dot, by key, shown unless the document has its own Badge.</summary>
	[Parameter] public IReadOnlyDictionary<string, PDStudioTabBadge> ResultBadges { get; set; } = new Dictionary<string, PDStudioTabBadge>();

	/// <summary>Gets or sets the studio's options, for the strip's texts.</summary>
	[Parameter] public PDStudioOptions Options { get; set; } = new();

	/// <summary>Gets or sets classes added to the strip.</summary>
	[Parameter] public string? CssClass { get; set; }

	/// <summary>Raised with a document's key when its tab is clicked or chosen from the keyboard.</summary>
	[Parameter] public EventCallback<string> Chosen { get; set; }

	/// <summary>
	/// Raised with a document's key when its ×, a middle-click or the Delete key on its tab asks to close it; the host decides,
	/// so a host with unsaved text confirms here, as nothing is asked before it is raised. Never raised for a document whose
	/// <see cref="PDStudioDocument.CanClose"/> is false. The × is a plain, hidden-from-assistive-technology mark rather than a
	/// button, as a button inside a tab is nested interactive content; styles or tests that select <c>button.pd-studio-doc-tab-close</c>
	/// should select <c>.pd-studio-doc-tab-close</c>, and the tab announces Delete with <c>aria-keyshortcuts</c>.
	/// </summary>
	[Parameter] public EventCallback<string> CloseRequested { get; set; }

	/// <summary>Raised when + or a double-click on the strip's empty space asks for a new document; the host decides.</summary>
	[Parameter] public EventCallback AddRequested { get; set; }

	/// <summary>
	/// Gets or sets why no document can be added now, such as at the host's own limit: while set, + is disabled with this
	/// text as its tooltip, and neither it nor a double-click on the strip's empty space raises <see cref="AddRequested"/>.
	/// Null or blank, the default, changes nothing.
	/// </summary>
	[Parameter] public string? AddRefusal { get; set; }

	/// <summary>Raised when an untitled document is renamed in its tab.</summary>
	[Parameter] public EventCallback<PDStudioDocumentRenamedEventArgs> Renamed { get; set; }

	/// <summary>Raised when a document is dragged onto another's place.</summary>
	[Parameter] public EventCallback<PDStudioDocumentMovedEventArgs> Moved { get; set; }

	/// <summary>Raised when a tab is right-clicked; while bound, the browser's own menu does not show.</summary>
	[Parameter] public EventCallback<PDStudioDocumentContextMenuEventArgs> ContextMenu { get; set; }

	private string RenameText { get; set; } = string.Empty;

	private bool IsOverflowing => _hiddenBefore.Length > 0 || _hiddenAfter.Length > 0;

	private bool IsAddRefused => !string.IsNullOrWhiteSpace(AddRefusal);

	private string AddToolTip => string.IsNullOrWhiteSpace(AddRefusal) ? Options.NewDocumentToolTip : AddRefusal;

	private string? AddAriaDisabled => IsAddRefused ? "true" : null;

	// Its leading space keeps it a word apart from the title when a screen reader reads the tab
	private string ReadOnlyText => $" {Options.ReadOnlyDocumentText}";

	/// <summary>
	/// Called by the strip's script when the tabs hidden at either end change, so the arrows show while any are hidden, each
	/// with a dot while a hidden unsaved document is on its side, and with the running pulse while the running document is,
	/// with <see cref="PDStudioOptions.ShowRunningOnArrowsAndList"/>.
	/// </summary>
	/// <param name="hiddenBefore">The keys of the tabs out of sight before the visible ones.</param>
	/// <param name="hiddenAfter">The keys of the tabs out of sight after them.</param>
	[JSInvokable]
	public void OnOverflowChanged(string[] hiddenBefore, string[] hiddenAfter)
	{
		if (_disposed)
		{
			return;
		}

		_hiddenBefore = hiddenBefore ?? [];
		_hiddenAfter = hiddenAfter ?? [];
		StateHasChanged();
	}

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		_documents = PDStudioDocumentList.Usable(Documents, Logger);
		KeepListInStep();
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await ObserveAsync().ConfigureAwait(true);
		}

		// Focus follows only the tab the keyboard asked for, once the host has chosen it
		if (ChosenKey is { } key && key != _revealedKey)
		{
			var focus = key == _focusKey;
			_revealedKey = key;
			_focusKey = null;
			await RunOnModuleAsync("reveal", "show the chosen tab", _scroller, key, focus).ConfigureAwait(true);
		}

		if (_focusRename)
		{
			_focusRename = false;
			await RunOnModuleAsync("edit", "start renaming", _renameInput).ConfigureAwait(true);
		}

		await FocusListAsync().ConfigureAwait(true);
	}

	private async Task ObserveAsync()
	{
		try
		{
			_module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath).ConfigureAwait(true);
			_reference = DotNetObjectReference.Create(this);
			await _module.InvokeVoidAsync("observe", _scroller, _reference).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The page has gone
		}
		catch (Exception ex)
		{
			// Thrown from after a render it would end the circuit; the strip then only lacks its arrows
			Logger.LogWarning(ex, "PDStudioDocumentTabs could not watch its tabs for overflow");
		}
	}

	private async Task RunOnModuleAsync(string identifier, string what, params object?[] args)
	{
		if (_module is not { } module)
		{
			return;
		}

		try
		{
			await module.InvokeVoidAsync(identifier, args).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The page has gone
		}
		catch (Exception ex)
		{
			Logger.LogWarning(ex, "PDStudioDocumentTabs could not {What}", what);
		}
	}

	// A host's handler failing must not end the circuit: it is logged and the strip carries on
	private async Task RaiseAsync(Func<Task> callback, string what)
	{
		try
		{
			await callback().ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "PDStudioDocumentTabs' {What} handler failed", what);
		}
	}

	private Task ChooseAsync(string key) => RaiseAsync(() => Chosen.InvokeAsync(key), nameof(Chosen));

	private Task CloseAsync(string key)
		=> IsClosable(key) ? RaiseAsync(() => CloseRequested.InvokeAsync(key), nameof(CloseRequested)) : Task.CompletedTask;

	// A document the host says cannot be closed has no ×, and a middle-click on its tab asks nothing
	private bool IsClosable(string key)
	{
		var index = IndexOf(key);
		return index < 0 || _documents[index].CanClose;
	}

	private Task AddAsync() => IsAddRefused ? Task.CompletedTask : RaiseAsync(() => AddRequested.InvokeAsync(), nameof(AddRequested));

	/// <summary>
	/// Called by the strip's script when a tab is middle-clicked, which Blazor has no event for, to ask to close it.
	/// </summary>
	/// <param name="key">The key of the middle-clicked tab's document.</param>
	[JSInvokable]
	public Task OnMiddleClickAsync(string key) => _disposed ? Task.CompletedTask : CloseAsync(key);

	private Task OnContextMenuAsync(MouseEventArgs args, string key)
		=> RaiseAsync(() => ContextMenu.InvokeAsync(new PDStudioDocumentContextMenuEventArgs(key, args.ClientX, args.ClientY)), nameof(ContextMenu));

	private Task ScrollAsync(int direction) => RunOnModuleAsync("scrollBy", "scroll the tabs", _scroller, direction);

	// Arrow keys, Home and End choose another tab, and focus follows it
	private Task OnKeyDownAsync(KeyboardEventArgs args, string key)
	{
		var index = IndexOf(key);
		var target = args.Key switch
		{
			"ArrowLeft" => index - 1,
			"ArrowRight" => index + 1,
			"Home" => 0,
			"End" => _documents.Count - 1,
			"Enter" or " " => index,
			_ => -1
		};

		// The × is not a button, as a button inside a tab is nested interactive content, so Delete closes the tab by keyboard
		if (args.Key == "Delete")
		{
			return CloseAsync(key);
		}

		if (target < 0 || target >= _documents.Count)
		{
			return Task.CompletedTask;
		}

		_focusKey = _documents[target].Key;
		return ChooseAsync(_focusKey);
	}

	private void StartDrag(string key) => _dragging = key;

	private void EndDrag() => _dragging = null;

	private Task DropAsync(string key)
	{
		var dragging = _dragging;
		_dragging = null;
		return dragging is null || dragging == key
			? Task.CompletedTask
			: RaiseAsync(() => Moved.InvokeAsync(new PDStudioDocumentMovedEventArgs(dragging, IndexOf(key))), nameof(Moved));
	}

	private void StartRename(PDStudioDocument document)
	{
		if (!document.IsUntitled)
		{
			return;
		}

		_renaming = document.Key;
		_focusRename = true;
		RenameText = document.Title ?? string.Empty;
	}

	private Task OnRenameKeyDownAsync(KeyboardEventArgs args)
	{
		if (args.Key == "Escape")
		{
			_renaming = null;
			return Task.CompletedTask;
		}

		return args.Key == "Enter" ? FinishRenameAsync() : Task.CompletedTask;
	}

	// Enter and leaving the box both keep the name; a blank one changes nothing
	private Task FinishRenameAsync()
	{
		if (_renaming is not { } key)
		{
			return Task.CompletedTask;
		}

		_renaming = null;
		var title = RenameText.Trim();
		return title.Length == 0
			? Task.CompletedTask
			: RaiseAsync(() => Renamed.InvokeAsync(new PDStudioDocumentRenamedEventArgs(key, title)), nameof(Renamed));
	}

	private int IndexOf(string key)
	{
		for (var index = 0; index < _documents.Count; index++)
		{
			if (_documents[index].Key == key)
			{
				return index;
			}
		}

		return -1;
	}

	private bool IsChosen(PDStudioDocument document) => document.Key == ChosenKey;

	private string AriaSelected(PDStudioDocument document) => IsChosen(document) ? "true" : "false";

	private string TabCssClass(PDStudioDocument document)
		=> string.Join(' ', new[]
		{
			"pd-studio-doc-tab",
			IsChosen(document) ? "active" : null,
			document.IsUntitled ? "pd-studio-doc-tab-untitled" : null,
			document.IsUnsaved ? "pd-studio-doc-tab-unsaved" : null,
			document.CanClose ? null : "pd-studio-doc-tab-no-close"
		}.Where(cssClass => cssClass is not null).Concat(HostClassesOf(document)));

	// Split on any white space, so a blank or padded class adds no empty name
	private static string[] HostClassesOf(PDStudioDocument document)
		=> document.CssClass?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) ?? [];

	private string TabToolTip(PDStudioDocument document)
		=> string.Join('\n', new[]
		{
			document.ToolTip ?? document.Title,
			document.IsUnsaved ? Options.UnsavedDocumentToolTip : null,
			document.IsUntitled ? Options.RenameDocumentToolTip : null
		}.Where(line => !string.IsNullOrWhiteSpace(line)));

	private string CloseLabel(PDStudioDocument document) => $"{Options.CloseDocumentToolTip} {document.Title}";

	// Only while another document has the same title, as the hint is there to tell them apart
	private string? FolderHintOf(PDStudioDocument document)
		=> !string.IsNullOrWhiteSpace(document.Folder)
			&& _documents.Any(other => other.Key != document.Key && string.Equals(other.Title, document.Title, StringComparison.OrdinalIgnoreCase))
				? document.Folder
				: null;

	// The running pulse first, then the host's own dot, then the last run's
	private (string CssClass, string? ToolTip)? DotOf(PDStudioDocument document)
	{
		if (document.Key == RunningKey)
		{
			return ("pd-studio-doc-tab-dot pd-studio-doc-tab-dot-running", PDStudioDocumentList.Format(Options.RunningElsewhereToolTip, document.Title));
		}

		return (document.Badge ?? ResultBadges.GetValueOrDefault(document.Key)) is { } badge
			? (DotCssClass(badge), badge.ToolTip)
			: null;
	}

	private static string DotCssClass(PDStudioTabBadge badge)
		=> string.Join(' ', new[]
		{
			"pd-studio-doc-tab-dot",
			badge.Kind == PDStudioTabBadgeKind.Neutral ? null : $"pd-studio-doc-tab-dot-{badge.Kind.ToString().ToLowerInvariant()}",
			badge.CssClass
		}.Where(cssClass => !string.IsNullOrWhiteSpace(cssClass)));

	private string ArrowCssClass(IReadOnlyCollection<string> hidden)
		=> string.Join(' ', new[]
		{
			"pd-studio-doc-tabs-arrow",
			_documents.Any(document => document.IsUnsaved && hidden.Contains(document.Key)) ? "pd-studio-doc-tabs-arrow-unsaved" : null,
			HiddenRunningDocument(hidden) is null ? null : "pd-studio-doc-tabs-arrow-running"
		}.Where(cssClass => cssClass is not null));

	// The arrow names the running document while it is hidden on its side
	private string ArrowToolTip(IReadOnlyCollection<string> hidden, string toolTip)
		=> HiddenRunningDocument(hidden) is { } running
			? PDStudioDocumentList.Format(Options.HiddenRunningDocumentToolTip, toolTip, running.Title)
			: toolTip;

	// With the option on, the running document while its tab is hidden on one side
	private PDStudioDocument? HiddenRunningDocument(IReadOnlyCollection<string> hidden)
	{
		if (!Options.ShowRunningOnArrowsAndList || RunningKey is not { } key || !hidden.Contains(key))
		{
			return null;
		}

		var index = IndexOf(key);
		return index < 0 ? null : _documents[index];
	}

	private string StripCssClass => string.Join(' ', new[]
	{
		"pd-studio-doc-tabs",
		IsOverflowing ? "pd-studio-doc-tabs-overflowing" : null,
		Options.DocumentTabStyle == PDStudioDocumentTabStyle.Filled ? "pd-studio-doc-tabs-filled" : null,
		Options.ShowDocumentList ? "pd-studio-doc-tabs-with-list" : null,
		CssClass
	}.Where(cssClass => !string.IsNullOrWhiteSpace(cssClass)));

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		GC.SuppressFinalize(this);
		_disposed = true;
		await RunOnModuleAsync("dispose", "stop watching its tabs", _scroller).ConfigureAwait(false);
		_reference?.Dispose();
		if (_module is { } module)
		{
			try
			{
				await module.DisposeAsync().ConfigureAwait(false);
			}
			catch (JSDisconnectedException)
			{
				// The page has gone, and the module with it
			}
			catch (Exception ex)
			{
				Logger.LogDebug(ex, "PDStudioDocumentTabs could not release its script");
			}
		}
	}
}

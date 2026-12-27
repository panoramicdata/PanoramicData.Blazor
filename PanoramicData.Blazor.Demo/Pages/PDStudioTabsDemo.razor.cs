using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PanoramicData.Blazor.Demo.Services;
using PanoramicData.Blazor.Models.Monaco;
using System.Globalization;

namespace PanoramicData.Blazor.Demo.Pages;

/// <summary>
/// A host that owns its documents, as Report Studio does: it keeps the list, decides what each tab gesture does, and
/// lets PDStudio show the chosen document and keep each one's code and run output.
/// </summary>
public partial class PDStudioTabsDemo
{
	private const int _maxDocuments = 10;
	private const string _closeKey = "close";
	private const string _closeOthersKey = "close-others";
	private const string _closeAllKey = "close-all";

	private static readonly string _longQuery = BuildLongQuery();

	private readonly List<(DateTime Time, string Name, string Description)> _events = [];
	private readonly List<MenuItem> _tabMenuItems =
	[
		new MenuItem { Key = _closeKey, Text = "Close" },
		new MenuItem { Key = _closeOthersKey, Text = "Close Others" },
		new MenuItem { Key = _closeAllKey, Text = "Close All" }
	];

	private DemoStudioService? _studioService;
	private List<PDStudioDocument> _documents = CreateDocuments();
	private int _untitledCount;
	private string _notes = "Notes are written in the host's own editor, shown through EditorContent.\nChange them and this tab shows the unsaved dot.";
	private string? _tabMenuKey;
	private DemoColourTabsBy _colourTabsBy;
	private DemoMaxTabWidth _maxTabWidth;
	private bool _roundedMenus;
	private bool _endsOnRealResult;
	private int _runCount;
	private PDStudio? _studio;
	private PDStudioCursorPosition? _cursor;

	[Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

	[Inject] private IJSRuntime JSRuntime { get; set; } = null!;

	[Inject] private ILogger<PDStudioTabsDemo> Logger { get; set; } = null!;

	private DemoStudioService StudioService
		=> _studioService ??= new DemoStudioService(ServiceProvider.GetRequiredService<ILogger<DemoStudioService>>());

	private PDStudioOptions StudioOptions { get; } = new()
	{
		Language = "sql",
		IsLoggingVisible = true,
		DefaultLogLevel = LogLevel.Information,
		MainSplitSizes = [70.0, 30.0],

		// Under Slow.ncalc's ten seconds, so its run stops at the limit
		ExecutionTimeoutSeconds = 8,
		ShowNewButton = false
	};

	private string? ChosenKey { get; set; } = "settings-tickets";

	private PDContextMenu? _tabMenu;
	private PDConfirm? _closeConfirm;

	// @ref targets
	private PDStudio? Studio
	{
		get => _studio;
		set => _studio = value;
	}

	private PDContextMenu? TabMenu
	{
		get => _tabMenu;
		set => _tabMenu = value;
	}

	private PDConfirm? CloseConfirm
	{
		get => _closeConfirm;
		set => _closeConfirm = value;
	}

	// The studio only shows the lock: keeping a read-only document from being saved is the host's own rule
	private bool ChosenCanBeSaved => _documents.Find(d => d.Key == ChosenKey) is { IsUnsaved: true, IsReadOnly: false };

	// The page keeps at least one tab, so closing a lone Untitled tab with nothing typed in it would do nothing useful
	private IReadOnlyList<PDStudioDocument> StudioDocuments
	{
		get
		{
			IReadOnlyList<PDStudioDocument> documents = _documents is [{ IsUntitled: true, IsUnsaved: false } only] ? [only with { CanClose = false }] : _documents;
			return ColourTabsBy == DemoColourTabsBy.Kind ? [.. documents.Select(d => d with { CssClass = KindCssClassOf(d) })] : documents;
		}
	}

	// @bind targets, over fields so the analysers see them set
	private DemoColourTabsBy ColourTabsBy
	{
		get => _colourTabsBy;
		set => _colourTabsBy = value;
	}

	private DemoMaxTabWidth MaxTabWidth
	{
		get => _maxTabWidth;
		set => _maxTabWidth = value;
	}

	private bool RoundedMenus
	{
		get => _roundedMenus;
		set => _roundedMenus = value;
	}

	private bool EndsOnRealResult
	{
		get => _endsOnRealResult;
		set => _endsOnRealResult = value;
	}

	// A quick query goes straight from the old rows to the new; a longer one shows its message for at least half a second
	private bool SteadiesRunningMessage
	{
		get => StudioOptions.RunningMessageDelayMs > 0;
		set
		{
			StudioOptions.RunningMessageDelayMs = value ? 300 : 0;
			StudioOptions.RunningMessageMinimumMs = value ? 500 : 0;
		}
	}

	private bool ShowsRunningText
	{
		get => StudioOptions.ResultsRunningText is not null;
		set => StudioOptions.ResultsRunningText = value ? "Running the query" : null;
	}

	private int QueryMilliseconds
	{
		get => StudioService.QueryMilliseconds;
		set => StudioService.QueryMilliseconds = value;
	}

	// The host's own tab, which keeps the studio's time by asking it whether the running message shows
	private IReadOnlyList<PDStudioOutputTab> OutputTabs => [new("summary", "Summary", SummaryTab, "fas fa-chart-column", "A tab of the page's own, which follows the studio's running message")];

	private void OnExecutionStateChanged(bool isExecuting)
	{
		if (!isExecuting)
		{
			_runCount++;
		}
	}

	private void OnRunningMessageShownChanged(bool isShown)
		=> AddEvent("RunningMessageShownChanged", isShown ? "The running message shows" : "The running message has gone");

	// Messages lines go to the server log at Information at most, so a run's errors raise no alert there
	private bool CapsServerLog
	{
		get => StudioOptions.MessagesServerLogMaxLevel is not null;
		set => StudioOptions.MessagesServerLogMaxLevel = value ? LogLevel.Information : null;
	}

	// The demo service says how each run went, so a failed run ends on its own error line rather than a green one
	private Func<PDStudioRunOutcome?>? RunOutcome => EndsOnRealResult ? () => _studioService?.LastRunOutcome : null;

	// PDContextMenu's settings, set once around the studio and the page's own tab menu, style that menu and the open tabs list
	private string MenusCssClass => RoundedMenus ? "pd-studio-tabs-demo-menus pd-studio-tabs-demo-rounded-menus" : "pd-studio-tabs-demo-menus";

	// The maximum tab width is a CSS setting, so the page sets it through a class on the studio's container
	private string ContainerCssClass => MaxTabWidth switch
	{
		DemoMaxTabWidth.Narrow => "pd-studio-tabs-demo-container pd-studio-tabs-demo-max-width-10",
		DemoMaxTabWidth.Wide => "pd-studio-tabs-demo-container pd-studio-tabs-demo-max-width-16",
		_ => "pd-studio-tabs-demo-container"
	};

	// Each kind's class sets its bar's colour in the page's own stylesheet
	private static string KindCssClassOf(PDStudioDocument document) => document.Language switch
	{
		"sql" => "pd-studio-tabs-demo-kind-sql",
		"ncalc" => "pd-studio-tabs-demo-kind-ncalc",
		_ => "pd-studio-tabs-demo-kind-notes"
	};

	// The host's own limit, given to the studio so + is greyed with the reason while it holds
	private string? AddRefusal
		=> _documents.Count >= _maxDocuments ? $"You have {_maxDocuments} tabs open. Close one to open another." : null;

	private string Notes
	{
		get => _notes;
		set
		{
			_notes = value;
			MarkUnsaved("notes");
		}
	}

	private static List<PDStudioDocument> CreateDocuments()
	{
		List<PDStudioDocument> documents =
		[
			SqlDocument("settings-tickets", "Settings.sql", "Ticket Summary", "-- The same name as the next tab, so each shows its folder\nSELECT Name, SUM(Total) AS Total\nFROM Tickets\nGROUP BY Name"),
			SqlDocument("settings-devices", "Settings.sql", "Device Summary", "-- Read-only, so its tab shows a lock and Save stays greyed\nSELECT * FROM Devices") with { IsReadOnly = true },
			SqlDocument("long", "Long Query.sql", null, _longQuery),
			SqlDocument("long-name", "QuarterlyServiceDeskTicketVolumesByCustomerPriorityAndBreach.sql", "Reports", "-- A long name with no spaces, read-only and unsaved: at a maximum tab width it ends in an ellipsis\nSELECT Customer, Priority, COUNT(*) AS Tickets\nFROM Tickets\nGROUP BY Customer, Priority") with { IsReadOnly = true, IsUnsaved = true },
			SqlDocument("readings", "Readings.sql", "Reports", "-- 10,000 rows: run it, choose another tab, then come back to it.\n-- Tick Virtualize Result Rows above to draw only the rows in view.\nSELECT Id, Device, Site, Reading, Recorded\nFROM Readings"),
			new("broken", "Broken.ncalc") { ToolTip = "Runs and fails, so its tab shows a red dot", IconCssClass = "fas fa-calculator", Language = "ncalc", InitialCode = "1 +" },
			new("slow", "Slow.ncalc") { ToolTip = "Runs for eight seconds, then stops at the time limit", IconCssClass = "fas fa-calculator", Language = "ncalc", InitialCode = "sleep(10)" },
			new("notes", "Notes") { ToolTip = "Edited in the host's own editor", IconCssClass = "fas fa-sticky-note", Language = "plaintext", UsesCodeEditor = false }
		];
		return documents;
	}

	private static PDStudioDocument SqlDocument(string key, string title, string? folder, string code)
	{
		var path = folder is null ? $"/Library/{title}" : $"/Library/{folder}/{title}";
		return new(key, title) { Folder = folder, ToolTip = path, IconCssClass = "fas fa-file-code", Language = "sql", InitialCode = code };
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender && await IsDarkThemeAsync())
		{
			StudioOptions.Theme = "vs-dark";
			StateHasChanged();
		}
	}

	// The code editor and results follow the site's theme, as the Notes editor does through Bootstrap
	private async Task<bool> IsDarkThemeAsync()
	{
		try
		{
			await using var module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./_content/PanoramicData.Blazor.Demo/Pages/PDStudioTabsDemo.razor.js");
			return await module.InvokeAsync<bool>("isDarkTheme");
		}
		catch (JSDisconnectedException)
		{
			return false;
		}
		catch (Exception ex) when (ex is JSException or TaskCanceledException)
		{
			Logger.LogWarning(ex, "Could not read the site's theme, so the editor stays light");
			return false;
		}
	}

	private static string BuildLongQuery()
	{
		var columns = Enumerable.Range(1, 120)
			.Select(n => string.Format(CultureInfo.InvariantCulture, "\tc.Column{0:000} AS [Column {0}],", n));
		return "-- Long enough to scroll: each tab keeps its own place and cursor\nSELECT\n"
			+ string.Join('\n', columns)
			+ "\n\tc.Id\nFROM Customers c";
	}

	private static void RegisterLanguages(List<Language> languages) => languages.Add(new Language { Id = "ncalc" });

	private void AddEvent(string name, string description)
	{
		_events.Add((DateTime.Now, name, description));
		while (_events.Count > 12)
		{
			_events.RemoveAt(0);
		}
	}

	private string TitleOf(string key) => _documents.Find(d => d.Key == key)?.Title ?? key;

	private void Replace(string key, Func<PDStudioDocument, PDStudioDocument> change)
	{
		var index = _documents.FindIndex(d => d.Key == key);
		if (index >= 0)
		{
			_documents = [.. _documents];
			_documents[index] = change(_documents[index]);
		}
	}

	private void MarkUnsaved(string key) => Replace(key, document => document.IsUnsaved ? document : document with { IsUnsaved = true });

	private void OnChosenKeyChanged() => AddEvent("ChosenDocumentKeyChanged", TitleOf(ChosenKey ?? string.Empty));

	// Not added to Recent Events, which every move would fill
	private void OnCursorPositionChanged(PDStudioCursorPosition? position) => _cursor = position;

	// As a code editor's status bar shows it; nothing while Notes shows in the host's own editor
	private string CursorText => _cursor switch
	{
		null => string.Empty,
		{ SelectionLength: > 0 } => string.Create(CultureInfo.InvariantCulture, $"Ln {_cursor.LineNumber}, Col {_cursor.Column} ({_cursor.SelectionLength} selected)"),
		_ => string.Create(CultureInfo.InvariantCulture, $"Ln {_cursor.LineNumber}, Col {_cursor.Column}")
	};

	private void OnDocumentCodeChanged(PDStudioDocumentCodeChangedEventArgs change)
	{
		if (_documents.Find(d => d.Key == change.Key) is { IsUnsaved: false })
		{
			AddEvent("DocumentCodeChanged", $"{TitleOf(change.Key)} now has unsaved changes");
		}

		MarkUnsaved(change.Key);
	}

	private void SaveChosen()
	{
		if (ChosenKey is { } key)
		{
			Replace(key, document => document with { IsUnsaved = false });
			AddEvent("Save", $"{TitleOf(key)} saved (the demo keeps it in memory)");
		}
	}

	// The host still checks its own limit: the strip's refusal only greys +
	private void AddDocument()
	{
		if (AddRefusal is not null)
		{
			AddEvent("DocumentAddRequested", "Refused: the demo's limit is reached");
			return;
		}

		_untitledCount++;
		var key = $"untitled-{_untitledCount}";
		_documents = [.. _documents, new PDStudioDocument(key, $"Untitled {_untitledCount}")
		{
			IsUntitled = true,
			IconCssClass = "fas fa-file-code",
			Language = "sql",
			InitialCode = "SELECT 1"
		}];
		ChosenKey = key;
		AddEvent("DocumentAddRequested", $"Untitled {_untitledCount} added");
	}

	private Task CloseDocumentAsync(string key) => CloseDocumentsAsync([key]);

	// Asks once when any document closing has unsaved changes, then chooses the tab before the chosen one if it went
	private async Task CloseDocumentsAsync(IReadOnlyCollection<string> requested)
	{
		// The page's own menu leaves alone a tab that cannot be closed, as the strip does
		var keys = StudioDocuments.Where(d => d.CanClose && requested.Contains(d.Key)).Select(d => d.Key).ToHashSet();
		var closing = _documents.Where(d => keys.Contains(d.Key)).ToList();
		if (closing.Count == 0 || !await ConfirmCloseAsync(closing))
		{
			return;
		}

		var chosenIndex = _documents.FindIndex(d => d.Key == ChosenKey);
		_documents = [.. _documents.Where(d => !keys.Contains(d.Key))];
		AddEvent("DocumentCloseRequested", string.Join(", ", closing.Select(d => d.Title)) + " closed");
		if (_documents.Count == 0)
		{
			AddDocument();
			return;
		}

		if (ChosenKey is null || keys.Contains(ChosenKey))
		{
			ChosenKey = _documents[Math.Clamp(chosenIndex - 1, 0, _documents.Count - 1)].Key;
		}
	}

	private async Task<bool> ConfirmCloseAsync(List<PDStudioDocument> closing)
	{
		var unsaved = closing.Where(d => d.IsUnsaved).ToList();
		if (unsaved.Count == 0 || CloseConfirm is null)
		{
			return true;
		}

		var message = unsaved.Count == 1
			? $"{unsaved[0].Title} has unsaved changes. Close it anyway?"
			: $"{unsaved.Count} tabs have unsaved changes. Close them anyway?";
		return await CloseConfirm.ShowAndWaitResultAsync(message) == PDConfirm.Outcomes.Yes;
	}

	private void RenameDocument(PDStudioDocumentRenamedEventArgs rename)
	{
		AddEvent("DocumentRenamed", $"{TitleOf(rename.Key)} is now {rename.Title}");
		Replace(rename.Key, document => document with { Title = rename.Title });
	}

	private void MoveDocument(PDStudioDocumentMovedEventArgs move)
	{
		var index = _documents.FindIndex(d => d.Key == move.Key);
		if (index < 0)
		{
			return;
		}

		var documents = new List<PDStudioDocument>(_documents);
		var document = documents[index];
		documents.RemoveAt(index);
		documents.Insert(Math.Clamp(move.ToIndex, 0, documents.Count), document);
		_documents = documents;
		AddEvent("DocumentMoved", $"{document.Title} moved to place {move.ToIndex + 1}");
	}

	private async Task ShowTabMenuAsync(PDStudioDocumentContextMenuEventArgs args)
	{
		_tabMenuKey = args.Key;
		if (TabMenu is not null)
		{
			await TabMenu.ShowAsync(args.ClientX, args.ClientY);
		}
	}

	private enum DemoColourTabsBy
	{
		None,
		Kind
	}

	private enum DemoMaxTabWidth
	{
		None,
		Narrow,
		Wide
	}

	private Task OnTabMenuClickAsync(MenuItem item)
	{
		if (_tabMenuKey is not { } key)
		{
			return Task.CompletedTask;
		}

		AddEvent("DocumentContextMenu", $"{item.Text} on {TitleOf(key)}");
		return item.Key switch
		{
			_closeKey => CloseDocumentsAsync([key]),
			_closeOthersKey => CloseDocumentsAsync([.. _documents.Where(d => d.Key != key).Select(d => d.Key)]),
			_closeAllKey => CloseDocumentsAsync([.. _documents.Select(d => d.Key)]),
			_ => Task.CompletedTask
		};
	}
}

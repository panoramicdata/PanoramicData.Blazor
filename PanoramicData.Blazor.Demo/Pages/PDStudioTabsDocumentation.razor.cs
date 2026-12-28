namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDStudioTabsDocumentation
{
	private int _lookUntitled = 1;

	private List<PDStudioDocument> _lookDocuments =
	[
		new("main", "Main.rmscript") { IconCssClass = "fas fa-file-code", CssClass = "doc-kind-script" },
		new("nightly", "Nightly.run.rmscript") { IconCssClass = "fas fa-play", CssClass = "doc-kind-run", IsUnsaved = true },
		new("template", "CustomerQuarterlyServiceReviewTemplate.docx") { IconCssClass = "fas fa-file-word", CssClass = "doc-kind-word", IsReadOnly = true },
		new("untitled-1", "Untitled 1") { IconCssClass = "fas fa-file-code", IsUntitled = true }
	];

	private PDStudioOptions LookOptions { get; } = new()
	{
		DocumentTabStyle = PDStudioDocumentTabStyle.Filled,
		ShowDocumentList = true
	};

	private string? LookChosenKey { get; set; } = "main";

	private string LookChosenTitle => _lookDocuments.Find(d => d.Key == LookChosenKey)?.Title ?? string.Empty;

	private string LookCode { get; } = """
		<PDStudio Options="@_options" Documents="@_documents" ... />

		@code {
		    private readonly PDStudioOptions _options = new()
		    {
		        DocumentTabStyle = PDStudioDocumentTabStyle.Filled,
		        ShowDocumentList = true
		    };

		    // A class per kind of document colours its tab's bar
		    private List<PDStudioDocument> _documents =
		    [
		        new("main", "Main.rmscript") { CssClass = "doc-kind-script" },
		        new("nightly", "Nightly.run.rmscript") { CssClass = "doc-kind-run" }
		    ];
		}

		/* In the page's stylesheet */
		.my-studio {
		    --pd-studio-doc-tab-max-width: 10rem;
		}

		.my-studio ::deep .doc-kind-script {
		    --pd-studio-doc-tab-bar-color: var(--bs-indigo);
		}

		.my-studio ::deep .doc-kind-run {
		    --pd-studio-doc-tab-bar-color: var(--bs-teal);
		}
		""";

	private string RunOutcomeCode { get; } = """
		<PDStudio StudioService="@_service"
		          Options="@_options"
		          RunOutcome="@RunOutcome" ... />

		@code {
		    private readonly PDStudioOptions _options = new()
		    {
		        ShowRunningOnArrowsAndList = true,
		        MessagesBadgeCountsProblemsOnly = true,

		        // A user's own macro errors are no alert: written to the server log as information
		        MessagesServerLogMaxLevel = LogLevel.Information
		    };

		    // Asked once a run returns; null keeps the studio's own line
		    private PDStudioRunOutcome? RunOutcome() => _service.LastResult switch
		    {
		        RunResult.MacroErrors => new(PDStudioTabBadgeKind.Error, $"Finished with macro errors, {_service.MacroCount} macros"),
		        RunResult.Warnings => new(PDStudioTabBadgeKind.Warning, $"Finished with warnings, {_service.MacroCount} macros"),

		        // The service has written why, through its Log events, so no line of the studio's own
		        RunResult.Failed => new(PDStudioTabBadgeKind.Error, null),
		        _ => null
		    };
		}
		""";

	private string RunningMessageCode { get; } = """
		<PDStudio @ref="Studio"
		          StudioService="@_service"
		          Options="@_options"
		          OutputTabs="@OutputTabs" ... />

		@code {
		    private readonly PDStudioOptions _options = new()
		    {
		        RunningMessageDelayMs = 300,
		        RunningMessageMinimumMs = 500
		    };

		    private PDStudio? Studio { get; set; }

		    private IReadOnlyList<PDStudioOutputTab> OutputTabs => [new("summary", "Summary", SummaryTab)];

		    private RenderFragment SummaryTab =>
		        @<div>
		            @if (Studio is { IsRunningMessageShown: true })
		            {
		                <text>Running the query</text>
		            }
		            else if (Studio?.ResultSet is { } results)
		            {
		                @results.RowCountText
		            }
		        </div>;
		}
		""";

	private void ChooseLookDocument(string key) => LookChosenKey = key;

	private void CloseLookDocument(string key)
	{
		var index = _lookDocuments.FindIndex(d => d.Key == key);
		_lookDocuments = [.. _lookDocuments.Where(d => d.Key != key)];
		if (key == LookChosenKey && _lookDocuments.Count > 0)
		{
			LookChosenKey = _lookDocuments[Math.Clamp(index - 1, 0, _lookDocuments.Count - 1)].Key;
		}
	}

	private void AddLookDocument()
	{
		var key = $"untitled-{++_lookUntitled}";
		_lookDocuments = [.. _lookDocuments, new(key, $"Untitled {_lookUntitled}") { IconCssClass = "fas fa-file-code", IsUntitled = true }];
		LookChosenKey = key;
	}

	private string ExampleCode { get; } = """
		<PDStudio StudioService="@StudioService"
		          Documents="@_documents"
		          @bind-ChosenDocumentKey="_chosenKey"
		          DocumentAddRequested="AddDocument"
		          DocumentCloseRequested="CloseDocument"
		          DocumentCodeChanged="OnCodeChanged" />

		@code {
		    private List<PDStudioDocument> _documents =
		    [
		        new("a", "First.sql") { Language = "sql", InitialCode = "SELECT 1" },
		        new("b", "Second.sql") { Language = "sql", InitialCode = "SELECT 2" }
		    ];

		    private string? _chosenKey = "a";
		    private int _untitled;

		    private void AddDocument()
		    {
		        var key = Guid.NewGuid().ToString();
		        _documents = [.. _documents, new(key, $"Untitled {++_untitled}") { IsUntitled = true }];
		        _chosenKey = key;
		    }

		    private void CloseDocument(string key)
		        => _documents = [.. _documents.Where(d => d.Key != key)];

		    // Mark the document unsaved: records are replaced, never changed
		    private void OnCodeChanged(PDStudioDocumentCodeChangedEventArgs change)
		        => _documents = [.. _documents.Select(d => d.Key == change.Key ? d with { IsUnsaved = true } : d)];
		}
		""";
}

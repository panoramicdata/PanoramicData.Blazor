using PanoramicData.Blazor.Screenplay;

namespace PanoramicData.Blazor;

/// <summary>
/// A component for writing plays and screenplays with flow, in Fountain. It is built from PDStudio's parts: a splitter,
/// an outline and cast panel, document tabs, a code editor with a <c>fountain</c> language (a plain text area with a
/// keyboard bar on a phone), a preview or history pane and a toolbar. The keystroke grammar runs in the browser. The
/// component keeps nothing itself: the host gives it the scripts, the cast, the abbreviations and, optionally, history and
/// printing.
/// </summary>
public partial class PDScreenplayStudio : JSModuleComponentBase
{
	private static int _sequence;
	private DotNetObjectReference<PDScreenplayStudio>? _reference;
	private bool _attached;
	private bool _phone;
	private bool _larger;
	private bool _dyslexia;
	private bool _contrast;

	/// <summary>Gets or sets where the scripts are read and written.</summary>
	[Parameter, EditorRequired] public IScreenplayDocumentSource DocumentSource { get; set; } = null!;

	/// <summary>Gets or sets where the cast is read and changed.</summary>
	[Parameter, EditorRequired] public IScreenplayCastSource CastSource { get; set; } = null!;

	/// <summary>Gets or sets where the direction abbreviations and convention are read and saved.</summary>
	[Parameter, EditorRequired] public IScreenplayAbbreviations Abbreviations { get; set; } = null!;

	/// <summary>Gets or sets the scripts' history; the history pane shows only when one is given.</summary>
	[Parameter] public IScreenplayHistory? History { get; set; }

	/// <summary>Gets or sets the printing of scripts as PDFs; without one, the preview pane shows the component's own formatted preview.</summary>
	[Parameter] public IScreenplayPreview? Preview { get; set; }

	/// <summary>Gets or sets the open scripts, shown as tabs. With none, the component shows the script <see cref="ChosenKey"/> names.</summary>
	[Parameter] public IReadOnlyList<PDStudioDocument> Documents { get; set; } = [];

	/// <summary>Gets or sets the key of the script shown; null for the first of <see cref="Documents"/>.</summary>
	[Parameter] public string? ChosenKey { get; set; }

	/// <summary>Raised when the user chooses another script's tab.</summary>
	[Parameter] public EventCallback<string> ChosenKeyChanged { get; set; }

	/// <summary>Raised when the user asks to close a script's tab.</summary>
	[Parameter] public EventCallback<string> DocumentCloseRequested { get; set; }

	/// <summary>Raised when the user asks for a new script's tab.</summary>
	[Parameter] public EventCallback DocumentAddRequested { get; set; }

	/// <summary>
	/// Gets or sets the host's own toolbar items, such as its File menu, shown before the component's own. The component has
	/// no storage, so opening and saving files are the host's.
	/// </summary>
	[Parameter] public RenderFragment? ToolbarContent { get; set; }

	/// <summary>Gets or sets whether the toolbar offers the writing commands of <see cref="ScreenplayCommand"/>; true by default.</summary>
	[Parameter] public bool ShowCommands { get; set; } = true;

	/// <summary>
	/// Raised after changes are sent to the host: once they are saved, when the host failed to apply its
	/// changes (the component keeps them, and the host can mark the script's tab unsaved), and on a conflict.
	/// </summary>
	[Parameter] public EventCallback<ScreenplaySaveEventArgs> SaveStateChanged { get; set; }

	/// <summary>Gets or sets which editing surface is shown; Auto chooses the text area on phones.</summary>
	[Parameter] public ScreenplaySurface Surface { get; set; }

	/// <summary>Gets or sets the code editor's theme, such as <c>vs-dark</c>; empty for the default.</summary>
	[Parameter] public string EditorTheme { get; set; } = string.Empty;

	/// <summary>Gets or sets classes added to the component.</summary>
	[Parameter] public string? CssClass { get; set; }

	/// <summary>Gets or sets the component's id, which its parts' ids start with.</summary>
	[Parameter] public string Id { get; set; } = $"pd-screenplay-{Interlocked.Increment(ref _sequence)}";

	/// <inheritdoc />
	protected override string ModulePath => "./_content/PanoramicData.Blazor/PDScreenplayStudio.razor.js";

	/// <summary>Gets the key of the script shown.</summary>
	public string CurrentKey => _chosenKey ?? ChosenKey ?? (Documents.Count > 0 ? Documents[0].Key : string.Empty);

	/// <summary>Gets whether the last changes to the script shown could not be saved by the host, and are kept to be sent again.</summary>
	public bool HasUnsavedChanges => _unsaved.ContainsKey(EditedKey);

	/// <summary>Gets whether the script is read-only, because someone else holds the pen or a conflict is waiting.</summary>
	public bool IsReadOnly => _penHolder is not null || _conflict is not null;

	private bool IsPhone => Surface == ScreenplaySurface.Phone || (Surface == ScreenplaySurface.Auto && _phone);

	private string MonacoTheme => _contrast ? "hc-black" : EditorTheme;

	private string ReadingCssClass => string.Join(' ', new[]
	{
		_larger ? "pd-screenplay-larger" : null,
		_dyslexia ? "pd-screenplay-dyslexia" : null,
		_contrast ? "pd-screenplay-contrast" : null,
		IsPhone ? "pd-screenplay-phone" : null
	}.OfType<string>());

	private static string ToggleCssClass(bool on) => on ? "btn-primary" : "btn-secondary";

	private Task ToggleReadingAsync(ReadingToggle toggle)
	{
		if (toggle == ReadingToggle.Larger)
		{
			_larger = !_larger;
		}
		else if (toggle == ReadingToggle.Dyslexia)
		{
			_dyslexia = !_dyslexia;
		}
		else
		{
			_contrast = !_contrast;
		}

		return CallAsync("setReading", new { larger = _larger, dyslexia = _dyslexia, contrast = _contrast, theme = MonacoTheme });
	}

	/// <inheritdoc />
	protected override void OnInitialized()
	{
		_reference = DotNetObjectReference.Create(this);
		DocumentSource.RemoteChanged += OnRemoteChanged;
	}

	/// <inheritdoc />
	protected override async Task OnModuleLoadedAsync(bool firstRender)
	{
		if (Surface == ScreenplaySurface.Auto && Module is not null)
		{
			try
			{
				_phone = await Module.InvokeAsync<bool>("isPhone").ConfigureAwait(true);
			}
			catch (JSException)
			{
				_phone = false;
			}
		}

		StateHasChanged();
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderWithModuleAsync(bool firstRender)
	{
		if (_attached || Module is null || (firstRender && Surface == ScreenplaySurface.Auto))
		{
			return;
		}

		// Set before the call, so that renders while the editor starts do not attach it again
		_attached = true;
		_attached = await AttachAsync(Module).ConfigureAwait(true);
		if (_attached)
		{
			await SendDocumentAsync().ConfigureAwait(true);
		}
	}

	// Starts the editor in the browser: the code editor, or the phone's text area, which it finds in the component
	private async Task<bool> AttachAsync(IJSObjectReference module)
	{
		try
		{
			await module.InvokeVoidAsync("attach", Id, _reference, new
			{
				editorId = IsPhone ? null : $"{Id}-editor",
				theme = MonacoTheme
			}).ConfigureAwait(true);
			return true;
		}
		catch (JSException)
		{
			return false;
		}
	}

	private async Task CallAsync(string identifier, params object?[] arguments)
	{
		if (Module is not null && _attached)
		{
			try
			{
				await Module.InvokeVoidAsync(identifier, [Id, .. arguments]).ConfigureAwait(true);
			}
			catch (Exception ex) when (ex is JSDisconnectedException or JSException)
			{
				// The page has gone
			}
		}
	}

	private Task GoToLineAsync(int line) => CallAsync("revealLine", line);

	private Task BarAsync(string action) => CallAsync("bar", action);

	private static void InitializeEditorOptions(StandaloneEditorConstructionOptions options)
	{
		options.WordWrap = "on";
		options.Minimap = new EditorMinimapOptions { Enabled = false };
		options.LineNumbers = "off";
		options.AutoClosingBrackets = "never";
		options.AutoClosingQuotes = "never";
		options.AutoIndent = "none";
		options.QuickSuggestions = new QuickSuggestionsOptions { Comments = "off", Other = "off", Strings = "off" };
		options.Folding = true;
		options.AriaLabel = "Script";
	}

	/// <inheritdoc />
	public override async ValueTask DisposeAsync()
	{
		DocumentSource.RemoteChanged -= OnRemoteChanged;
		await DetachAsync().ConfigureAwait(true);
		_reference?.Dispose();
		await base.DisposeAsync().ConfigureAwait(true);
		GC.SuppressFinalize(this);
	}
}
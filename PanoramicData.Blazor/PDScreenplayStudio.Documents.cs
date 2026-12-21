using PanoramicData.Blazor.Screenplay;

namespace PanoramicData.Blazor;

public partial class PDScreenplayStudio
{
	private readonly SemaphoreSlim _sending = new(1, 1);
	private string? _loadedKey;
	private string? _chosenKey;
	private string? _chosenParameter;
	private string _text = string.Empty;
	private long _version;
	private string? _penHolder;
	private ScreenplaySnapshot? _conflict;
	private List<ScreenplayOutlineItem> _outline = [];
	private string _previewHtml = string.Empty;
	private IReadOnlyList<ScreenplayCharacter> _characters = [];
	private List<ScreenplayCastLine> _cast = [];
	private ScreenplayAbbreviationSet _abbreviations = ScreenplayAbbreviationSet.Defaults;
	private readonly Dictionary<string, List<ScreenplayTextChange>> _unsaved = [];
	private HashSet<string> _knownKeys = [];
	private string? _shownKey;

	/// <summary>Gets what the component last did with the script, such as "Saved".</summary>
	public string SaveStatus { get; private set; } = string.Empty;

	/// <summary>Gets the script's text as the component last saved or received it.</summary>
	public string Text => _text;

	// The script whose text the editor holds, which is the one saved to, until the next one is loaded
	private string EditedKey => _loadedKey ?? CurrentKey;

	/// <inheritdoc />
	protected override async Task OnParametersSetAsync()
	{
		await ForgetClosedAsync().ConfigureAwait(true);
		if (ChosenKey != _chosenParameter)
		{
			_chosenParameter = ChosenKey;
			_chosenKey = null;
		}

		if (CurrentKey != _loadedKey)
		{
			await LoadAsync().ConfigureAwait(true);
		}
	}

	// Lets the editor drop what it holds for scripts the host closed
	private async Task ForgetClosedAsync()
	{
		var keys = Documents.Select(document => document.Key).ToHashSet();
		foreach (var closed in _knownKeys.Except(keys))
		{
			_unsaved.Remove(closed);
			_shownKey = _shownKey == closed ? null : _shownKey;
			await CallAsync("forgetDocument", closed).ConfigureAwait(true);
		}

		_knownKeys = keys;
	}

	private async Task LoadAsync()
	{
		// What the previous script's editor had not yet sent is saved to that script, before this one's key replaces its own
		await SaveUnsentAsync("flushPending").ConfigureAwait(true);
		var key = CurrentKey;
		_loadedKey = key;
		var snapshot = await DocumentSource.LoadAsync(key, CancellationToken.None).ConfigureAwait(true);
		snapshot = WithUnsaved(key, snapshot);
		_characters = await CastSource.GetCastAsync(key, CancellationToken.None).ConfigureAwait(true);
		_abbreviations = await Abbreviations.GetAsync(key, CancellationToken.None).ConfigureAwait(true);
		ResetDirectionsEditor();
		_conflict = null;
		_historyText = null;
		_timeline = History is null ? [] : await History.GetTimelineAsync(key, CancellationToken.None).ConfigureAwait(true);
		Show(snapshot);
		SaveStatus = string.Empty;
		await SendDocumentAsync().ConfigureAwait(true);
		await RetrySaveAsync().ConfigureAwait(true);
	}

	// A script's changes the host failed to save are put back on what it has, so they are still in the tab when it is chosen again
	private ScreenplaySnapshot WithUnsaved(string key, ScreenplaySnapshot snapshot)
		=> _unsaved.TryGetValue(key, out var waiting) ? snapshot with { Text = Apply(snapshot.Text, waiting) } : snapshot;

	private static string Apply(string text, IEnumerable<ScreenplayTextChange> changes)
		=> changes.Aggregate(text, (current, change) => change.Apply(current));

	private void Show(ScreenplaySnapshot snapshot)
	{
		_text = snapshot.Text;
		_version = snapshot.Version;
		_penHolder = snapshot.PenHolder;
		Read();
	}

	private void Read()
	{
		var paragraphs = ScreenplayText.Paragraphs(_text);
		_outline = ScreenplayReading.Outline(paragraphs);
		_cast = ScreenplayReading.Cast(paragraphs, _characters);
		_previewHtml = ScreenplayPreviewWriter.Write(_text);
	}

	private async Task SendDocumentAsync()
	{
		await CallAsync("setContext", FlowContext()).ConfigureAwait(true);

		// Another script goes into an editor model of its own, so each keeps its text, caret and undo history
		if (_attached && _shownKey != _loadedKey)
		{
			_shownKey = _loadedKey;
			await CallAsync("openDocument", _loadedKey, _text).ConfigureAwait(true);
		}
		else
		{
			await CallAsync("setDocument", _text).ConfigureAwait(true);
		}

		await CallAsync("setReadOnly", IsReadOnly).ConfigureAwait(true);
	}

	private object FlowContext() => new
	{
		cast = _characters.Select(character => new { name = character.Name, shortName = character.ShortName }),
		convention = _abbreviations.Convention.ToString(),
		abbreviations = _abbreviations.Entries.Select(entry => new
		{
			abbreviation = entry.Abbreviation,
			name = entry.Name,
			modern = entry.Modern,
			classic = entry.Classic,
			asksWho = entry.AsksWho,
			whoFirst = entry.WhoFirst.ToString()
		})
	};

	/// <summary>Takes the text changes the editor made, and saves them.</summary>
	/// <param name="changes">The changes, in order.</param>
	[JSInvokable]
	public Task OnChangesAsync(ScreenplayTextChange[] changes) => SaveAsync(changes ?? []);

	private Task RetrySaveAsync() => SaveAsync([]);

	// Saves changes, with any the host failed to save before them. A host that throws leaves the changes in the editor and here.
	private async Task SaveAsync(IReadOnlyList<ScreenplayTextChange> changes)
	{
		var key = EditedKey;
		ScreenplaySaveEventArgs? report;
		await _sending.WaitAsync().ConfigureAwait(true);
		try
		{
			// What failed before is read only now, inside the lock, so a save that overlapped this one has settled it: no edit is
			// dropped and none is sent twice
			report = await SendPendingAsync(key, changes).ConfigureAwait(true);
		}
		finally
		{
			_sending.Release();
		}

		if (report is null)
		{
			return;
		}

		// Reported after the save, so that a host's handler can call the component without waiting for it
		await SaveStateChanged.InvokeAsync(report).ConfigureAwait(true);
		if (_conflict is not null)
		{
			await CallAsync("setReadOnly", true).ConfigureAwait(true);
		}

		StateHasChanged();
	}

	private async Task<ScreenplaySaveEventArgs?> SendPendingAsync(string key, IReadOnlyList<ScreenplayTextChange> changes)
	{
		var waiting = _unsaved.GetValueOrDefault(key) ?? [];
		if ((changes.Count == 0 && waiting.Count == 0) || IsReadOnly)
		{
			return null;
		}

		if (key == EditedKey)
		{
			_text = Apply(_text, changes);
		}

		return await SendAsync(key, [.. waiting, .. changes]).ConfigureAwait(true);
	}

	private async Task<ScreenplaySaveEventArgs> SendAsync(string key, IReadOnlyList<ScreenplayTextChange> outgoing)
	{
		SaveStatus = "Saving…";
		ScreenplaySaveEventArgs report;
		try
		{
			var result = await DocumentSource.ApplyAsync(key, _version, outgoing, CancellationToken.None).ConfigureAwait(true);
			_unsaved.Remove(key);
			_version = result.Version;
			_conflict = result.Current;
			SaveStatus = result.IsConflict ? "Not saved" : "Saved";
			report = new ScreenplaySaveEventArgs(key, result.IsConflict ? ScreenplaySaveState.Conflict : ScreenplaySaveState.Saved);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			_unsaved[key] = [.. outgoing];
			SaveStatus = "Save failed";
			report = new ScreenplaySaveEventArgs(key, ScreenplaySaveState.Failed) { Error = ex };
		}

		Read();
		return report;
	}

	/// <summary>
	/// Gets the script shown as written, after saving the changes the editor has not yet sent to the host, such as for a host's
	/// Download Fountain. <see cref="Text"/> may lack the last second's typing.
	/// </summary>
	/// <returns>The Fountain text.</returns>
	public async Task<string> GetTextAsync()
	{
		await SaveUnsentAsync("flushPending").ConfigureAwait(true);
		return _text;
	}

	/// <summary>
	/// Runs a writing command on the script shown, as one change so that one undo removes it. Nothing happens while the script
	/// is read-only.
	/// </summary>
	/// <param name="command">The command.</param>
	/// <returns>A task that completes when the editor has run the command.</returns>
	public Task ExecuteAsync(ScreenplayCommand command) => ExecuteAsync(command, null);

	/// <summary>
	/// Runs a writing command on the script shown, with an argument, as one change so that one undo removes it. Nothing happens
	/// while the script is read-only.
	/// </summary>
	/// <param name="command">The command.</param>
	/// <param name="argument">The command's argument: for <see cref="ScreenplayCommand.NewCharacter"/>, the character's name.</param>
	/// <returns>A task that completes when the editor has run the command.</returns>
	public Task ExecuteAsync(ScreenplayCommand command, string? argument)
		=> IsReadOnly ? Task.CompletedTask : CallAsync("command", command.ToString(), argument);

	private async Task ReloadAfterConflictAsync()
	{
		var snapshot = _conflict ?? await DocumentSource.LoadAsync(CurrentKey, CancellationToken.None).ConfigureAwait(true);
		_conflict = null;
		Show(snapshot);
		SaveStatus = string.Empty;
		await SendDocumentAsync().ConfigureAwait(true);
	}

	private async Task TakeOverAsync()
	{
		var snapshot = await DocumentSource.TakeOverAsync(CurrentKey, CancellationToken.None).ConfigureAwait(true);
		Show(snapshot with { PenHolder = null });
		await SendDocumentAsync().ConfigureAwait(true);
	}

	private void OnRemoteChanged(object? sender, ScreenplayRemoteChangeEventArgs e)
		=> _ = InvokeAsync(() => ShowRemoteAsync(e));

	private async Task ShowRemoteAsync(ScreenplayRemoteChangeEventArgs e)
	{
		if (e.Key != CurrentKey || e.Snapshot.Version <= _version)
		{
			return;
		}

		Show(e.Snapshot);
		await SendDocumentAsync().ConfigureAwait(true);
		StateHasChanged();
	}

	private async Task ChooseAsync(string key)
	{
		await SaveUnsentAsync("flushPending").ConfigureAwait(true);
		_chosenKey = key;
		await ChosenKeyChanged.InvokeAsync(key).ConfigureAwait(true);
		if (_loadedKey != CurrentKey)
		{
			await LoadAsync().ConfigureAwait(true);
		}
	}

	// Saves what the editor has not yet sent, through the module function that gives it back.
	private async Task SaveUnsentAsync(string identifier)
	{
		if (Module is null || !_attached)
		{
			return;
		}

		try
		{
			var changes = await Module.InvokeAsync<ScreenplayTextChange[]>(identifier, Id).ConfigureAwait(true);
			await SaveAsync(changes ?? []).ConfigureAwait(true);
		}
		catch (Exception ex) when (ex is JSDisconnectedException or JSException)
		{
			// The page has gone, and what it had not sent with it
		}
	}

	private async Task DetachAsync()
	{
		await SaveUnsentAsync("detach").ConfigureAwait(true);
		_attached = false;
		_sending.Dispose();
	}

	// Applies changes made here, not in the editor, such as renaming a character's cues
	private async Task ChangeTextAsync(IReadOnlyList<ScreenplayTextChange> changes)
	{
		await SaveUnsentAsync("flushPending").ConfigureAwait(true);
		await SaveAsync(changes).ConfigureAwait(true);
		await CallAsync("setDocument", _text).ConfigureAwait(true);
	}
}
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

	/// <summary>Gets what the component last did with the script, such as "Saved".</summary>
	public string SaveStatus { get; private set; } = string.Empty;

	/// <summary>Gets the script's text as the component last saved or received it.</summary>
	public string Text => _text;

	/// <inheritdoc />
	protected override async Task OnParametersSetAsync()
	{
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

	private async Task LoadAsync()
	{
		var key = CurrentKey;
		_loadedKey = key;
		var snapshot = await DocumentSource.LoadAsync(key, CancellationToken.None).ConfigureAwait(true);
		_characters = await CastSource.GetCastAsync(key, CancellationToken.None).ConfigureAwait(true);
		_abbreviations = await Abbreviations.GetAsync(key, CancellationToken.None).ConfigureAwait(true);
		ResetDirectionsEditor();
		_conflict = null;
		_historyText = null;
		_timeline = History is null ? [] : await History.GetTimelineAsync(key, CancellationToken.None).ConfigureAwait(true);
		Show(snapshot);
		SaveStatus = string.Empty;
		await SendDocumentAsync().ConfigureAwait(true);
	}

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
		await CallAsync("setDocument", _text).ConfigureAwait(true);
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

	private async Task SaveAsync(IReadOnlyList<ScreenplayTextChange> changes)
	{
		if (changes.Count == 0 || IsReadOnly)
		{
			return;
		}

		await _sending.WaitAsync().ConfigureAwait(true);
		try
		{
			_text = changes.Aggregate(_text, (text, change) => change.Apply(text));
			SaveStatus = "Saving…";
			var result = await DocumentSource.ApplyAsync(CurrentKey, _version, changes, CancellationToken.None).ConfigureAwait(true);
			_version = result.Version;
			_conflict = result.Current;
			SaveStatus = result.IsConflict ? "Not saved" : "Saved";
			Read();
		}
		finally
		{
			_sending.Release();
		}

		if (_conflict is not null)
		{
			await CallAsync("setReadOnly", true).ConfigureAwait(true);
		}

		StateHasChanged();
	}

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
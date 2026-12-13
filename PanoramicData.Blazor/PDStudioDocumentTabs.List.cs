namespace PanoramicData.Blazor;

/// <summary>
/// The open tabs list: with <see cref="PDStudioOptions.ShowDocumentList"/>, a button at the strip's end lists every tab,
/// to choose one from.
/// </summary>
public partial class PDStudioDocumentTabs
{
	private readonly string _listId = $"pd-studio-doc-tabs-list-{Guid.NewGuid():N}";

	// Each entry's element, by its document's key, so the keyboard's entry can take the focus
	private readonly Dictionary<string, ElementReference> _listEntries = [];

	private ElementReference _listButton;
	private bool _listOpen;
	private string? _listActiveKey;
	private bool _focusListEntry;
	private bool _focusListButton;

	// @ref target
	private ElementReference ListButton
	{
		get => _listButton;
		set => _listButton = value;
	}

	private bool IsListShown => _listOpen && Options.ShowDocumentList && _documents.Count > 0;

	private string ChosenOrFirstKey => ChosenKey is { } key && IndexOf(key) >= 0 ? key : _documents[0].Key;

	// The entry the keyboard is on; only read while the list shows, so there is a document
	private string ActiveListKey => _listActiveKey is { } key && IndexOf(key) >= 0 ? key : ChosenOrFirstKey;

	// Its leading space keeps it a word apart from the title when a screen reader reads the entry
	private string RunningText => $" {Options.RunningDocumentText}";

	private string ListEntryCssClass(PDStudioDocument document)
		=> string.Join(' ', new[]
		{
			"pd-studio-doc-tabs-list-entry",
			IsChosen(document) ? "active" : null,
			document.IsUntitled ? "pd-studio-doc-tabs-list-entry-untitled" : null,
			IsMarkedRunning(document) ? "pd-studio-doc-tabs-list-entry-running" : null
		}.Where(cssClass => cssClass is not null));

	private bool IsMarkedRunning(PDStudioDocument document) => Options.ShowRunningOnArrowsAndList && document.Key == RunningKey;

	private void ToggleList()
	{
		if (IsListShown)
		{
			CloseList();
		}
		else if (_documents.Count > 0)
		{
			_listOpen = true;
			_listActiveKey = ChosenOrFirstKey;
			_focusListEntry = true;
		}
	}

	private void CloseList()
	{
		_listOpen = false;
		_listActiveKey = null;
		_listEntries.Clear();
	}

	// A tab closed while the list is open takes its entry with it; the keyboard's entry, if it went, moves on with the focus
	private void KeepListInStep()
	{
		if (!_listOpen)
		{
			return;
		}

		if (!Options.ShowDocumentList || _documents.Count == 0)
		{
			CloseList();
		}
		else if (_listActiveKey is { } key && IndexOf(key) < 0)
		{
			_listActiveKey = ChosenOrFirstKey;
			_focusListEntry = true;
		}
	}

	private Task OnListKeyDownAsync(KeyboardEventArgs args)
	{
		if (!IsListShown)
		{
			return Task.CompletedTask;
		}

		if (args.Key is "Escape" or "Tab")
		{
			CloseList();
			_focusListButton = true;
			return Task.CompletedTask;
		}

		if (args.Key is "Enter" or " ")
		{
			return ChooseFromListAsync(ActiveListKey, true);
		}

		MoveInList(args.Key);
		return Task.CompletedTask;
	}

	// The arrow keys, Home and End move the keyboard's entry, stopping at either end
	private void MoveInList(string key)
	{
		var index = IndexOf(ActiveListKey);
		var target = key switch
		{
			"ArrowUp" => index - 1,
			"ArrowDown" => index + 1,
			"Home" => 0,
			"End" => _documents.Count - 1,
			_ => -1
		};

		if (target >= 0 && target < _documents.Count)
		{
			_listActiveKey = _documents[target].Key;
			_focusListEntry = true;
		}
	}

	private Task ChooseFromListAsync(string key, bool fromKeyboard)
	{
		CloseList();

		// The chosen tab may be scrolled out of sight, so choosing it again shows it again
		if (key == _revealedKey)
		{
			_revealedKey = null;
		}

		// As from the tabs themselves, a tab chosen from the keyboard takes the focus and one chosen by a click does not
		if (fromKeyboard)
		{
			_focusKey = key;
		}

		return ChooseAsync(key);
	}

	// The keyboard's entry takes the focus, which brings it into the list's view; once the list closes, its button does
	private async Task FocusListAsync()
	{
		ElementReference? target = null;
		if (_focusListEntry && IsListShown && _listEntries.TryGetValue(ActiveListKey, out var entry))
		{
			target = entry;
		}
		else if (_focusListButton)
		{
			target = ListButton;
		}

		_focusListEntry = false;
		_focusListButton = false;
		if (target is { } element)
		{
			await FocusSafelyAsync(element).ConfigureAwait(true);
		}
	}

	private async Task FocusSafelyAsync(ElementReference element)
	{
		try
		{
			await element.FocusAsync().ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The page has gone
		}
		catch (Exception ex)
		{
			// Thrown from after a render it would end the circuit; the focus only stays where it was
			Logger.LogWarning(ex, "PDStudioDocumentTabs could not move the focus in its list of tabs");
		}
	}
}

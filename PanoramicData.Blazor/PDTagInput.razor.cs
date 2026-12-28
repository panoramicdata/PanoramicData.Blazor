namespace PanoramicData.Blazor;

/// <summary>
/// An input component for entering multiple short text values (tags), with optional autocomplete
/// suggestions, free-text entry, validation limits and keyboard support.
/// </summary>
public partial class PDTagInput : ComponentBase, IDisposable, IAsyncDisposable
{
	private static int _sequence;

	private string _reportedText = string.Empty;
	private DotNetObjectReference<PDTagInput>? _objRef;
	private IJSObjectReference? _module;
	private TagRejectionReason? _lastRejection;

	private readonly List<string> _values = [];
	private List<string> _filteredSuggestions = [];
	private string _text = string.Empty;
	private bool _showDropdown;
	private bool _isInvalid;
	private int _activeIndex = -1;
	private bool _highlightChosen;
	private string? _rejectionText;

	/// <summary>
	/// Gets or sets the tag text input element, set by the component markup.
	/// </summary>
	internal ElementReference InputRef { get; set; }

	/// <summary>
	/// Gets or sets the root element, set by the component markup.
	/// </summary>
	internal ElementReference RootRef { get; set; }

	/// <summary>
	/// Gets or sets the JavaScript runtime, which loads the script that stops Escape at an open suggestion list.
	/// </summary>
	[Inject] public IJSRuntime JSRuntime { get; set; } = null!;

	private CancellationTokenSource? _blurToken;
	private List<string>? _suppliedValues;
	private List<string>? _emittedValues;

	/// <summary>
	/// Gets the unique identifier of this component instance.
	/// </summary>
	[Parameter] public string Id { get; set; } = $"pd-taginput-{++_sequence}";

	/// <summary>
	/// Gets or sets additional HTML attributes (e.g. style, data-*) applied to the root element.
	/// </summary>
	[Parameter(CaptureUnmatchedValues = true)]
	public Dictionary<string, object>? AdditionalAttributes { get; set; }

	/// <summary>
	/// Gets or sets additional CSS classes applied to the root element.
	/// </summary>
	[Parameter] public string CssClass { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the current tag values. Supports two-way binding via @bind-Values.
	/// </summary>
	[Parameter] public List<string> Values { get; set; } = [];

	/// <summary>
	/// An event callback invoked whenever the tag values change. A new list instance is supplied.
	/// </summary>
	[Parameter] public EventCallback<List<string>> ValuesChanged { get; set; }

	/// <summary>
	/// Gets or sets the optional autocomplete suggestions offered while typing.
	/// Suggestions already present in Values are not offered again.
	/// </summary>
	[Parameter] public IEnumerable<string>? Suggestions { get; set; }

	/// <summary>
	/// Gets or sets whether tags outside the Suggestions list may be entered. Defaults to true.
	/// </summary>
	[Parameter] public bool AllowFreeText { get; set; } = true;

	/// <summary>
	/// Gets or sets whether pending typed text is committed as a tag when the input loses focus.
	/// Only applies when AllowFreeText is true. Defaults to true.
	/// </summary>
	[Parameter] public bool AddOnBlur { get; set; } = true;

	/// <summary>
	/// Gets or sets whether duplicate detection and suggestion matching are case sensitive.
	/// Defaults to false.
	/// </summary>
	[Parameter] public bool CaseSensitive { get; set; }

	/// <summary>
	/// Gets or sets the maximum permitted length of a single tag. Zero means unlimited.
	/// </summary>
	[Parameter] public int MaxTagLength { get; set; }

	/// <summary>
	/// Gets or sets the maximum number of tags. Zero means unlimited.
	/// </summary>
	[Parameter] public int MaxTags { get; set; }

	/// <summary>
	/// Gets or sets whether the component is enabled. When false the input is hidden and
	/// tags cannot be added or removed.
	/// </summary>
	[Parameter] public bool IsEnabled { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the component is read-only. Tags are displayed but cannot be
	/// added or removed.
	/// </summary>
	[Parameter] public bool IsReadOnly { get; set; }

	/// <summary>
	/// Gets or sets the placeholder text shown in the input when no tags are present.
	/// </summary>
	[Parameter] public string Placeholder { get; set; } = "Add tag...";

	/// <summary>
	/// Gets or sets an optional template used to render each tag's content.
	/// Receives the tag text as context. The remove button is rendered separately.
	/// </summary>
	[Parameter] public RenderFragment<string>? TagTemplate { get; set; }

	/// <summary>
	/// An event callback invoked when a tag is added. Argument is the added tag.
	/// </summary>
	[Parameter] public EventCallback<string> TagAdded { get; set; }

	/// <summary>
	/// An event callback invoked when a tag is removed. Argument is the removed tag.
	/// </summary>
	[Parameter] public EventCallback<string> TagRemoved { get; set; }

	/// <summary>
	/// An event callback invoked when an attempted tag is rejected (duplicate, too long,
	/// max tags reached, or not in the suggestions list when free text is disabled).
	/// </summary>
	[Parameter] public EventCallback<TagRejectedEventArgs> TagRejected { get; set; }

	/// <summary>
	/// An event callback invoked when the text being typed changes. Argument is the text, empty once it has been added
	/// as a tag or cleared, so a parent can check it as it is typed.
	/// </summary>
	[Parameter] public EventCallback<string> TextChanged { get; set; }

	/// <summary>
	/// Gets or sets whether Enter adds an exact match or the typed text rather than the highlighted suggestion, unless the
	/// user chose that suggestion with the arrow keys. Defaults to false, where Enter adds the highlighted suggestion.
	/// </summary>
	[Parameter] public bool PreferTypedText { get; set; }

	/// <summary>
	/// Gets or sets whether a message under the box says why a tag was refused, and warns while the typed text is
	/// longer than MaxTagLength. Defaults to false.
	/// </summary>
	[Parameter] public bool ShowRejectionMessage { get; set; }

	/// <summary>
	/// Gets or sets an optional function giving the message shown for a refused tag, in place of the default wording.
	/// </summary>
	[Parameter] public Func<TagRejectedEventArgs, string>? RejectionMessage { get; set; }

	/// <summary>
	/// Adds the typed text as a tag now, as leaving the box would. Call it before saving, so text typed just before a
	/// Save is kept.
	/// </summary>
	public async Task CommitPendingAsync() => await TryCommitPendingAsync().ConfigureAwait(true);

	/// <summary>
	/// Adds the typed text as a tag now, as <see cref="CommitPendingAsync"/> does, and says whether anything was left
	/// behind: false when the text was refused, in which case it stays in the box with the reason shown.
	/// </summary>
	/// <returns>True when the text was added or nothing was typed; false when the typed text was refused.</returns>
	public async Task<bool> TryCommitPendingAsync()
	{
		// The parent is acting on the tags, saving say, so the blur's own commit is cancelled and the list it would have
		// closed is closed here
		_blurToken?.Cancel();
		_showDropdown = false;
		_lastRejection = null;

		// A repeat of a tag already there loses nothing, so only another refusal counts as text left behind
		var committed = _text.Trim().Length == 0
			|| await TryAddTagAsync(_text).ConfigureAwait(true)
			|| _lastRejection == TagRejectionReason.Duplicate;

		StateHasChanged();
		return committed;
	}

	/// <summary>
	/// Closes the suggestion list. Called from JavaScript when Escape closes the list, which then goes no further, so a
	/// dialog the box is in stays open.
	/// </summary>
	[JSInvokable]
	public void CloseSuggestions()
	{
		_showDropdown = false;
		StateHasChanged();
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await LoadScriptAsync().ConfigureAwait(true);
		}

		if (_module is not null)
		{
			await LimitLinesAsync().ConfigureAwait(true);
			await FocusListedTagAsync().ConfigureAwait(true);
		}
	}

	private async Task LoadScriptAsync()
	{
		try
		{
			_objRef = DotNetObjectReference.Create(this);
			_module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./_content/PanoramicData.Blazor/PDTagInput.razor.js").ConfigureAwait(true);
			await _module.InvokeVoidAsync("initialize", RootRef, _objRef).ConfigureAwait(true);
		}
		catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
		{
			// Without the script Escape at an open list also reaches any dialog around the box, and MaxLines cannot be kept
			ShowEveryTag();
		}
	}

	private StringComparison Comparison => CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		// Only resync internal state when the parent supplies a genuinely new list instance.
		// This keeps unbound usage working (the same instance is supplied every render) and
		// avoids resyncing when a bound parent simply echoes back the list we just emitted.
		// A null is never an echo: before anything is emitted _emittedValues is also null, and a
		// parent that clears the tags by supplying null must be honoured.
		if (ReferenceEquals(Values, _suppliedValues) || (Values is not null && ReferenceEquals(Values, _emittedValues)))
		{
			_suppliedValues = Values;
			return;
		}

		_suppliedValues = Values;
		_values.Clear();
		if (Values is not null)
		{
			_values.AddRange(Values);
		}

		// The typed text and the open list belonged to the tags just replaced
		_text = string.Empty;
		_showDropdown = false;
		_showAllTags = false;
		_activeIndex = -1;
	}

	/// <summary>
	/// Moves focus to the tag input element.
	/// </summary>
	public async Task FocusAsync() => await InputRef.FocusAsync().ConfigureAwait(true);

	private bool ContainsValue(string tag) => _values.Exists(v => string.Equals(v, tag, Comparison));

	private async Task EmitValuesAsync()
	{
		_emittedValues = [.. _values];
		await ValuesChanged.InvokeAsync(_emittedValues).ConfigureAwait(true);
	}

	private async Task<bool> TryAddTagAsync(string text)
	{
		var tag = text.Trim();
		if (tag.Length == 0)
		{
			_text = string.Empty;
			await ReportTextAsync().ConfigureAwait(true);
			return false;
		}

		(tag, var rejection) = CheckTag(tag);
		if (rejection.HasValue)
		{
			await RejectAsync(tag, rejection.Value).ConfigureAwait(true);
			return false;
		}

		_values.Add(tag);
		_text = string.Empty;
		await ReportTextAsync().ConfigureAwait(true);
		_highlightChosen = false;
		ApplyFilter();
		_showDropdown = _showDropdown && _filteredSuggestions.Count > 0;
		await EmitValuesAsync().ConfigureAwait(true);
		await TagAdded.InvokeAsync(tag).ConfigureAwait(true);
		return true;
	}

	/// <summary>
	/// Checks whether a tag can be added.
	/// </summary>
	/// <param name="tag">The trimmed, non-empty tag.</param>
	/// <returns>The tag to add (in the matching suggestion's casing, if any), and why it cannot be added, if it cannot.</returns>
	private (string Tag, TagRejectionReason? Rejection) CheckTag(string tag)
	{
		if (MaxTags > 0 && _values.Count >= MaxTags)
		{
			return (tag, TagRejectionReason.MaxTagsReached);
		}

		if (MaxTagLength > 0 && tag.Length > MaxTagLength)
		{
			return (tag, TagRejectionReason.TooLong);
		}

		// Canonicalise to the suggestion's casing when it matches one
		var match = FindSuggestion(tag);
		if (match is null)
		{
			if (!AllowFreeText)
			{
				return (tag, TagRejectionReason.NotInSuggestions);
			}

			match = tag;
		}

		return ContainsValue(match) ? (match, TagRejectionReason.Duplicate) : (match, null);
	}

	private string? FindSuggestion(string tag)
		=> Suggestions?.FirstOrDefault(s => string.Equals(s, tag, Comparison));

	private async Task RejectAsync(string tag, TagRejectionReason reason)
	{
		_lastRejection = reason;
		var rejection = new TagRejectedEventArgs(tag, reason);
		_isInvalid = true;
		_rejectionText = ShowRejectionMessage ? MessageFor(rejection) : null;
		await TagRejected.InvokeAsync(rejection).ConfigureAwait(true);
	}

	private string MessageFor(TagRejectedEventArgs rejection)
		=> RejectionMessage?.Invoke(rejection) ?? rejection.Reason switch
		{
			TagRejectionReason.Duplicate => $"\"{rejection.Tag}\" is already added.",
			TagRejectionReason.TooLong => string.Create(CultureInfo.CurrentCulture, $"Tags can be up to {MaxTagLength} characters."),
			TagRejectionReason.MaxTagsReached => string.Create(CultureInfo.CurrentCulture, $"The most tags allowed is {MaxTags}."),
			_ => "Choose a tag from the list."
		};

	// Warns while the text is too long, before anything is committed, so the tag is never refused by surprise
	// Only a change is reported, so adding the tags before a comma does not report the text emptying between them
	private async Task ReportTextAsync()
	{
		if (_text != _reportedText)
		{
			_reportedText = _text;
			await TextChanged.InvokeAsync(_text).ConfigureAwait(true);
		}
	}

	private void WarnIfTooLong()
	{
		var typed = _text.Trim();
		if (ShowRejectionMessage && MaxTagLength > 0 && typed.Length > MaxTagLength)
		{
			_isInvalid = true;
			_rejectionText = MessageFor(new TagRejectedEventArgs(typed, TagRejectionReason.TooLong));
		}
	}

	private async Task RemoveTagAsync(string tag)
	{
		if (!IsEnabled || IsReadOnly)
		{
			return;
		}

		var index = _values.FindIndex(v => string.Equals(v, tag, Comparison));
		if (index < 0)
		{
			return;
		}

		var removed = _values[index];
		_values.RemoveAt(index);
		ApplyFilter();
		await EmitValuesAsync().ConfigureAwait(true);
		await TagRemoved.InvokeAsync(removed).ConfigureAwait(true);
	}

	private void ApplyFilter()
	{
		// A suggestion longer than MaxTagLength would only be refused, so it is never offered
		var unused = (Suggestions ?? []).Where(s => !ContainsValue(s) && (MaxTagLength <= 0 || s.Length <= MaxTagLength));
		var search = _text.Trim();
		_filteredSuggestions = search.Length == 0
			? [.. unused]
			: [.. unused.Where(s => s.Contains(search, Comparison))];
		_activeIndex = _filteredSuggestions.Count > 0 ? 0 : -1;
	}

	// Bound, so a render never writes the box's text back while the user types; only the comma rewrite below changes it
	private async Task OnInputAsync(string? value)
	{
		_isInvalid = false;
		_rejectionText = null;
		_highlightChosen = false;
		_text = value ?? string.Empty;

		// Commas commit pending text as tags (also handles pasted comma-separated lists)
		if (_text.Contains(','))
		{
			var parts = _text.Split(',');
			for (var i = 0; i < parts.Length - 1; i++)
			{
				await TryAddTagAsync(parts[i]).ConfigureAwait(true);
			}

			_text = parts[^1];
		}

		await ReportTextAsync().ConfigureAwait(true);
		WarnIfTooLong();
		ApplyFilter();
		_showDropdown = _filteredSuggestions.Count > 0;
	}

	private async Task OnKeyDownAsync(KeyboardEventArgs e)
	{
		switch (e.Key)
		{
			case "Enter":
				await OnEnterKeyAsync().ConfigureAwait(true);
				break;

			case "Backspace":
				await OnBackspaceKeyAsync().ConfigureAwait(true);
				break;

			case "ArrowDown":
				OnArrowDownKey();
				break;

			case "ArrowUp":
				OnArrowUpKey();
				break;

			case "Escape":
				_showDropdown = false;
				break;

			default:
				// Any other key is ordinary typing, handled as input
				break;
		}
	}

	private async Task OnEnterKeyAsync()
	{
		if (HasHighlight && !TypedTextWins())
		{
			await TryAddTagAsync(_filteredSuggestions[_activeIndex]).ConfigureAwait(true);
		}
		else if (_text.Trim().Length > 0)
		{
			await TryAddTagAsync(_text).ConfigureAwait(true);
		}
	}

	private bool HasHighlight => _showDropdown && _activeIndex >= 0 && _activeIndex < _filteredSuggestions.Count;

	// An exact match, or free text, wins over a highlight the user did not pick with the arrow keys
	private bool TypedTextWins()
		=> PreferTypedText
			&& !_highlightChosen
			&& _text.Trim().Length > 0
			&& (AllowFreeText || FindSuggestion(_text.Trim()) is not null);

	private async Task OnBackspaceKeyAsync()
	{
		if (_text.Length > 0 || _values.Count == 0)
		{
			return;
		}

		// A tag that cannot be seen is shown first, for a second press to remove
		if (IsLimited && _hiddenTagCount > 0)
		{
			OpenAllTags(_values.Count - 1);
			return;
		}

		await RemoveTagAsync(_values[^1]).ConfigureAwait(true);
	}

	private void OnArrowUpKey()
	{
		if (_showDropdown && _filteredSuggestions.Count > 0)
		{
			_activeIndex = (_activeIndex - 1 + _filteredSuggestions.Count) % _filteredSuggestions.Count;
			_highlightChosen = true;
		}
	}

	private void OnArrowDownKey()
	{
		if (!_showDropdown)
		{
			ApplyFilter();
			_showDropdown = _filteredSuggestions.Count > 0;
		}
		else if (_filteredSuggestions.Count > 0)
		{
			_activeIndex = (_activeIndex + 1) % _filteredSuggestions.Count;
		}

		_highlightChosen = _showDropdown;
	}

	private void OnFocus()
	{
		_blurToken?.Cancel();
		_showAllTags = false;
		ApplyFilter();
		_showDropdown = _filteredSuggestions.Count > 0 && !_keepsSuggestionsClosed;
		_keepsSuggestionsClosed = false;
	}

	private async Task OnBlurAsync()
	{
		_blurToken?.Cancel();
		_blurToken?.Dispose();
		_blurToken = new CancellationTokenSource();

		try
		{
			// Delay so a click on a suggestion can complete before the dropdown hides
			await Task.Delay(250, _blurToken.Token).ConfigureAwait(true);
			_showDropdown = false;
			if (AddOnBlur && AllowFreeText && _text.Trim().Length > 0)
			{
				await TryAddTagAsync(_text).ConfigureAwait(true);
			}

			await InvokeAsync(StateHasChanged).ConfigureAwait(true);
		}
		catch (TaskCanceledException)
		{
			// Refocused before the delay elapsed - keep the dropdown open
		}
	}

	private async Task OnSuggestionClickAsync(string suggestion)
	{
		await TryAddTagAsync(suggestion).ConfigureAwait(true);
		await FocusAsync().ConfigureAwait(true);
	}

	private async Task OnContainerClickAsync()
	{
		if (IsEnabled && !IsReadOnly)
		{
			await FocusAsync().ConfigureAwait(true);
		}
	}

	/// <inheritdoc />
	public void Dispose()
	{
		_blurToken?.Cancel();
		_blurToken?.Dispose();

		// So a CommitPendingAsync after disposal, from a parent still holding a reference, finds no timer to cancel
		_blurToken = null;
		_objRef?.Dispose();
		_objRef = null;
		GC.SuppressFinalize(this);
	}

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		Dispose();
		if (_module is not null)
		{
			try
			{
				await _module.DisposeAsync().ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, and the script with it
			}

			_module = null;
		}

		GC.SuppressFinalize(this);
	}
}

namespace PanoramicData.Blazor;

/// <summary>
/// MaxLines: the tags that do not fit are counted in a "+N" button, which opens a list of every tag. The script measures
/// the box and hides them, so nothing waits for the server; the component is told only how many are hidden.
/// </summary>
public partial class PDTagInput
{
	private int _hiddenTagCount;
	private int _limitedTo;
	private int? _tagToFocus;
	private bool _isScriptMissing;
	private bool _showAllTags;
	private bool _keepsSuggestionsClosed;

	/// <summary>
	/// Gets or sets the most lines the box takes, such as 1. While every tag fits, with the typing space after them, the box
	/// looks as it does without this; otherwise it shows the tags that fit and counts the rest in a "+N" button, which
	/// opens a list of every tag to read or remove. No typing space is kept once nothing more can be added. 0, the default,
	/// lets the box grow with its tags.
	/// </summary>
	[Parameter] public int MaxLines { get; set; }

	/// <summary>
	/// Gets or sets the CSS class that gives the "+N" button of <see cref="MaxLines"/> its look, such as "btn-secondary", in
	/// place of its own quiet grey. It keeps the size of a tag. The --pd-taginput-more-* CSS variables recolour the grey.
	/// </summary>
	[Parameter] public string MoreButtonCssClass { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the tooltip of the "+N" button, which a screen reader reads as its name: a format given the number of
	/// tags.
	/// </summary>
	[Parameter] public string MoreButtonToolTip { get; set; } = "Show all {0} tags";

	private bool IsLimited => MaxLines > 0 && !_isScriptMissing;

	private bool ShowsAllTags => IsLimited && _showAllTags;

	private string MoreButtonId => $"{Id}-more";

	private string MoreButtonText
		=> PDStudioDocumentList.Format(MoreButtonToolTip, _values.Count.ToString(CultureInfo.CurrentCulture));

	private string MoreButtonClasses
	{
		get
		{
			var look = string.IsNullOrWhiteSpace(MoreButtonCssClass) ? "pd-taginput-more-plain" : $"btn {MoreButtonCssClass}";
			return ShowsAllTags ? $"pd-taginput-more {look} active" : $"pd-taginput-more {look}";
		}
	}

	// Nothing more can be added, so the typing space gives up its room; it stays wide enough for the cursor
	private string InputCssClass => IsLimited && IsFull ? "pd-taginput-input pd-taginput-input-full" : "pd-taginput-input";

	private bool IsFull
		=> (MaxTags > 0 && _values.Count >= MaxTags)
			|| (!AllowFreeText && (Suggestions ?? []).All(ContainsValue));

	private string LimitCssClass => MaxLines switch
	{
		_ when !IsLimited => string.Empty,
		1 => " pd-taginput--limited pd-taginput--one-line",
		_ => " pd-taginput--limited"
	};

	/// <summary>
	/// Takes how many tags are hidden, which are always the last ones. Called from JavaScript as that changes.
	/// </summary>
	/// <param name="count">The number of tags hidden.</param>
	[JSInvokable]
	public void SetHiddenTagCount(int count) => _hiddenTagCount = count;

	/// <summary>
	/// Closes the list of every tag. Called from JavaScript when Escape is pressed in it, or something outside is chosen.
	/// </summary>
	/// <param name="returnsToInput">Whether the typing space is about to have the focus back, which should not then open
	/// the suggestions.</param>
	[JSInvokable]
	public void CloseAllTags(bool returnsToInput)
	{
		_showAllTags = false;
		_keepsSuggestionsClosed = returnsToInput;
		StateHasChanged();
	}

	private void ToggleAllTags()
	{
		if (_showAllTags)
		{
			_showAllTags = false;
		}
		else
		{
			OpenAllTags(0);
		}
	}

	private void OpenAllTags(int tagToFocus)
	{
		_showAllTags = true;
		_showDropdown = false;
		_tagToFocus = tagToFocus;
	}

	// The next tag takes the focus, so several can be removed in a row
	private async Task RemoveListedTagAsync(int index)
	{
		if (index >= _values.Count)
		{
			return;
		}

		await RemoveTagAsync(_values[index]).ConfigureAwait(true);
		if (_values.Count > 0)
		{
			_tagToFocus = Math.Min(index, _values.Count - 1);
			return;
		}

		_showAllTags = false;
		await FocusAsync().ConfigureAwait(true);
	}

	private async Task LimitLinesAsync()
	{
		var maxLines = Math.Max(0, MaxLines);
		if (maxLines == _limitedTo)
		{
			return;
		}

		_limitedTo = maxLines;
		_hiddenTagCount = 0;
		if (!await CallScriptAsync("limitLines", maxLines).ConfigureAwait(true))
		{
			ShowEveryTag();
		}
	}

	// Without the script nothing can be measured, so the box grows with its tags as it does without MaxLines
	private void ShowEveryTag()
	{
		_isScriptMissing = true;
		if (MaxLines > 0)
		{
			StateHasChanged();
		}
	}

	private async Task FocusListedTagAsync()
	{
		if (_tagToFocus is { } index)
		{
			_tagToFocus = null;
			await CallScriptAsync("focusTag", index).ConfigureAwait(true);
		}
	}

	private async Task<bool> CallScriptAsync(string function, int argument)
	{
		try
		{
			await _module!.InvokeVoidAsync(function, RootRef, argument).ConfigureAwait(true);
			return true;
		}
		catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
		{
			return false;
		}
	}
}

namespace PanoramicData.Blazor;

/// <summary>
/// Each document's own run output. One run at a time, belonging to the document shown when it started: its results,
/// messages and status go to that document whichever shows, and it leaves a result dot on that document's tab.
/// </summary>
public partial class PDStudio
{
	private const string _hollowDotCssClass = "pd-studio-doc-tab-dot-hollow";

	// By document key; without documents, one under the empty key
	private readonly Dictionary<string, PDStudioDocumentOutput> _outputs = new(StringComparer.Ordinal);

	// The document the latest run belongs to, and its title then, kept in case it is closed while it runs
	private string? _runKey;
	private string? _runTitle;

	/// <summary>Gets the key of the document running, or null while none runs or without documents.</summary>
	public string? ExecutingDocumentKey => _isExecuting && UsesDocuments ? _runKey : null;

	private PDStudioDocumentOutput ShownOutput => OutputOf(ShownDocumentKey);

	private PDStudioDocumentOutput RunOutput => OutputOf(_runKey ?? ShownDocumentKey);

	private List<PDStudioMessage> ShownMessages => ShownOutput.Messages;

	// Another document is running, so this one can neither run nor stop it
	private bool IsRunningElsewhere => _isExecuting && UsesDocuments && _runKey != ShownDocumentKey;

	private bool IsShownRunning => _isExecuting && !IsRunningElsewhere;

	private string? RunningTitle => FindDocument(_runKey)?.Title ?? _runTitle;

	// A run is in its document's own language
	private string RunLanguage => FindDocument(_runKey)?.Language ?? Options.Language;

	private string RunningElsewhereToolTipText
		=> string.Format(CultureInfo.InvariantCulture, Options.RunningElsewhereToolTip, RunningTitle ?? string.Empty);

	// The status bar follows the run, naming its document while another shows
	private string ShownStatus
	{
		get
		{
			if (!IsRunningElsewhere)
			{
				return ShownOutput.ExecutionStatus;
			}

			return RunningTitle is { } title ? $"{title}: {RunOutput.ExecutionStatus}" : RunOutput.ExecutionStatus;
		}
	}

	private string? RunningStatusToolTip => IsRunningElsewhere && FindDocument(_runKey)?.Title is { } title
		? string.Format(CultureInfo.InvariantCulture, Options.GoToRunningDocumentToolTip, title)
		: null;

	// Only while the running document is still there to go to
	private EventCallback RunningStatusClick => IsRunningElsewhere && FindDocument(_runKey) is not null
		? EventCallback.Factory.Create(this, ShowRunningDocumentAsync)
		: default;

	private IReadOnlyDictionary<string, PDStudioTabBadge> ResultBadges
	{
		get
		{
			var badges = new Dictionary<string, PDStudioTabBadge>(StringComparer.Ordinal);
			foreach (var (key, output) in _outputs)
			{
				if (output.LastRunKind is { } kind)
				{
					badges[key] = ResultBadgeOf(kind, output.IsChangedSinceRun);
				}
			}

			return badges;
		}
	}

	private PDStudioDocumentOutput OutputOf(string? key)
	{
		key ??= string.Empty;
		if (!_outputs.TryGetValue(key, out var output))
		{
			output = new PDStudioDocumentOutput();
			_outputs[key] = output;
		}

		return output;
	}

	private PDStudioTabBadge ResultBadgeOf(PDStudioTabBadgeKind kind, bool isChanged)
	{
		var toolTip = kind switch
		{
			PDStudioTabBadgeKind.Success => Options.LastRunSucceededToolTip,
			PDStudioTabBadgeKind.Error => Options.LastRunFailedToolTip,
			_ => Options.LastRunStoppedToolTip
		};

		return new PDStudioTabBadge
		{
			Kind = kind,
			ToolTip = isChanged ? string.Format(CultureInfo.InvariantCulture, Options.ChangedSinceLastRunToolTip, toolTip) : toolTip,
			CssClass = isChanged ? _hollowDotCssClass : null
		};
	}

	// A run belongs to the document shown as it starts, and clears that document's last result
	private void StartRun()
	{
		_runKey = ShownDocumentKey;
		_runTitle = ShownDocument?.Title;
		var output = RunOutput;
		output.LastRunKind = null;
		output.IsChangedSinceRun = false;
	}

	// The first way a run is seen to end is the one it keeps: a service's Error, then its call returning, stays an error
	private void EndRun(PDStudioTabBadgeKind kind) => RunOutput.LastRunKind ??= kind;

	private void MarkChangedSinceRun(string key)
	{
		if (_outputs.TryGetValue(key, out var output))
		{
			output.IsChangedSinceRun = true;
		}
	}

	private Task ShowRunningDocumentAsync()
		=> _runKey is { } key ? OnDocumentChosenAsync(key) : Task.CompletedTask;

	// A document that has gone takes its output with it, once any run of it has ended
	private void ForgetGoneOutputs()
	{
		foreach (var key in _outputs.Keys.Where(key => FindDocument(key) is null && !(_isExecuting && key == _runKey)).ToList())
		{
			_outputs.Remove(key);
		}
	}
}

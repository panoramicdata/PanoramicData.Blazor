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

	// A run that is not the shown document's: the status bar follows it
	private bool IsRunOfAnotherDocument => _isExecuting && UsesDocuments && _runKey != ShownDocumentKey;

	// Another document is running, so this one cannot run, and its Cancel names the run it stops; once that document has
	// been closed, Cancel is the plain one and Ctrl+Enter stops the run too, as there is nowhere else to stop it from
	private bool IsRunningElsewhere => IsRunOfAnotherDocument && FindDocument(_runKey) is not null;

	// The busy overlay covers only the document running
	private bool IsShownDocumentRunning => _isExecuting && !IsRunOfAnotherDocument;

	private string? RunningTitle => FindDocument(_runKey)?.Title ?? _runTitle;

	// A run is in its document's own language
	private string RunLanguage => FindDocument(_runKey)?.Language ?? Options.Language;

	private string RunningElsewhereToolTipText
		=> PDStudioDocumentList.Format(Options.RunningElsewhereToolTip, RunningTitle);

	private string CancelToolTip => IsRunningElsewhere
		? PDStudioDocumentList.Format(Options.StopRunningElsewhereToolTip, RunningTitle)
		: Options.CancelButtonText;

	// The status bar follows the run, naming its document while another shows
	private string ShownStatus
	{
		get
		{
			if (!IsMessageOfAnotherDocument)
			{
				return ShownOutput.ShownView.ExecutionStatus;
			}

			var status = RunOutput.ShownView.ExecutionStatus;
			return RunningTitle is { } title ? $"{title}: {status}" : status;
		}
	}

	private string? RunningStatusToolTip => IsMessageOfAnotherDocument && FindDocument(_runKey)?.Title is { } title
		? PDStudioDocumentList.Format(Options.GoToRunningDocumentToolTip, title)
		: null;

	// Only while the running document is still there to go to
	private EventCallback RunningStatusClick => IsMessageOfAnotherDocument && FindDocument(_runKey) is not null
		? EventCallback.Factory.Create(this, ShowRunningDocumentAsync)
		: default;

	private IReadOnlyDictionary<string, PDStudioTabBadge> ResultBadges
	{
		get
		{
			var badges = new Dictionary<string, PDStudioTabBadge>(StringComparer.Ordinal);
			foreach (var (key, output) in _outputs)
			{
				if (ShownRunKindOf(output) is { } kind)
				{
					badges[key] = ResultBadgeOf(kind, output.ShownView.IsChangedSinceRun);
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
			ToolTip = isChanged ? PDStudioDocumentList.Format(Options.ChangedSinceLastRunToolTip, toolTip) : toolTip,
			CssClass = isChanged ? _hollowDotCssClass : null
		};
	}

	// A run belongs to the document shown as it starts, clears that document's last result and starts its messages' count
	private void StartRun()
	{
		var lastRun = RunOutput;
		_runKey = ShownDocumentKey;
		_runTitle = ShownDocument?.Title;
		var output = RunOutput;
		StartRunningMessage(lastRun, output);
		output.LastRunKind = null;
		output.IsChangedSinceRun = false;
		output.StartRunMessages();
	}

	// The first way a run is seen to end is the one it keeps: a service's Error, then its call returning, stays an error
	private void EndRun(PDStudioTabBadgeKind kind)
	{
		HoldRunningMessage();
		RunOutput.LastRunKind ??= kind;
	}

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

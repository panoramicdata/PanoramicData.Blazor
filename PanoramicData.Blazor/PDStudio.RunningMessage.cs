namespace PanoramicData.Blazor;

/// <summary>
/// The studio's running message: the emptied results with the status bar's spinner, the cover over the editor and the
/// pulse on the running document's tab. With <see cref="PDStudioOptions.RunningMessageDelayMs"/> a quick run shows none of
/// them: the previous results stay until its own replace them.
/// </summary>
public partial class PDStudio
{
	private readonly PDStudioRunningMessage _runningMessage = new();

	// Whether the latest run follows the options' times; one that does not shows its message exactly while it runs
	private bool _timesRunningMessage;

	// From a timed run's start until its service has returned
	private bool _awaitsRunEnd;

	// The state last given to RunningMessageShownChanged
	private bool _reportedRunningMessage;

	/// <summary>Gets or sets the clock the running message is timed by: the system's unless a test replaces it.</summary>
	internal TimeProvider Clock { get; set; } = TimeProvider.System;

	/// <summary>
	/// Gets whether the running message shows for the document shown. A host's own tab shows its running message while this
	/// is true, and its results otherwise, to keep the same time as the Results tab: <see cref="ResultSet"/> stays the
	/// previous run's until the message shows or the run ends. The studio draws its <see cref="OutputTabs"/> again whenever
	/// this changes.
	/// </summary>
	public bool IsRunningMessageShown => IsRunMessageShown && (!UsesDocuments || _runKey == ShownDocumentKey);

	/// <summary>
	/// Raised with <see cref="IsRunningMessageShown"/> whenever it changes, for a host that shows a running message outside
	/// the studio.
	/// </summary>
	[Parameter] public EventCallback<bool> RunningMessageShownChanged { get; set; }

	// The run's message, whichever document shows
	private bool IsRunMessageShown => _timesRunningMessage ? _runningMessage.IsShown : _isExecuting;

	// The status bar follows the run while another document shows
	private bool IsMessageOfAnotherDocument => IsRunMessageShown && UsesDocuments && _runKey != ShownDocumentKey;

	private string? MessageDocumentKey => IsRunMessageShown && UsesDocuments ? _runKey : null;

	// The editor is covered from the start of a run, but the cover is not seen until the message shows
	private bool IsEditorCovered => !Options.IsEditingEnabledDuringExecution && (IsShownDocumentRunning || IsRunningMessageShown);

	private string EditorOverlayCssClass => IsRunningMessageShown
		? "pd-studio-editor-overlay"
		: "pd-studio-editor-overlay pd-studio-editor-overlay-clear";

	private string? ResultsRunningText => IsRunningMessageShown ? Options.ResultsRunningText : null;

	private TimeSpan RunningMessageDelay => TimeSpan.FromMilliseconds(Math.Max(0, Options.RunningMessageDelayMs));

	private TimeSpan RunningMessageMinimum => TimeSpan.FromMilliseconds(Math.Max(0, Options.RunningMessageMinimumMs));

	// Called as a run starts, before it clears anything of the last one
	private void StartRunningMessage(PDStudioDocumentOutput lastRun, PDStudioDocumentOutput run)
	{
		lastRun.HeldView = null;
		_timesRunningMessage = RunningMessageDelay > TimeSpan.Zero || RunningMessageMinimum > TimeSpan.Zero;
		_awaitsRunEnd = _timesRunningMessage;

		// A document run again while its last run's message is held goes on showing it
		if (_timesRunningMessage && _runningMessage.IsShown && lastRun == run)
		{
			_runningMessage.StopWaiting();
			return;
		}

		_runningMessage.Reset();
		if (_timesRunningMessage)
		{
			run.PreviousView = run.CurrentView;
			_ = RunSafelyAsync(
				() => ApplyAsync(_runningMessage.ShowAfterAsync(RunningMessageDelay, Clock), () => run.PreviousView = null),
				"show that the code is running");
		}
	}

	// A change made at once is left to its caller to draw: the results are not in yet, so drawing here would flash
	private async Task ApplyAsync(Task<bool> change, Action apply)
	{
		var isLater = !change.IsCompleted;
		if (await change)
		{
			apply();
			if (isLater)
			{
				StateHasChanged();
			}
		}
	}

	// Called as a run is seen to end, before its results and status arrive: a message showing stays as it is
	private void HoldRunningMessage()
	{
		if (_awaitsRunEnd && _runningMessage.IsShown)
		{
			RunOutput.HeldView ??= RunOutput.CurrentView;
		}
	}

	// Called once a run's service has returned, and again however the run ends
	private void EndRunningMessage()
	{
		if (!_awaitsRunEnd)
		{
			return;
		}

		HoldRunningMessage();
		_awaitsRunEnd = false;
		var run = RunOutput;
		run.PreviousView = null;
		_ = RunSafelyAsync(
			() => ApplyAsync(_runningMessage.HideAfterAsync(RunningMessageMinimum, Clock), () => run.HeldView = null),
			"show that the code has run");
	}

	// Once a timed run's service has returned, its dot says it succeeded while the host's OnCodeExecuted runs
	private PDStudioTabBadgeKind? ShownRunKindOf(PDStudioDocumentOutput output)
		=> output.ShownView.LastRunKind
			?? (_timesRunningMessage && _isExecuting && !_awaitsRunEnd && output == RunOutput ? PDStudioTabBadgeKind.Success : null);

	// A service given while it runs has been running for some time, so its message shows at once
	private void TakeRunningMessage()
	{
		if (!_isExecuting)
		{
			EndRunningMessage();
			return;
		}

		_timesRunningMessage = RunningMessageMinimum > TimeSpan.Zero || RunningMessageDelay > TimeSpan.Zero;
		_awaitsRunEnd = _timesRunningMessage;
		_ = _runningMessage.ShowAfterAsync(TimeSpan.Zero, Clock);
	}

	// Checked after each render, as choosing another document changes it too
	private async Task ReportRunningMessageAsync()
	{
		if (IsRunningMessageShown != _reportedRunningMessage)
		{
			_reportedRunningMessage = IsRunningMessageShown;
			await RunSafelyAsync(() => RunningMessageShownChanged.InvokeAsync(_reportedRunningMessage), "report its running message");
		}
	}
}

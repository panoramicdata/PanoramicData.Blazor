using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor;

/// <summary>
/// A versatile development environment component with splitter-based layout.
/// </summary>
public partial class PDStudio : PDComponentBase, IDisposable
{
	private CancellationTokenSource? _cancellationTokenSource;
	private readonly EventHandler<KeyboardInfo> _onGlobalKeyDown;

	// One run at a time, whichever document it belongs to; what it leaves is per document (PDStudio.DocumentRuns.cs)
	private bool _isExecuting;
	private string _currentCode = string.Empty;

	/// <summary>
	/// Gets the tabular results of the last execution, when the service returned them, for example to download; with
	/// documents, the shown document's. With <see cref="PDStudioOptions.RunningMessageDelayMs"/>, the previous execution's
	/// until the running message shows or the new one ends.
	/// </summary>
	public PDStudioResultSet? ResultSet => ShownOutput.PreviousView is { } previous ? previous.ResultSet : ShownOutput.ResultSet;

	// Shortcut key for execute functionality
	private readonly ShortcutKey _executeShortcut = ShortcutKey.Create("ctrl-enter");

	[Inject] private ILogger<PDStudio> Logger { get; set; } = null!;

	[Inject] private IGlobalEventService GlobalEventService { get; set; } = null!;

	/// <summary>
	/// Gets or sets the studio service for code execution.
	/// </summary>
	[Parameter] public IPDStudioService? StudioService { get; set; }

	/// <summary>
	/// Gets or sets the configuration options.
	/// </summary>
	[Parameter] public PDStudioOptions Options { get; set; } = new();

	/// <summary>
	/// Event callback for when code is executed.
	/// </summary>
	[Parameter] public EventCallback<string> OnCodeExecuted { get; set; }

	/// <summary>
	/// Event callback for when the editor's code changes, whether by typing, New or loading an example.
	/// </summary>
	[Parameter] public EventCallback<string> CodeChanged { get; set; }

	/// <summary>
	/// Called when New is clicked, before anything is cleared: return false to keep the code and results,
	/// for example when the user chooses to keep unsaved changes.
	/// </summary>
	[Parameter] public Func<Task<bool>>? ConfirmNewAsync { get; set; }

	/// <summary>
	/// Gets the code currently in the editor.
	/// </summary>
	public string Code => _currentCode;

	/// <summary>
	/// Event callback for when execution state changes: true when a run starts, false when it ends, however it ends.
	/// </summary>
	[Parameter] public EventCallback<bool> OnExecutionStateChanged { get; set; }

	// The state last given to OnExecutionStateChanged, so each change is reported once.
	private bool? _reportedExecuting;

	// The service whose running state and status the studio last took.
	private IPDStudioService? _stateTakenFrom;

	/// <summary>
	/// Event callback for when logging visibility changes.
	/// </summary>
	[Parameter] public EventCallback<bool> OnLoggingVisibilityChanged { get; set; }

	/// <summary>
	/// Event callback for when the user clicks a result grid row, or presses Enter on one. While it is bound,
	/// rows show a pointer and a hover highlight and can be focused.
	/// </summary>
	[Parameter] public EventCallback<PDStudioResultRowClickEventArgs> OnResultRowClick { get; set; }

	/// <summary>
	/// Initializes a new instance of the <see cref="PDStudio"/> class.
	/// </summary>
	public PDStudio()
	{
		// Which object raised the key press is of no interest, only which keys it was.
		_onGlobalKeyDown = (_, keyboardInfo) => OnGlobalKeyDown(keyboardInfo);
	}

	/// <summary>Gets or sets the code editor; set by the markup's <c>@ref</c>.</summary>
	internal PDMonacoEditor? EditorRef { get; set; }

	/// <summary>Gets or sets the results pane; set by the markup's <c>@ref</c>.</summary>
	internal PDStudioResults? ResultsRef { get; set; }

	/// <summary>
	/// Gets or sets the data provider for the graph data.
	/// </summary>
	[Parameter]
	public IDataProviderService<GraphData>? DataProvider { get; set; }

	/// <summary>
	/// Custom content for the editor toolbar.
	/// </summary>
	[Parameter] public RenderFragment? EditorToolbarContent { get; set; }

	/// <summary>
	/// Gets or sets content shown in place of the code editor, such as another kind of editor; null shows the code
	/// editor. The code editor stays in the page, hidden, so its code and undo history are still there when this is
	/// cleared. Give it as an attribute, as content written between the tags is never null.
	/// </summary>
	[Parameter] public RenderFragment? EditorContent { get; set; }

	/// <summary>
	/// Gets or sets what Execute runs while <see cref="EditorContent"/> shows, such as the text of the host's own editor;
	/// null runs the code editor's code, as it does while the code editor shows.
	/// </summary>
	[Parameter] public Func<string>? EditorContentCode { get; set; }

	// What Execute runs: the host's editor's text while it shows in the code editor's place, otherwise the code editor's
	private string CodeToRun => HidesCodeEditor && EditorContentCode is not null ? EditorContentCode() : _currentCode;

	// Whether the last render hid the code editor, so it can be laid out again once it is back
	private bool _editorContentShown;

	/// <inheritdoc />
	protected override void OnInitialized()
	{
		// Subscribe to service events if available
		if (StudioService != null)
		{
			StudioService.ExecutionEvent += OnStudioExecutionEvent;
		}

		// Subscribe to global keyboard events
		GlobalEventService.KeyDownEvent += _onGlobalKeyDown;

		base.OnInitialized();
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			// Register the Ctrl+Enter shortcut for execution
			GlobalEventService.RegisterShortcutKey(_executeShortcut);

			// Ctrl+Enter runs the code, so the editor's own (Insert Line Below) is turned off; the editor applies it
			// once Monaco has created it
			await RunOnEditorAsync(e => e.DisableKeyBindingAsync(13, ctrlKey: true), "disable Ctrl+Enter");
			await LeaveEditorKeysAloneAsync();
		}

		await SwitchDocumentAsync();
		await ReportCursorPositionAsync();
		await RelayOutEditorIfBackAsync();
		await ReportActiveTabAsync();
		await ReportRunningMessageAsync();
		await InitializeLeftPanelHandleAsync();
		await ApplyMainSplitSizesAsync();

		// Logging integration is handled through direct method calls
		await base.OnAfterRenderAsync(firstRender);
	}

	// Hidden, the code editor had no size to lay out to
	private async Task RelayOutEditorIfBackAsync()
	{
		if (_editorContentShown && !HidesCodeEditor)
		{
			await RefreshEditorLayoutAsync();
		}

		_editorContentShown = HidesCodeEditor;
	}

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		// First, as everything after it finds documents through it
		TakeDocuments();

		// A service's state is taken once, when it is given: taking it on every render would let a host re-rendering
		// after a run replace the studio's own status, such as Cancelled, with the service's.
		if (StudioService != null && !ReferenceEquals(StudioService, _stateTakenFrom))
		{
			_stateTakenFrom = StudioService;
			_isExecuting = StudioService.IsExecuting;
			RunOutput.ExecutionStatus = StudioService.CurrentStatus.ToDisplayString();
			TakeRunningMessage();
		}

		TakeLeftPanelWidth();
		TakeMainSplitSizes();
		TakeShownDocumentCode();
		base.OnParametersSet();
	}

	private void OnGlobalKeyDown(KeyboardInfo keyboardInfo)
	{
		// Check if the pressed key combination matches our execute shortcut
		if (_executeShortcut.IsMatch(keyboardInfo.Key, keyboardInfo.Code, keyboardInfo.AltKey, keyboardInfo.CtrlKey, keyboardInfo.ShiftKey))
		{
			// Trigger execution asynchronously
			InvokeAsync(() => RunSafelyAsync(OnExecuteShortcutAsync, "run the code"));
		}
	}

	private void OnStudioExecutionEvent(object? sender, StudioExecutionEventArgs e)
	{
		InvokeAsync(() => RunSafelyAsync(async () =>
		{
			await ApplyExecutionEventAsync(e);
			StateHasChanged();
		}, "show the service's progress"));
	}

	// Event handlers run outside any caller's try/catch, so a failure is logged rather than allowed to take the host down.
	private async Task RunSafelyAsync(Func<Task> action, string what)
	{
		try
		{
			await action();
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "PDStudio could not {What}", what);
		}
	}

	// Editor calls go through JavaScript, which fails once the browser has gone.
	private async Task RunOnEditorAsync(Func<PDMonacoEditor, Task> action, string what)
	{
		if (EditorRef is null)
		{
			return;
		}

		try
		{
			await action(EditorRef);
		}
		catch (Exception ex)
		{
			Logger.LogWarning(ex, "PDStudio could not {What} in the editor", what);
		}
	}

	private async Task ApplyExecutionEventAsync(StudioExecutionEventArgs e)
	{
		switch (e.EventType)
		{
			case StudioExecutionEventType.Started:
				TakeStarted(e);
				break;

			case StudioExecutionEventType.UpdateOutput:
				await ShowOutputAsync(e);
				break;

			case StudioExecutionEventType.Progress:
				RunOutput.ExecutionStatus = e.Status;
				break;

			case StudioExecutionEventType.Log:
				LogToComponent(e.LogLevel, e.Status);
				break;

			case StudioExecutionEventType.Error:
				await EndExecutionWithErrorAsync(e);
				break;

			case StudioExecutionEventType.Completed:
			case StudioExecutionEventType.Cancelled:
				await EndExecutionAsync(e);
				break;

			default:
				// OutputComplete changes nothing here: the output has already been shown as it arrived.
				break;
		}
	}

	private void TakeStarted(StudioExecutionEventArgs e)
	{
		// A run the service started itself belongs to the document shown
		if (!_isExecuting)
		{
			StartRun();
		}

		_isExecuting = true;
		RunOutput.ExecutionStatus = e.Status;
		LogInformation("Execution started: {0}", e.Status);
	}

	private async Task ShowOutputAsync(StudioExecutionEventArgs e)
	{
		await ShowResultsAsync(e.Output);

		// If we have a specific status (like timeout), keep it instead of overriding
		if (!string.IsNullOrWhiteSpace(e.Status))
		{
			RunOutput.ExecutionStatus = e.Status;
		}
	}

	private async Task EndExecutionWithErrorAsync(StudioExecutionEventArgs e)
	{
		_isExecuting = false; // End execution on error
		EndRun(PDStudioTabBadgeKind.Error);

		// For timeout errors, use the specific timeout message
		RunOutput.ExecutionStatus = e.Status.Contains("Timed out after") ? e.Status : $"Error: {e.Status}";

		LogError("Execution error: {0}", e.Status);

		EndServicesOwnRun();
		await NotifyExecutionStateChangedAsync();
	}

	private async Task EndExecutionAsync(StudioExecutionEventArgs e)
	{
		_isExecuting = false;
		EndRun(e.EventType == StudioExecutionEventType.Completed ? PDStudioTabBadgeKind.Success : PDStudioTabBadgeKind.Neutral);
		RunOutput.ExecutionStatus = e.EventType == StudioExecutionEventType.Completed ?
			StudioExecutionStatus.Complete.ToDisplayString() :
			StudioExecutionStatus.Cancelled.ToDisplayString();
		if (e.EventType == StudioExecutionEventType.Completed)
		{
			LogSuccess($"Execution Completed: {e.Status}");
		}
		else
		{
			LogInformation("Execution {0}: {1}", e.EventType, e.Status);
		}

		EndServicesOwnRun();
		await NotifyExecutionStateChangedAsync();
	}

	// A run the service started itself ends on its event; one the studio started ends once the service's call returns
	private void EndServicesOwnRun()
	{
		if (_cancellationTokenSource is null)
		{
			EndRunningMessage();
		}
	}

	// A run can end through a service event and then through ExecuteCode's finally; both report, so only a change counts.
	private async Task NotifyExecutionStateChangedAsync()
	{
		if (_reportedExecuting == _isExecuting)
		{
			return;
		}

		_reportedExecuting = _isExecuting;
		if (OnExecutionStateChanged.HasDelegate)
		{
			var isExecuting = _isExecuting;
			await RunSafelyAsync(() => OnExecutionStateChanged.InvokeAsync(isExecuting), "report the run's state");
		}
	}

	// Gives the run's document its output, replacing whatever it held, and shows it when that document shows
	private async Task ShowResultsAsync(string output)
	{
		var run = RunOutput;
		run.ResultsContent = output;
		run.ResultSet = null;
		if (ResultsRef != null && run == ShownOutput && !run.IsViewKept)
		{
			await ResultsRef.UpdateResults(output);
		}
	}

	// The toolbar's clicks reach host code (EditorContentCode, ConfirmNewAsync, CodeChanged and the Execute menu), whose
	// failure is logged rather than allowed to end the circuit
	private Task OnPlayCancelClickSafelyAsync() => RunSafelyAsync(OnPlayCancelClick, "run the code");

	private Task NewSafelyAsync() => RunSafelyAsync(NewAsync, "start a new document");

	private Task OnExampleClickSafelyAsync(string key) => RunSafelyAsync(() => OnExampleClick(key), "load an example");

	private Task OnExecuteMenuClickAsync(string key) => RunSafelyAsync(() => ExecuteMenuClick.InvokeAsync(key), "handle the Execute menu");

	// Ctrl+Enter runs or stops the shown document, so it neither stops nor joins another document's run
	private Task OnExecuteShortcutAsync() => IsRunningElsewhere ? Task.CompletedTask : OnPlayCancelClick();

	// While code runs, Execute is Cancel on every document (or disabled beside its own Cancel), so it stops the one run
	private async Task OnPlayCancelClick()
	{
		if (_isExecuting)
		{
			await CancelExecution();
		}
		else
		{
			await ExecuteCode();
		}
	}

	private async Task ExecuteCode()
	{
		var code = CodeToRun;
		if (StudioService == null || string.IsNullOrWhiteSpace(code))
		{
			return;
		}

		try
		{
			_cancellationTokenSource = new CancellationTokenSource();
			StartRun();
			_isExecuting = true;
			RunOutput.ExecutionStatus = StudioExecutionStatus.Starting.ToDisplayString();

			await NotifyExecutionStateChangedAsync();

			StateHasChanged();

			await RunCodeAsync(StudioService, code, _cancellationTokenSource.Token);
			EndRun(PDStudioTabBadgeKind.Success);
		}
		catch (OperationCanceledException)
		{
			EndRun(PDStudioTabBadgeKind.Neutral);
			RunOutput.ExecutionStatus = StudioExecutionStatus.Cancelled.ToDisplayString();
			LogInformation("Code execution was cancelled");
		}
		catch (Exception ex)
		{
			EndRun(PDStudioTabBadgeKind.Error);
			RunOutput.ExecutionStatus = $"Error: {ex.Message}";
			LogError("Error executing code: {0}", ex.Message);
		}
		finally
		{
			_isExecuting = false;
			_cancellationTokenSource?.Dispose();
			_cancellationTokenSource = null;
			EndRunningMessage();
			await NotifyExecutionStateChangedAsync();
			StateHasChanged();
		}
	}

	// Clears the previous results, executes the code with the timeout from the options, and shows what it returns.
	private async Task RunCodeAsync(IPDStudioService studioService, string code, CancellationToken cancellationToken)
	{
		await ClearResultsAsync(RunOutput);

		if (studioService is IPDStudioResultSetService tabular
			&& await tabular.ExecuteResultSetAsync(code, RunLanguage, Options.ExecutionTimeoutSeconds, cancellationToken) is { } resultSet)
		{
			EndRunningMessage();
			RunOutput.ResultSet = resultSet;
			RunOutput.ExecutionStatus = StudioExecutionStatus.Complete.ToDisplayString();
			await NotifyCodeExecutedAsync(code);
			LogRunEnded(resultSet.DurationText is { } duration
				? $"{resultSet.RowCountText} returned in {duration}"
				: $"{resultSet.RowCountText} returned");
			return;
		}

		var result = await studioService.ExecuteCodeAsync(
			code,
			RunLanguage,
			null,
			Options.ExecutionTimeoutSeconds,
			cancellationToken);

		EndRunningMessage();
		await ShowResultsAsync(result);
		await NotifyCodeExecutedAsync(code);

		LogRunEnded("Code execution completed successfully");
	}

	private async Task NotifyCodeExecutedAsync(string code)
	{
		if (OnCodeExecuted.HasDelegate)
		{
			await OnCodeExecuted.InvokeAsync(code);
		}
	}

	private async Task ClearResultsAsync(PDStudioDocumentOutput output)
	{
		output.ResultsContent = string.Empty;
		output.ResultSet = null;
		if (ResultsRef != null && output == ShownOutput && !output.IsViewKept)
		{
			await ResultsRef.ClearResults();
		}
	}

	private async Task CancelExecution()
	{
		if (_cancellationTokenSource != null)
		{
			// show "Cancelling..." before cancelling: the cancellation can complete the execution, which sets
			// "Cancelled", and writing "Cancelling..." afterwards would overwrite it (issue #176)
			RunOutput.ExecutionStatus = StudioExecutionStatus.Cancelling.ToDisplayString();
			await _cancellationTokenSource.CancelAsync();
			await Task.Delay(100); // Brief delay to show cancelling status
		}
	}
	private async Task OnCodeChanged(string code)
	{
		_currentCode = code;
		await CodeChanged.InvokeAsync(code);
	}

	/// <summary>
	/// Replaces the code in the editor, for example with a file the host has opened; with documents, the shown document's.
	/// </summary>
	public async Task SetCodeAsync(string code)
	{
		if (ShownDocumentKey is { } key)
		{
			await SetDocumentCodeAsync(key, code);
			return;
		}

		_currentCode = code;
		await CodeChanged.InvokeAsync(code);
		await RunOnEditorAsync(e => e.SetMonacoValueAsync(code), "set the code");
		StateHasChanged();
	}

	/// <summary>
	/// Inserts text at the editor's cursor, replacing any selection, for example a table name the user picked.
	/// The editor then reports the new code through <see cref="CodeChanged"/>.
	/// </summary>
	public Task InsertTextAsync(string text)
		=> RunOnEditorAsync(e => e.InsertTextAsync(text), "insert text");

	/// <summary>
	/// Does what the New button does: asks <see cref="ConfirmNewAsync"/> first, then clears the code and results.
	/// For a host that offers New in its own menu, with <see cref="PDStudioOptions.ShowNewButton"/> off.
	/// </summary>
	public async Task NewAsync()
	{
		if (ConfirmNewAsync is not null && !await ConfirmNewAsync())
		{
			return;
		}

		await SetCodeAsync(string.Empty);
		ShownOutput.ForgetResults();
		await ClearResultsAsync(ShownOutput);

		LogToShown("New document created");
	}

	private async Task OnExampleClick(string key)
	{
		var examples = CurrentExamples;
		if (!key.StartsWith(_examplePrefix, StringComparison.Ordinal)
			|| !int.TryParse(key.AsSpan(_examplePrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var index)
			|| index >= examples.Count)
		{
			return;
		}

		var example = examples[index];
		await SetCodeAsync(example.Code);

		LogToShown($"Example loaded: {example.Name}");
	}

	/// <summary>
	/// Logs a message about the run to the standard logger and the run's Messages tab.
	/// </summary>
	private void LogToComponent(LogLevel level, string message, params object[] args)
	{
		// Without arguments the message is plain text, such as a service's status, and may contain braces.
		AddMessage(RunOutput, level, args.Length == 0 ? message : string.Format(CultureInfo.InvariantCulture, message, args), false);
	}

	// A successful outcome: Information to the logger and the level filter, styled as a success on the tab.
	private void LogSuccess(string text) => AddMessage(RunOutput, LogLevel.Information, text, true);

	// Something done to the document shown, such as New, whatever else is running
	private void LogToShown(string text) => AddMessage(ShownOutput, LogLevel.Information, text, false);

	private void AddMessage(PDStudioDocumentOutput output, LogLevel level, string text, bool isSuccess)
	{
		var serverLogLevel = ServerLogLevelOf(level);
		if (Logger.IsEnabled(serverLogLevel))
		{
			Logger.Log(serverLogLevel, "{Message}", text);
		}

		output.AddMessage(new PDStudioMessage(DateTime.UtcNow, level, text) { IsSuccess = isSuccess }, Options.MaxMessages);
	}

	// A Messages line's level in the server log: its own, or the host's cap below it; a line at None stays out
	private LogLevel ServerLogLevelOf(LogLevel level)
		=> Options.MessagesServerLogMaxLevel is { } max && level > max && level != LogLevel.None ? max : level;

	/// <summary>
	/// Logs an information message to both loggers.
	/// </summary>
	private void LogInformation(string message, params object[] args)
	{
		LogToComponent(LogLevel.Information, message, args);
	}

	/// <summary>
	/// Logs an error message to both loggers.
	/// </summary>
	private void LogError(string message, params object[] args)
	{
		LogToComponent(LogLevel.Error, message, args);
	}

	/// <summary>
	/// Changes the code editor's options while the studio is open, such as its tab size or whether it suggests as you
	/// type. Options given before the editor has started are applied once it has.
	/// </summary>
	public Task UpdateEditorOptionsAsync(EditorUpdateOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);
		return RunOnEditorAsync(e => e.UpdateOptions(options), "update its options");
	}

	/// <summary>
	/// Forces the Monaco editor to refresh its layout.
	/// This can be called when the container size changes.
	/// </summary>
	public async Task RefreshEditorLayoutAsync()
	{
		await RunOnEditorAsync(e => e.ForceLayoutUpdateAsync(), "refresh the layout");
	}

	/// <inheritdoc />
	public void Dispose()
	{
		if (StudioService != null)
		{
			StudioService.ExecutionEvent -= OnStudioExecutionEvent;
		}

		// Unsubscribe from global keyboard events
		GlobalEventService.KeyDownEvent -= _onGlobalKeyDown;

		// Unregister the shortcut key
		GlobalEventService.UnregisterShortcutKey(_executeShortcut);

		try
		{
			_cancellationTokenSource?.Cancel();
			_cancellationTokenSource?.Dispose();
		}
		catch (Exception ex)
		{
			// Cancelling runs the execution's own callbacks, and disposal must not fail because of them.
			Logger.LogWarning(ex, "PDStudio could not cancel its execution while being disposed");
		}

		_runningMessage.Dispose();
		DisposeLeftPanelInterop();
		GC.SuppressFinalize(this);
	}
}

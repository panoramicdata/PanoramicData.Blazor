namespace PanoramicData.Blazor;

/// <summary>
/// What runs leave for one of a <see cref="PDStudio"/>'s documents, or for its one editor without documents: the results,
/// the messages, the status and how the last run ended.
/// </summary>
internal sealed class PDStudioDocumentOutput
{
	/// <summary>Gets or sets the HTML results.</summary>
	internal string ResultsContent { get; set; } = string.Empty;

	/// <summary>Gets or sets the tabular results, shown in place of <see cref="ResultsContent"/>.</summary>
	internal PDStudioResultSet? ResultSet { get; set; }

	/// <summary>Gets the messages, oldest first.</summary>
	internal List<PDStudioMessage> Messages { get; } = [];

	// Where the latest run's messages start in Messages; 0 before any run, and after Clear
	private int _runMessagesStart;

	/// <summary>Gets the messages written since the latest run started, those outside a run after it included; before any
	/// run, every message.</summary>
	internal IEnumerable<PDStudioMessage> LatestRunMessages => Messages.Skip(_runMessagesStart);

	/// <summary>Marks where a run's messages start.</summary>
	internal void StartRunMessages() => _runMessagesStart = Messages.Count;

	/// <summary>Adds a message, dropping the oldest first to keep at most <paramref name="maxMessages"/>.</summary>
	internal void AddMessage(PDStudioMessage message, int maxMessages)
	{
		while (Messages.Count >= Math.Max(1, maxMessages))
		{
			Messages.RemoveAt(0);
			_runMessagesStart = Math.Max(0, _runMessagesStart - 1);
		}

		Messages.Add(message);
	}

	/// <summary>Removes every message.</summary>
	internal void ClearMessages()
	{
		Messages.Clear();
		_runMessagesStart = 0;
	}

	/// <summary>Gets or sets the status bar's text.</summary>
	internal string ExecutionStatus { get; set; } = StudioExecutionStatus.Ready.ToDisplayString();

	/// <summary>Gets or sets the colour of the dot the last run left: success, error, or neutral when stopped; null before
	/// any run ended.</summary>
	internal PDStudioTabBadgeKind? LastRunKind { get; set; }

	/// <summary>Gets or sets whether the document has changed since its last run started.</summary>
	internal bool IsChangedSinceRun { get; set; }

	/// <summary>Gets or sets what showed as a run started, which stays until the running message shows or the run ends.</summary>
	internal PDStudioOutputView? PreviousView { get; set; }

	/// <summary>Gets or sets what showed as a run ended with its running message showing, which stays for the message's
	/// minimum time.</summary>
	internal PDStudioOutputView? HeldView { get; set; }

	/// <summary>Gets the output as it is now.</summary>
	internal PDStudioOutputView CurrentView
		=> new(ResultsContent, ResultSet, ExecutionStatus, LastRunKind, IsChangedSinceRun, [.. LatestRunMessages]);

	/// <summary>Gets what to show of the output.</summary>
	internal PDStudioOutputView ShownView => PreviousView ?? HeldView ?? CurrentView;

	/// <summary>Gets whether what shows is not the output as it is now.</summary>
	internal bool IsViewKept => PreviousView is not null || HeldView is not null;

	/// <summary>Empties the results, and the previous run's if they still show.</summary>
	internal void ForgetResults()
	{
		ResultsContent = string.Empty;
		ResultSet = null;
		PreviousView = PreviousView is null ? null : PreviousView with { ResultsContent = string.Empty, ResultSet = null };
	}
}

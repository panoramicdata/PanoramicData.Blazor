namespace PanoramicData.Blazor;

/// <summary>
/// The line a run that returned ends on: the studio's own success line, or the line the host gives through
/// <see cref="RunOutcome"/>.
/// </summary>
public partial class PDStudio
{
	/// <summary>
	/// Gets or sets what says how a run ended, asked once its service returns, with HTML or a result set: the outcome's line
	/// ends the run's messages in place of the studio's own success line, and a blank one writes none, so a run that ended
	/// with errors need not end on a green line. Null, the default, or a null outcome keeps the studio's own line. It sets
	/// only the line: the document's result dot keeps its own rule.
	/// </summary>
	[Parameter] public Func<PDStudioRunOutcome?>? RunOutcome { get; set; }

	// The host's outcome when it gives one, else the studio's own success line
	private void LogRunEnded(string successText)
	{
		if (AskRunOutcome() is not { } outcome)
		{
			LogSuccess(successText);
		}
		else if (!string.IsNullOrWhiteSpace(outcome.Text))
		{
			AddMessage(RunOutput, LevelOf(outcome.Kind), outcome.Text, outcome.Kind == PDStudioTabBadgeKind.Success);
		}
	}

	// A host's outcome that fails is logged, and the run keeps the studio's own line
	private PDStudioRunOutcome? AskRunOutcome()
	{
		if (RunOutcome is not { } runOutcome)
		{
			return null;
		}

		try
		{
			return runOutcome();
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "PDStudio could not ask the host how its run ended");
			return null;
		}
	}

	private static LogLevel LevelOf(PDStudioTabBadgeKind kind) => kind switch
	{
		PDStudioTabBadgeKind.Error => LogLevel.Error,
		PDStudioTabBadgeKind.Warning => LogLevel.Warning,
		_ => LogLevel.Information
	};
}

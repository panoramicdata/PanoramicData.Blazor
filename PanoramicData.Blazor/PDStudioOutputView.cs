namespace PanoramicData.Blazor;

/// <summary>
/// What a <see cref="PDStudio"/> shows of a document's output at one moment, kept so that it can go on showing after the
/// output itself has changed.
/// </summary>
/// <param name="ResultsContent">The HTML results.</param>
/// <param name="ResultSet">The tabular results, shown in place of <paramref name="ResultsContent"/>.</param>
/// <param name="ExecutionStatus">The status bar's text.</param>
/// <param name="LastRunKind">How the last run ended, for the document's result dot.</param>
/// <param name="IsChangedSinceRun">Whether the document had changed since that run started.</param>
/// <param name="RunMessages">The messages written since that run started.</param>
internal sealed record PDStudioOutputView(
	string ResultsContent,
	PDStudioResultSet? ResultSet,
	string ExecutionStatus,
	PDStudioTabBadgeKind? LastRunKind,
	bool IsChangedSinceRun,
	IReadOnlyList<PDStudioMessage> RunMessages);

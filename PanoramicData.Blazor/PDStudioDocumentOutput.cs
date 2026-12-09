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

	/// <summary>Gets or sets the status bar's text.</summary>
	internal string ExecutionStatus { get; set; } = StudioExecutionStatus.Ready.ToDisplayString();

	/// <summary>Gets or sets the colour of the dot the last run left: success, error, or neutral when stopped; null before
	/// any run ended.</summary>
	internal PDStudioTabBadgeKind? LastRunKind { get; set; }

	/// <summary>Gets or sets whether the document has changed since its last run started.</summary>
	internal bool IsChangedSinceRun { get; set; }
}

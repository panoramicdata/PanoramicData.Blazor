using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor;

/// <summary>
/// Where the code editor's cursor is in the document shown, for a host's footer.
/// </summary>
public partial class PDStudio
{
	// Where the cursor was left in each document's model, by key, and in the editor's own model without documents
	private readonly Dictionary<string, PDMonacoCursorPosition> _documentCursors = new(StringComparer.Ordinal);
	private PDMonacoCursorPosition? _editorCursor;

	// The position last given to CursorPositionChanged, so each is raised once
	private PDStudioCursorPosition? _reportedCursor;
	private bool _hasReportedCursor;

	/// <summary>
	/// Raised with where the code editor's cursor is in the document shown: when the cursor moves or the selection changes,
	/// and when another document is chosen, with where its cursor was left (line 1, column 1 for one never focused). Raised
	/// with null while the code editor is hidden, as when the chosen document shows in the host's own editor.
	/// </summary>
	[Parameter] public EventCallback<PDStudioCursorPosition?> CursorPositionChanged { get; set; }

	// Bound only while the host listens, as the browser then reports every move; no receiver, as nothing the studio shows
	// depends on the cursor, so a move does not render it
	private EventCallback<PDMonacoCursorPosition> EditorCursorPositionChanged
		=> CursorPositionChanged.HasDelegate ? new(null, (Func<PDMonacoCursorPosition, Task>)OnEditorCursorMovedAsync) : default;

	// Null while the code editor is hidden; line 1, column 1 in a model the browser has reported nothing for
	private PDStudioCursorPosition? ShownCursorPosition
	{
		get
		{
			if (HidesCodeEditor)
			{
				return null;
			}

			var key = ShownDocumentKey;
			var known = key is null ? _editorCursor : _documentCursors.GetValueOrDefault(key);
			return known is null ? new(key, 1, 1, 0) : new(key, known.LineNumber, known.Column, known.SelectionLength);
		}
	}

	// The key is the document the move was made in, which may no longer be the one showing
	private Task OnEditorCursorMovedAsync(PDMonacoCursorPosition position)
	{
		if (position.ModelKey is null)
		{
			_editorCursor = position;
		}
		else if (FindDocument(position.ModelKey) is not null)
		{
			_documentCursors[position.ModelKey] = position;
		}

		return ReportCursorPositionAsync();
	}

	private async Task ReportCursorPositionAsync()
	{
		var position = ShownCursorPosition;
		if (!CursorPositionChanged.HasDelegate || (_hasReportedCursor && position == _reportedCursor))
		{
			return;
		}

		_hasReportedCursor = true;
		_reportedCursor = position;
		await RunSafelyAsync(() => CursorPositionChanged.InvokeAsync(position), "report the cursor's position");
	}

	private void ForgetGoneCursorPositions()
	{
		foreach (var key in _documentCursors.Keys.Where(key => FindDocument(key) is null).ToList())
		{
			_documentCursors.Remove(key);
		}
	}
}

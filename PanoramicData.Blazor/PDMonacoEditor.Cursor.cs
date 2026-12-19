using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor;

/// <summary>
/// Where the cursor is, reported by the browser with the document it moved in.
/// </summary>
public partial class PDMonacoEditor
{
	// Whether the browser has been asked to report cursor moves, which it then does for the editor's life
	private bool _isTrackingCursor;

	/// <summary>
	/// Raised when the cursor moves or the selection changes, including when another document's model shows, with where
	/// the cursor is in the document it moved in. The browser reports moves only while this is bound.
	/// </summary>
	[Parameter] public EventCallback<PDMonacoCursorPosition> CursorPositionChanged { get; set; }

	/// <summary>Called by the browser when the cursor moves or the selection changes.</summary>
	/// <param name="modelKey">The key of the document it moved in, or null for the editor's own model.</param>
	/// <param name="lineNumber">The cursor's line, from 1.</param>
	/// <param name="column">The cursor's column, from 1.</param>
	/// <param name="selectionLength">How many characters are selected.</param>
	[JSInvokable]
	public Task OnCursorPositionChangedAsync(string? modelKey, int lineNumber, int column, int selectionLength)
		=> InvokeHostSafelyAsync(
			() => CursorPositionChanged.InvokeAsync(new PDMonacoCursorPosition(modelKey, lineNumber, column, selectionLength)),
			nameof(CursorPositionChanged));

	// Asked once the editor exists and someone listens, as each move is then a call from the browser
	private async Task TrackCursorAsync()
	{
		if (_isTrackingCursor || !_isEditorInitialised || !CursorPositionChanged.HasDelegate)
		{
			return;
		}

		_isTrackingCursor = true;
		await RunOnModuleAsync("trackCursor", _editorKey, _objRef).ConfigureAwait(true);
	}
}

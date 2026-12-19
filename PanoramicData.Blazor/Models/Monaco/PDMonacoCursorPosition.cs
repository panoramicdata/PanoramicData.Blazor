namespace PanoramicData.Blazor.Models.Monaco;

/// <summary>
/// Where the cursor is in a <see cref="PDMonacoEditor"/>, in the document whose model it moved in.
/// </summary>
/// <param name="ModelKey">The key the document was shown with, or null for the editor's own model.</param>
/// <param name="LineNumber">The cursor's line, from 1.</param>
/// <param name="Column">The cursor's column, from 1, counting a tab as one.</param>
/// <param name="SelectionLength">How many characters are selected, in every selection, a line break counting one; 0 with none.</param>
public sealed record PDMonacoCursorPosition(string? ModelKey, int LineNumber, int Column, int SelectionLength);

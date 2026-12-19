namespace PanoramicData.Blazor.Models;

/// <summary>
/// Where the code editor's cursor is in the document a <see cref="PDStudio"/> shows, for a footer's Ln and Col.
/// </summary>
/// <param name="DocumentKey">The document's key, or null when the studio has no documents.</param>
/// <param name="LineNumber">The cursor's line, from 1.</param>
/// <param name="Column">The cursor's column, from 1, counting a tab as one.</param>
/// <param name="SelectionLength">How many characters are selected, in every selection, a line break counting one; 0 with none.</param>
public sealed record PDStudioCursorPosition(string? DocumentKey, int LineNumber, int Column, int SelectionLength);

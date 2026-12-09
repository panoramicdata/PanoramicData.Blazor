namespace PanoramicData.Blazor.Models;

/// <summary>An untitled document renamed in its tab.</summary>
/// <param name="Key">The document's key.</param>
/// <param name="Title">The new title, trimmed and never blank.</param>
public sealed record PDStudioDocumentRenamedEventArgs(string Key, string Title);

/// <summary>A document dragged to another place in the strip.</summary>
/// <param name="Key">The document's key.</param>
/// <param name="ToIndex">Where it was dropped: the index of the document it was dropped on.</param>
public sealed record PDStudioDocumentMovedEventArgs(string Key, int ToIndex);

/// <summary>A document's tab right-clicked, for a host's own menu.</summary>
/// <param name="Key">The document's key.</param>
/// <param name="ClientX">Where it was clicked, across the page.</param>
/// <param name="ClientY">Where it was clicked, down the page.</param>
public sealed record PDStudioDocumentContextMenuEventArgs(string Key, double ClientX, double ClientY);

/// <summary>A document's code changed, whether or not it shows.</summary>
/// <param name="Key">The document's key.</param>
/// <param name="Code">Its code, with LF line endings.</param>
public sealed record PDStudioDocumentCodeChangedEventArgs(string Key, string Code);

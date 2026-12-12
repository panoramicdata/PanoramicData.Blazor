namespace PanoramicData.Blazor.Models;

/// <summary>
/// A document a <see cref="PDStudio"/> holds as a tab. The host owns the list and passes new instances freely: a document
/// is known by its <see cref="Key"/> alone.
/// </summary>
/// <param name="Key">The document's key, unique among the studio's documents.</param>
/// <param name="Title">The tab's title, such as the file's name.</param>
public sealed record PDStudioDocument(string Key, string Title)
{
	/// <summary>Gets the icon before the title, such as the file type's.</summary>
	public string? IconCssClass { get; init; }

	/// <summary>Gets the folder hint shown, muted, only while another document has the same title.</summary>
	public string? Folder { get; init; }

	/// <summary>Gets the tab's tooltip, such as the file's full path.</summary>
	public string? ToolTip { get; init; }

	/// <summary>Gets whether the document has never been saved: its title is in italics and can be renamed by double-click.</summary>
	public bool IsUntitled { get; init; }

	/// <summary>Gets whether the document has unsaved changes, shown as a dot in its close slot.</summary>
	public bool IsUnsaved { get; init; }

	/// <summary>
	/// Gets whether the document is read-only, shown as a lock after its title, and its tab read by a screen reader with
	/// <see cref="PDStudioOptions.ReadOnlyDocumentText"/>; false, the default, changes nothing. The studio only shows it: what
	/// can be done with the document is the host's to decide.
	/// </summary>
	public bool IsReadOnly { get; init; }

	/// <summary>
	/// Gets whether the document's tab can be closed. False hides the tab's × and ignores a middle-click on it, so
	/// <see cref="PDStudio.DocumentCloseRequested"/> is never raised for it, such as for a host's only, untouched tab; true,
	/// the default, changes nothing.
	/// </summary>
	public bool CanClose { get; init; } = true;

	/// <summary>Gets the host's own dot for the tab, in place of the studio's result dot; null for the studio's.</summary>
	public PDStudioTabBadge? Badge { get; init; }

	/// <summary>
	/// Gets classes added to the document's tab, such as one that sets --pd-studio-doc-tab-bar-color to colour tabs by kind;
	/// null or blank, the default, adds none.
	/// </summary>
	public string? CssClass { get; init; }

	/// <summary>Gets whether the document shows in the code editor; false shows the host's EditorContent for it instead.</summary>
	public bool UsesCodeEditor { get; init; } = true;

	/// <summary>Gets the document's language; null for the studio's.</summary>
	public string? Language { get; init; }

	/// <summary>Gets the text the document's editor model starts with; used only when that model is first made.</summary>
	public string InitialCode { get; init; } = string.Empty;
}

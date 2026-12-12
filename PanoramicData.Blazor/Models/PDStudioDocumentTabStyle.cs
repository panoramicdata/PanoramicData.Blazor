namespace PanoramicData.Blazor.Models;

/// <summary>How a <see cref="PDStudio"/>'s document tabs look, set by <see cref="PDStudioOptions.DocumentTabStyle"/>.</summary>
public enum PDStudioDocumentTabStyle
{
	/// <summary>The strip, the tabs and the editor share one background, and the chosen tab has a line under it.</summary>
	Underline,

	/// <summary>
	/// The strip is shaded and the chosen tab takes the editor's colour, joined to it with no line beneath, with the line
	/// across its top instead.
	/// </summary>
	Filled
}

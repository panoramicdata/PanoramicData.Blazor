namespace PanoramicData.Blazor.Models;

/// <summary>
/// How a menu item's text is shortened when it is wider than the menu allows.
/// </summary>
public enum MenuTextTrimming
{
	/// <summary>
	/// The text is shown as it is. Default.
	/// </summary>
	None,

	/// <summary>
	/// The text is kept to one line and cut with an ellipsis at the end.
	/// </summary>
	End,

	/// <summary>
	/// The text is a file path: the first folder and the last folder with the file name stay whole, and the folders
	/// between are cut with an ellipsis, as in "D:\Source\Rep…\Pages\Report.razor". A path too short to have folders
	/// between is cut at the end.
	/// </summary>
	Path
}

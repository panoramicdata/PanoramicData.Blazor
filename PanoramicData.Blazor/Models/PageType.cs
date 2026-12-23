namespace PanoramicData.Blazor.Models;

/// <summary>
/// Says whether a list of items is shown a page at a time.
/// </summary>
public enum PageType
{
	/// <summary>
	/// The items are shown a page at a time.
	/// </summary>
	Paged,

	/// <summary>
	/// Every item is shown.
	/// </summary>
	Unpaged
}

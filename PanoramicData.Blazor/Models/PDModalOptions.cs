namespace PanoramicData.Blazor.Models;

/// <summary>
/// App-wide look of the Yes and No buttons a <see cref="PDModal"/> shows when it is given no buttons of its own. The
/// defaults reproduce PDModal's own look, and <see cref="PDModal.Buttons"/> set on a single PDModal takes precedence.
/// </summary>
public class PDModalOptions
{
	/// <summary>Gets or sets the CSS class of the Yes button.</summary>
	public string YesCssClass { get; set; } = "btn-primary";

	/// <summary>Gets or sets the icon CSS class of the Yes button. Empty shows no icon.</summary>
	public string YesIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the No button.</summary>
	public string NoCssClass { get; set; } = "btn-light";

	/// <summary>Gets or sets the icon CSS class of the No button. Empty shows no icon.</summary>
	public string NoIconCssClass { get; set; } = string.Empty;
}

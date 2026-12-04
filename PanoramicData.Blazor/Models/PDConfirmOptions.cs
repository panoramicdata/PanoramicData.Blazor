namespace PanoramicData.Blazor.Models;

/// <summary>
/// App-wide defaults for every <see cref="PDConfirm"/>. The defaults reproduce PDConfirm's own look, and a parameter set
/// on a single PDConfirm takes precedence over the value here.
/// </summary>
public class PDConfirmOptions
{
	/// <summary>Gets or sets the CSS class of the Yes button.</summary>
	public string YesCssClass { get; set; } = "btn-primary";

	/// <summary>Gets or sets the icon CSS class of the Yes button. Empty shows no icon.</summary>
	public string YesIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the No button.</summary>
	public string NoCssClass { get; set; } = "btn-light";

	/// <summary>Gets or sets the icon CSS class of the No button. Empty shows no icon.</summary>
	public string NoIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the Cancel button.</summary>
	public string CancelCssClass { get; set; } = "btn-light";

	/// <summary>Gets or sets the icon CSS class of the Cancel button. Empty shows no icon.</summary>
	public string CancelIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets whether the close button is shown in the header. Closing with it answers Cancel.</summary>
	public bool ShowClose { get; set; }

	/// <summary>Gets or sets whether pressing Escape closes the dialog. Closing with it answers Cancel.</summary>
	public bool CloseOnEscape { get; set; }

	/// <summary>Gets or sets the dialog's size.</summary>
	public ModalSizes Size { get; set; } = ModalSizes.Large;
}

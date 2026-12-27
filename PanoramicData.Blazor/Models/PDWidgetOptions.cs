namespace PanoramicData.Blazor.Models;

/// <summary>
/// How the buttons of a <see cref="PDWidget"/> look. The defaults reproduce its own look.
/// </summary>
/// <remarks>
/// Set for one widget through <see cref="PDWidget.Options"/>, for every widget on a dashboard through
/// <see cref="PDDashboard.WidgetOptions"/>, or for every widget in an app through
/// <see cref="PanoramicDataBlazorOptions.Widget"/>. The nearest replaces the others rather than adding to them: to change
/// one thing, inject the app's <see cref="PDWidgetOptions"/> and use <c>with</c>.
/// </remarks>
public record PDWidgetOptions
{
	/// <summary>Gets or sets the CSS class of the header's configure button.</summary>
	public string ConfigureCssClass { get; set; } = "btn-sm btn-link p-0 pd-widget-header-btn";

	/// <summary>Gets or sets the icon CSS class of the header's configure button.</summary>
	public string ConfigureIconCssClass { get; set; } = "fas fa-cog";

	/// <summary>Gets or sets the CSS class of the header's edit button, in and out of edit mode.</summary>
	public string EditCssClass { get; set; } = "btn-sm btn-link p-0";

	/// <summary>Gets or sets the icon CSS class of the header's edit button outside edit mode.</summary>
	public string EditIconCssClass { get; set; } = "fas fa-edit";

	/// <summary>Gets or sets the icon CSS class of the header's edit button in edit mode, where it ends editing.</summary>
	public string EditDoneIconCssClass { get; set; } = "fas fa-check";

	/// <summary>Gets or sets the CSS class of the configuration panel's Preview button.</summary>
	public string PreviewCssClass { get; set; } = "btn-sm btn-outline-secondary";

	/// <summary>Gets or sets the icon CSS class of the configuration panel's Preview button. Empty shows no icon.</summary>
	public string PreviewIconCssClass { get; set; } = "fas fa-eye";

	/// <summary>Gets or sets the CSS class of the configuration panel's Cancel button.</summary>
	public string CancelCssClass { get; set; } = "btn-sm btn-outline-danger";

	/// <summary>Gets or sets the icon CSS class of the configuration panel's Cancel button. Empty shows no icon.</summary>
	public string CancelIconCssClass { get; set; } = "fas fa-times";

	/// <summary>Gets or sets the CSS class of the configuration panel's Save button.</summary>
	public string SaveCssClass { get; set; } = "btn-sm btn-primary";

	/// <summary>Gets or sets the icon CSS class of the configuration panel's Save button. Empty shows no icon.</summary>
	public string SaveIconCssClass { get; set; } = string.Empty;
}

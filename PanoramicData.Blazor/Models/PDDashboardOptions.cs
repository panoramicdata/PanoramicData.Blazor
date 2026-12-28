namespace PanoramicData.Blazor.Models;

/// <summary>
/// How the buttons and dialogs of a <see cref="PDDashboard"/> look. The defaults reproduce its own look.
/// </summary>
/// <remarks>
/// Set for one dashboard through <see cref="PDDashboard.Options"/>, or for every dashboard in an app through
/// <see cref="PanoramicDataBlazorOptions.Dashboard"/>. A dashboard's own options replace the app's rather than adding to
/// them: to change one thing, inject the app's <see cref="PDDashboardOptions"/> and use <c>with</c>. A button's CSS class
/// replaces its built-in look. To keep that look and change its colours or size, set the <c>--pd-dashboard-*</c> CSS
/// variables instead.
/// </remarks>
public record PDDashboardOptions
{
	/// <summary>Gets or sets the size of the settings and property overrides dialogs.</summary>
	public ModalSizes DialogSize { get; set; } = ModalSizes.Medium;

	/// <summary>Gets or sets the size of the buttons at the foot of the settings and property overrides dialogs.</summary>
	public ButtonSizes DialogButtonSize { get; set; } = ButtonSizes.Medium;

	/// <summary>Gets or sets the CSS class of the tab bar's add tab button.</summary>
	public string AddTabCssClass { get; set; } = "nav-link pd-dashboard-bar-btn";

	/// <summary>Gets or sets the icon CSS class of the tab bar's add tab button.</summary>
	public string AddTabIconCssClass { get; set; } = "fas fa-plus";

	/// <summary>Gets or sets the CSS class of the tab bar's settings button.</summary>
	public string SettingsCssClass { get; set; } = "nav-link pd-dashboard-bar-btn pd-dashboard-bar-btn-borderless";

	/// <summary>Gets or sets the icon CSS class of the tab bar's settings button.</summary>
	public string SettingsIconCssClass { get; set; } = "fas fa-cog";

	/// <summary>Gets or sets the CSS class of the tab bar's property overrides button.</summary>
	public string OverridesCssClass { get; set; } = "nav-link pd-dashboard-bar-btn";

	/// <summary>Gets or sets the icon CSS class of the tab bar's property overrides button.</summary>
	public string OverridesIconCssClass { get; set; } = "fas fa-sliders-h";

	/// <summary>Gets or sets the CSS class of the tab bar's edit button, in and out of edit mode.</summary>
	public string EditCssClass { get; set; } = "nav-link";

	/// <summary>Gets or sets the icon CSS class of the tab bar's edit button outside edit mode.</summary>
	public string EditIconCssClass { get; set; } = "fas fa-edit";

	/// <summary>Gets or sets the icon CSS class of the tab bar's edit button in edit mode, where it ends editing.</summary>
	public string EditDoneIconCssClass { get; set; } = "fas fa-check";

	/// <summary>Gets or sets the CSS class of a tile's delete button.</summary>
	public string DeleteTileCssClass { get; set; } = "pd-dashboard-tile-btn pd-dashboard-tile-btn-danger";

	/// <summary>Gets or sets the icon CSS class of a tile's delete button.</summary>
	public string DeleteTileIconCssClass { get; set; } = "fas fa-trash-alt";

	/// <summary>Gets or sets the CSS class of a tile's maximize button.</summary>
	public string MaximizeTileCssClass { get; set; } = "pd-dashboard-tile-btn";

	/// <summary>Gets or sets the icon CSS class of a tile's maximize button.</summary>
	public string MaximizeTileIconCssClass { get; set; } = "fas fa-expand";

	/// <summary>Gets or sets the CSS class of the button that restores a maximized tile.</summary>
	public string RestoreTileCssClass { get; set; } = "pd-dashboard-tile-btn";

	/// <summary>Gets or sets the icon CSS class of the button that restores a maximized tile.</summary>
	public string RestoreTileIconCssClass { get; set; } = "fas fa-compress";

	/// <summary>Gets or sets the icon CSS class of the empty tile that adds a widget.</summary>
	public string AddTileIconCssClass { get; set; } = "fas fa-plus fa-lg";

	/// <summary>Gets or sets the CSS class of the buttons in the display mode header.</summary>
	public string DisplayButtonCssClass { get; set; } = "pd-dashboard-display-nav";

	/// <summary>Gets or sets the icon CSS class of the display mode header's previous tab button.</summary>
	public string PreviousTabIconCssClass { get; set; } = "fas fa-chevron-left";

	/// <summary>Gets or sets the icon CSS class of the display mode header's next tab button.</summary>
	public string NextTabIconCssClass { get; set; } = "fas fa-chevron-right";

	/// <summary>Gets or sets the icon CSS class of the button that pauses tab rotation.</summary>
	public string PauseRotationIconCssClass { get; set; } = "fas fa-pause";

	/// <summary>Gets or sets the icon CSS class of the button that resumes tab rotation.</summary>
	public string ResumeRotationIconCssClass { get; set; } = "fas fa-play";

	/// <summary>
	/// Gets or sets the icon CSS class between the dashboard's name and the tab's in the display mode header. Empty shows a dash.
	/// </summary>
	public string DisplaySeparatorIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the settings dialog's Apply button.</summary>
	public string ApplyCssClass { get; set; } = "btn-primary";

	/// <summary>Gets or sets the icon CSS class of the settings dialog's Apply button. Empty shows no icon.</summary>
	public string ApplyIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the settings dialog's Cancel button.</summary>
	public string CancelCssClass { get; set; } = "btn-secondary";

	/// <summary>Gets or sets the icon CSS class of the settings dialog's Cancel button. Empty shows no icon.</summary>
	public string CancelIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the button that adds a property in the settings dialog.</summary>
	public string AddPropertyCssClass { get; set; } = "pd-dashboard-tile-btn";

	/// <summary>Gets or sets the icon CSS class of the button that adds a property in the settings dialog.</summary>
	public string AddPropertyIconCssClass { get; set; } = "fas fa-plus";

	/// <summary>Gets or sets the CSS class of the buttons that remove a property in the settings dialog.</summary>
	public string RemovePropertyCssClass { get; set; } = "pd-dashboard-tile-btn pd-dashboard-tile-btn-danger";

	/// <summary>Gets or sets the icon CSS class of the buttons that remove a property in the settings dialog.</summary>
	public string RemovePropertyIconCssClass { get; set; } = "fas fa-times";

	/// <summary>Gets or sets the CSS class of the property overrides dialog's Done button.</summary>
	public string DoneCssClass { get; set; } = "btn-primary";

	/// <summary>Gets or sets the icon CSS class of the property overrides dialog's Done button. Empty shows no icon.</summary>
	public string DoneIconCssClass { get; set; } = string.Empty;

	/// <summary>Gets or sets the CSS class of the property overrides dialog's Reset to Defaults button.</summary>
	public string ResetCssClass { get; set; } = "btn-secondary";

	/// <summary>Gets or sets the icon CSS class of the property overrides dialog's Reset to Defaults button. Empty shows no icon.</summary>
	public string ResetIconCssClass { get; set; } = string.Empty;
}

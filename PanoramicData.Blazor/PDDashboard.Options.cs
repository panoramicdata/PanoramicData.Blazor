namespace PanoramicData.Blazor;

/// <summary>
/// The look of <see cref="PDDashboard"/>'s own buttons and dialogs: from <see cref="Options"/>, then the app-wide options.
/// </summary>
public partial class PDDashboard
{
	private readonly ToolbarButton _applyButton = new() { Key = "settings-apply", Text = "Apply", ShiftRight = true };
	private readonly ToolbarButton _cancelButton = new() { Key = "settings-cancel", Text = "Cancel" };
	private readonly ToolbarButton _doneButton = new() { Key = "overrides-done", Text = "Done", ShiftRight = true };
	private readonly ToolbarButton _resetButton = new() { Key = "overrides-reset", Text = "Reset to Defaults" };
	private readonly List<ToolbarItem> _settingsButtons;
	private readonly List<ToolbarItem> _overridesButtons;
	private readonly NameField _nameField;
	private readonly NameField _tabNameField;
	private readonly List<SettingField> _settingFields;
	private PDDashboardOptions _appOptions = new();

	/// <summary>
	/// Initializes a new instance of <see cref="PDDashboard"/> with the buttons and settings of its dialogs.
	/// </summary>
	public PDDashboard()
	{
		_settingsButtons = [_applyButton, _cancelButton];
		_overridesButtons = [_resetButton, _doneButton];
		_nameField = new("name", "Dashboard Name", "The dashboard needs a name.", () => RequireNames);
		_tabNameField = new("tab-name", "Tab Name", "The tab needs a name.", () => RequireNames);
		_settingFields = [_nameField, _tabNameField, _columnCountField, _rowHeightField];
	}

	[Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

	/// <summary>
	/// Gets or sets how this dashboard's buttons and dialogs look. Unset uses the app-wide options, set through
	/// <see cref="Extensions.ServiceExtensions.AddPanoramicDataBlazor(IServiceCollection, Action{PanoramicDataBlazorOptions})"/>.
	/// </summary>
	[Parameter]
	public PDDashboardOptions? Options { get; set; }

	/// <summary>
	/// Gets or sets how the buttons of this dashboard's widgets look. An individual widget can override it via its own Options.
	/// </summary>
	[Parameter]
	public PDWidgetOptions? WidgetOptions { get; set; }

	private PDDashboardOptions CurrentOptions => Options ?? _appOptions;

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		var look = CurrentOptions;
		Style(_applyButton, look.ApplyCssClass, look.ApplyIconCssClass);
		Style(_cancelButton, look.CancelCssClass, look.CancelIconCssClass);
		Style(_doneButton, look.DoneCssClass, look.DoneIconCssClass);
		Style(_resetButton, look.ResetCssClass, look.ResetIconCssClass);
	}

	private void LoadAppOptions()
		=> _appOptions = ServiceProvider.GetService(typeof(PDDashboardOptions)) as PDDashboardOptions ?? _appOptions;

	private static void Style(ToolbarButton button, string cssClass, string iconCssClass)
	{
		button.CssClass = cssClass;
		button.IconCssClass = iconCssClass;
	}
}

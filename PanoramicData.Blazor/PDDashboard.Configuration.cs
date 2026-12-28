namespace PanoramicData.Blazor;

/// <summary>
/// The settings of <see cref="PDDashboard"/>: the dashboard configuration dialog.
/// </summary>
public partial class PDDashboard
{
	// Dashboard configuration
	private PDModal? _settingsDialog;
	private bool _isConfiguringDashboard;
	private PDDashboardTab? _configTab;
	private readonly NameField _nameField;
	private readonly NameField _tabNameField;
	private readonly NumberField _columnCountField = new("columns", "Columns", "Columns", 1, 24);
	private readonly NumberField _rowHeightField = new("row-height", "Row Height (px)", "Row Height", 40, 500);
	private readonly List<SettingField> _settingFields;
	private Dictionary<string, string> _configProperties = [];
	private string _newPropertyKey = string.Empty;
	private string _newPropertyValue = string.Empty;

	/// <summary>Gets or sets the settings dialog; set by the markup's <c>@ref</c>.</summary>
	internal PDModal? SettingsDialog
	{
		get => _settingsDialog;
		set => _settingsDialog = value;
	}

	/// <summary>
	/// Gets or sets whether the settings dialog asks for a dashboard name and a tab name. Off by default, when either can be
	/// left blank.
	/// </summary>
	[Parameter]
	public bool RequireNames { get; set; }

	/// <summary>
	/// Gets or sets the host's own header for the settings and property overrides dialogs, in place of the title and the
	/// close cross.
	/// </summary>
	[Parameter]
	public RenderFragment<PDDashboardDialogHeaderContext>? DialogHeader { get; set; }

	private bool CanApplySettings => _settingFields.TrueForAll(setting => setting.Error is null);

	private RenderFragment? HeaderOf(string title, Func<Task> close)
		=> DialogHeader?.Invoke(new(title, EventCallback.Factory.Create(this, close)));

	private async Task OpenDashboardConfigAsync()
	{
		if (ActiveTab is not { } activeTab)
		{
			return;
		}

		// Rotation can change the active tab while the dialog is open
		_configTab = activeTab;
		_nameField.Text = Name ?? string.Empty;
		_tabNameField.Text = activeTab.Name;
		_columnCountField.Open(activeTab.ColumnCount ?? ColumnCount);
		_rowHeightField.Open(activeTab.TileRowHeightPx ?? TileRowHeightPx);
		_configProperties = Properties is not null
			? new Dictionary<string, string>(Properties)
			: [];
		_newPropertyKey = string.Empty;
		_newPropertyValue = string.Empty;
		_isConfiguringDashboard = true;
		await ShowDialogAsync(SettingsDialog).ConfigureAwait(true);
	}

	private Task OnSettingsButtonAsync(string key)
		=> key == "settings-apply" ? ApplyDashboardConfigAsync() : HideDialogAsync(SettingsDialog);

	private void OnSettingsHidden() => _isConfiguringDashboard = false;

	private Task ShowDialogAsync(PDModal? dialog)
	{
		// The dialog's fields are drawn before it is shown
		StateHasChanged();
		return dialog?.ShowAsync() ?? Task.CompletedTask;
	}

	private static Task HideDialogAsync(PDModal? dialog) => dialog?.HideAsync() ?? Task.CompletedTask;

	private async Task ApplyDashboardConfigAsync()
	{
		if (!CanApplySettings)
		{
			return;
		}

		if (_configTab is not null)
		{
			_configTab.Name = _tabNameField.Text;
			_configTab.ColumnCount = _columnCountField.Value;
			_configTab.TileRowHeightPx = _rowHeightField.Value;
		}

		Name = string.IsNullOrWhiteSpace(_nameField.Text) ? null : _nameField.Text.Trim();
		Properties = _configProperties.Count > 0 ? new Dictionary<string, string>(_configProperties) : null;

		await HideDialogAsync(SettingsDialog).ConfigureAwait(true);
		await OnSettingsChanged.InvokeAsync().ConfigureAwait(true);
	}

	private void AddConfigProperty()
	{
		if (!string.IsNullOrWhiteSpace(_newPropertyKey))
		{
			_configProperties[_newPropertyKey.Trim()] = _newPropertyValue;
			_newPropertyKey = string.Empty;
			_newPropertyValue = string.Empty;
		}
	}

	private void RemoveConfigProperty(string key)
	{
		_configProperties.Remove(key);
	}

	private void UpdateConfigProperty(string key, string value)
	{
		_configProperties[key] = value;
	}
}

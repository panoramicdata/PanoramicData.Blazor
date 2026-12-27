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
	private string _configName = string.Empty;
	private string _configTabName = string.Empty;
	private int _configColumnCount;
	private int _configRowHeight;
	private Dictionary<string, string> _configProperties = [];
	private string _newPropertyKey = string.Empty;
	private string _newPropertyValue = string.Empty;

	/// <summary>Gets or sets the settings dialog; set by the markup's <c>@ref</c>.</summary>
	internal PDModal? SettingsDialog
	{
		get => _settingsDialog;
		set => _settingsDialog = value;
	}

	private async Task OpenDashboardConfigAsync()
	{
		if (ActiveTab is not { } activeTab)
		{
			return;
		}

		// Rotation can change the active tab while the dialog is open
		_configTab = activeTab;
		_configName = Name ?? string.Empty;
		_configTabName = activeTab.Name;
		_configColumnCount = activeTab.ColumnCount ?? ColumnCount;
		_configRowHeight = activeTab.TileRowHeightPx ?? TileRowHeightPx;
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
		if (_configTab is not null)
		{
			_configTab.Name = _configTabName;
			_configTab.ColumnCount = _configColumnCount;
			_configTab.TileRowHeightPx = _configRowHeight;
		}

		Name = string.IsNullOrWhiteSpace(_configName) ? null : _configName.Trim();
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

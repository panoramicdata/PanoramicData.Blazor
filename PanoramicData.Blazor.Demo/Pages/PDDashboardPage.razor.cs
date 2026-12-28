using PanoramicData.Blazor.Enums;

namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDDashboardPage
{
	[CascadingParameter] protected EventManager? EventManager { get; set; }

	protected bool DisplayMode { get; set; }
	protected bool ShowName { get; set; } = true;
	protected DisplayModeHeaderContent DisplayModeHeader { get; set; } = DisplayModeHeaderContent.Both;
	protected bool IsRotationEnabled { get; set; }
	protected int RotationIntervalSeconds { get; set; } = 5;
	protected bool ShowMaximize { get; set; }
	protected bool AllowViewModePropertyEdit { get; set; }
	protected PDDashboard? Dashboard { get; set; }
	private List<PDDashboardTab> _tabs = [];

	private string? _name = "Operations Dashboard";
	private Dictionary<string, string>? _dashboardProperties = new()
	{
		["theme"] = "light",
		["region"] = "us-east"
	};

	/// <summary>How the dashboard's own buttons look: changed by the page's settings.</summary>
	protected PDDashboardOptions DashboardOptions { get; } = new();

	/// <summary>How the buttons of every widget on the dashboard look: changed by the page's settings.</summary>
	protected PDWidgetOptions WidgetOptions { get; } = new();

	protected bool RequireNames { get; set; }

	protected bool HasOwnDialogHeader { get; set; }

	protected bool IsEditing { get; set; }

	protected string LookCssClass { get; set; } = string.Empty;

	private string ModeName => (IsEditing, DisplayMode) switch
	{
		(true, _) => "edit mode",
		(_, true) => "display mode",
		_ => "view mode"
	};

	private string ModeHint => (IsEditing, DisplayMode) switch
	{
		(true, _) => "The tick at the right of the tabs ends editing. Every tile shows its maximize button here.",
		(_, true) => "Turn DisplayMode off to go back.",
		_ => "The pencil at the right of the tabs starts editing."
	};

	/// <summary>The clock tile's own setting, which wins over the dashboard's.</summary>
	protected string ClockMaximize
	{
		get => _clockTile?.ShowMaximize switch
		{
			true => "Always",
			false => "Never",
			_ => "Inherit"
		};
		set => _clockTile?.ShowMaximize = value == "Inherit" ? null : value == "Always";
	}

	protected bool HasDialogIcons
	{
		get => DashboardOptions.ApplyIconCssClass.Length > 0;
		set
		{
			DashboardOptions.ApplyIconCssClass = value ? "fas fa-fw fa-check" : string.Empty;
			DashboardOptions.CancelIconCssClass = value ? "fas fa-fw fa-times" : string.Empty;
			DashboardOptions.DoneIconCssClass = value ? "fas fa-fw fa-check" : string.Empty;
			DashboardOptions.ResetIconCssClass = value ? "fas fa-fw fa-undo" : string.Empty;
		}
	}

	protected string WidgetButtons
	{
		get => WidgetOptions.CancelCssClass.Contains("outline", StringComparison.Ordinal) ? "Outline" : "Secondary";
		set
		{
			var isOutline = value == "Outline";
			WidgetOptions.PreviewCssClass = isOutline ? "btn-sm btn-outline-secondary" : "btn-sm btn-secondary";
			WidgetOptions.CancelCssClass = isOutline ? "btn-sm btn-outline-danger" : "btn-sm btn-secondary";
		}
	}

	protected override void OnInitialized()
	{
		_tabs =
		[
			CreateOverviewTab(),
			CreateMetricsTab()
		];
	}

	private void LogEvent(string name, params EventArgument[] args) => EventManager?.Add(new Event(name, args));

	private void OnTileMoved((PDDashboardTile Tile, int NewRow, int NewColumn) args)
		=> LogEvent("OnTileMove", new EventArgument("NewRow", args.NewRow), new EventArgument("NewColumn", args.NewColumn));

	private void OnTileResized((PDDashboardTile Tile, int NewRowSpan, int NewColumnSpan) args)
		=> LogEvent("OnTileResize", new EventArgument("NewRowSpan", args.NewRowSpan), new EventArgument("NewColumnSpan", args.NewColumnSpan));

	private void OnTabAdded(PDDashboardTab tab) => LogEvent("OnTabAdd", new EventArgument("Name", tab.Name));

	private void OnActiveTabChanged(int index) => LogEvent("ActiveTabChanged", new EventArgument("Index", index));

	private void OnTileDeleted() => LogEvent("OnTileDelete");

	private void OnEditModeChanged(bool isEditable)
	{
		IsEditing = isEditable;
		LogEvent("OnEditModeChanged", new EventArgument("IsEditable", isEditable));
	}

	private void OnSettingsChanged()
	{
		// Keep what the user changed, as this page passes both back to the dashboard
		_name = Dashboard?.Name;
		_dashboardProperties = Dashboard?.Properties;
		LogEvent("OnSettingsChanged");
	}
}

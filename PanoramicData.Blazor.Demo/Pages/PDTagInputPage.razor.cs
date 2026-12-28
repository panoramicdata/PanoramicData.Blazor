namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTagInputPage
{
	private static readonly string[] _scheduleSuggestions =
	[
		"Production",
		"Development",
		"Test",
		"Training",
		"ReRun",
		"Demo"
	];

	private static readonly string[] _columnSuggestions =
	[
		"PerClientBandwidthLimitDown",
		"PerClientBandwidthLimitUp",
		"MinimumBitrateSetting",
		"ClientCountTotal",
		"ChannelUtilization",
		"SignalToNoiseRatio",
		"AccessPointUptime",
		"ClientsOnline",
		"NoiseFloor",
		"PacketLossPercent"
	];

	/// <summary>The width of the boxes that show MaxLines.</summary>
	private enum DemoBoxWidth
	{
		Narrow,
		Medium,
		Wide
	}

	/// <summary>How the count of the tags that do not fit is drawn.</summary>
	private enum DemoMoreLook
	{
		Plain,
		Secondary,
		Outline
	}

	private DemoMoreLook MoreLook { get; set; } = DemoMoreLook.Plain;

	private string MoreButtonCssClass => MoreLook == DemoMoreLook.Secondary ? "btn-secondary" : string.Empty;

	private string MoreLookCssClass => MoreLook == DemoMoreLook.Outline ? "pd-taginput-demo-outline" : string.Empty;

	private List<string> ColumnTags { get; set; } = [.. _columnSuggestions.Take(6)];

	private int ColumnMaxLines { get; set; } = 1;

	private DemoBoxWidth ColumnBoxWidth { get; set; } = DemoBoxWidth.Narrow;

	private bool AreColumnsReadOnly { get; set; }

	private string ColumnBoxCssClass => ColumnBoxWidth switch
	{
		DemoBoxWidth.Narrow => "pd-taginput-demo-narrow",
		DemoBoxWidth.Medium => "pd-taginput-demo-medium",
		_ => "pd-taginput-demo-wide"
	};

	protected List<string> BasicTags { get; set; } = [];
	protected List<string> SuggestionTags { get; set; } = ["Production"];
	protected List<string> RestrictedTags { get; set; } = [];
	protected List<string> LimitedTags { get; set; } = [];
	protected List<string> MessageTags { get; set; } = [];
	protected PDTagInput? MessageTagInput { get; set; }
	protected List<string> TemplateTags { get; set; } = ["Demo"];
	protected List<string> ThemedTags { get; set; } = ["Production", "Test"];
	private readonly List<string> _fixedTags = ["Production", "Training", "Demo"];

	// Wizard demo
	protected List<string> WizardTags { get; set; } = [];
	protected string WizardName { get; set; } = string.Empty;
	private string? _wizardResult;

	[CascadingParameter]
	protected EventManager? EventManager { get; set; }

	private void OnLogEvent(string name)
	{
		EventManager?.Add(new Event(name));
	}

	private void OnTagRejected(TagRejectedEventArgs args)
	{
		OnLogEvent($"TagRejected: '{args.Tag}' ({args.Reason})");
	}

	private async Task OnCommitPendingAsync()
	{
		if (MessageTagInput is not null)
		{
			await MessageTagInput.CommitPendingAsync();
		}
	}

	private void OnWizardComplete()
	{
		_wizardResult = $"Completed: {WizardName} [{string.Join(", ", WizardTags)}]";
	}

	private void OnWizardCancel()
	{
		_wizardResult = "Cancelled";
	}
}

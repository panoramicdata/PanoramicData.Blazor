namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTagInputDocumentation
{
	protected List<string> QuickStartTags { get; set; } = ["Production"];

	private const string _example1Code = """
		<PDTagInput @bind-Values="_tags"
		            Suggestions="@(new[] { "Production", "Development", "Test" })" />

		@code {
		    private List<string> _tags = ["Production"];
		}
		""";

	private static readonly string[] _columns =
	[
		"PerClientBandwidthLimitDown",
		"PerClientBandwidthLimitUp",
		"MinimumBitrateSetting",
		"ClientCountTotal",
		"ChannelUtilization",
		"SignalToNoiseRatio",
		"AccessPointUptime",
		"PacketLossPercent"
	];

	private List<string> ManyTags { get; set; } = [.. _columns.Take(6)];

	private const string _manyTagsCode = """
		<PDTagInput @bind-Values="Columns"
		            Suggestions="_columnNames"
		            AllowFreeText="false"
		            MaxLines="1"
		            MoreButtonToolTip="Show all {0} columns" />
		""";
}

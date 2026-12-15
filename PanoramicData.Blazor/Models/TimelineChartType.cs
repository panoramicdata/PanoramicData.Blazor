namespace PanoramicData.Blazor.Models;

/// <summary>
/// Specifies how a <see cref="PanoramicData.Blazor.PDTimeline"/> draws its series.
/// </summary>
public enum TimelineChartType
{
	/// <summary>Each column's series are stacked into one bar, so the bar is their total.</summary>
	StackedBars,

	/// <summary>
	/// Each series is a line through the column centres, on a shared scale, so series are compared rather than summed.
	/// A <see cref="double.NaN"/> value, or a value a column does not carry, breaks the line.
	/// </summary>
	Lines
}

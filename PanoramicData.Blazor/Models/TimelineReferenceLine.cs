namespace PanoramicData.Blazor.Models;

/// <summary>
/// A horizontal line drawn across a <see cref="PanoramicData.Blazor.PDTimeline"/> at a fixed value, such as a warning
/// threshold.
/// </summary>
public class TimelineReferenceLine
{
	/// <summary>Gets or sets the value the line is drawn at, on the same scale as the series values.</summary>
	public double Value { get; set; }

	/// <summary>Gets or sets the text drawn above the right-hand end of the line; empty draws no text.</summary>
	public string Label { get; set; } = string.Empty;

	/// <summary>Gets or sets the line and label colour.</summary>
	public string Colour { get; set; } = "Gray";

	/// <summary>Gets or sets the SVG stroke dash pattern; empty draws a solid line.</summary>
	public string DashArray { get; set; } = "6 4";
}

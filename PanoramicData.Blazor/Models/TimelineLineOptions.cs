namespace PanoramicData.Blazor.Models;

/// <summary>
/// Configuration options for the lines a <see cref="PanoramicData.Blazor.PDTimeline"/> draws when its chart type is
/// <see cref="TimelineChartType.Lines"/>.
/// </summary>
public class TimelineLineOptions
{
	/// <summary>Gets or sets the stroke width of each series line, in pixels.</summary>
	public double Width { get; set; } = 2;

	/// <summary>Gets or sets the radius of the dot drawn for a value with no neighbour to join, in pixels.</summary>
	public double PointRadius { get; set; } = 2.5;
}

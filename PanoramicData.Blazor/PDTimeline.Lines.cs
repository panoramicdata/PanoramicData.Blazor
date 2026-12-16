namespace PanoramicData.Blazor;

/// <summary>
/// Geometry for the <see cref="TimelineChartType.Lines"/> chart type and for reference lines.
/// </summary>
public partial class PDTimeline
{
	/// <summary>An unbroken run of one series' values, in plot pixels.</summary>
	private sealed record LineSegment(int SeriesIndex, string Colour, IReadOnlyList<(double X, double Y)> Points)
	{
		public string PointsAttribute => string.Join(' ', Points.Select(p => string.Create(CultureInfo.InvariantCulture, $"{p.X:0.##},{p.Y:0.##}")));
	}

	/// <summary>A reference line that falls on the plot, with its Y pixel.</summary>
	private sealed record PlacedReferenceLine(TimelineReferenceLine Line, double Y)
	{
		/// <summary>Above the line, or below it when the line is too near the top for the text to fit.</summary>
		public double LabelY => Y < ReferenceLabelHeight ? Y + ReferenceLabelHeight : Y - 3;
	}

	private const double ReferenceLabelHeight = 12;

	private bool IsLineChart => Options.General.ChartType == TimelineChartType.Lines;

	/// <summary>
	/// Splits each series into segments through the column centres, breaking wherever a column has no finite value
	/// for it, so a missing sample is a gap rather than a fall to zero.
	/// </summary>
	private List<LineSegment> GetLineSegments(DataPoint[] points, double axisMax)
	{
		var segments = new List<LineSegment>();
		if (axisMax <= 0)
		{
			return segments;
		}

		for (var series = 0; series < Options.Series.Length; series++)
		{
			AddSeriesSegments(segments, points, series, axisMax);
		}

		return segments;
	}

	private void AddSeriesSegments(List<LineSegment> segments, DataPoint[] points, int series, double axisMax)
	{
		var colour = Options.Series[series].Colour;
		var current = new List<(double X, double Y)>();
		for (var column = 0; column < points.Length; column++)
		{
			if (TryGetSeriesValue(points[column], series, out var value))
			{
				current.Add((ColumnCentreX(column), PlotY(YValueTransform(value), axisMax)));
				continue;
			}

			if (current.Count > 0)
			{
				segments.Add(new LineSegment(series, colour, current));
				current = [];
			}
		}

		if (current.Count > 0)
		{
			segments.Add(new LineSegment(series, colour, current));
		}
	}

	private static bool TryGetSeriesValue(DataPoint? point, int series, out double value)
	{
		value = 0;
		if (point is null || series >= point.SeriesValues.Length || !double.IsFinite(point.SeriesValues[series]))
		{
			return false;
		}

		value = point.SeriesValues[series];
		return true;
	}

	private double ColumnCentreX(int column) => (column * Options.Bar.Width) + (Options.Bar.Width / 2d);

	/// <summary>The reference lines that fall within the axis, from zero to <paramref name="axisMax"/>.</summary>
	private List<PlacedReferenceLine> GetReferenceLines(double axisMax)
	{
		if (axisMax <= 0)
		{
			return [];
		}

		return
		[
			.. Options.YAxis.ReferenceLines
				.Select(r => (Line: r, Plotted: YValueTransform(r.Value)))
				.Where(r => double.IsFinite(r.Plotted) && r.Plotted >= 0 && r.Plotted <= axisMax)
				.Select(r => new PlacedReferenceLine(r.Line, PlotY(r.Plotted, axisMax)))
		];
	}
}

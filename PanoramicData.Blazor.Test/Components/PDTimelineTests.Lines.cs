using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for the <see cref="TimelineChartType.Lines"/> chart type and for reference lines (#480). Columns are 20 pixels
/// wide, so column <c>c</c> is centred on X <c>20c + 10</c>, and day <c>d</c> of January is column <c>d - 1</c>.
/// </summary>
public partial class PDTimelineTests
{
	private static TimelineOptions LineOptions(TimelineYAxisOptions? yAxis = null) => new()
	{
		General = new TimelineGeneralOptions { ChartType = TimelineChartType.Lines },
		Series =
		[
			new TimelineSeries { Label = "Alpha", Colour = "red", Format = "0.#" },
			new TimelineSeries { Label = "Beta", Colour = "blue", Format = "0.#" }
		],
		YAxis = yAxis ?? new TimelineYAxisOptions()
	};

	/// <summary>
	/// Verifies that a timeline left on the default chart type still stacks its bars and draws no lines.
	/// </summary>
	[Fact]
	public void ChartType_DefaultsToStackedBars_WithNoLines()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [4, 8] });

		var timeline = RenderTimeline();

		timeline.FindAll("polyline.tl-series-line").Should().BeEmpty();
		timeline.FindAll("svg.tl-stacked-bar")[1].QuerySelectorAll("rect").Should().HaveCount(2);
	}

	/// <summary>
	/// Verifies that each series is its own line through the column centres, scaled to the largest single value
	/// rather than to a column's total, and that the columns draw no bars.
	/// </summary>
	[Fact]
	public void Lines_DrawEachSeriesThroughTheColumnCentres_OnTheLargestSingleValue()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [4, 8] });
		_data.Add(new DataPoint { StartTime = Day(3), SeriesValues = [6, 2] });

		var timeline = RenderTimeline(p => p.Add(x => x.Options, LineOptions()));

		// the axis maximum is 8, the largest value, not 12, the larger total
		var lines = timeline.FindAll("polyline.tl-series-line");
		lines.Select(l => l.GetAttribute("points")).Should().Equal("30,50 50,25", "30,0 50,75");
		lines.Select(l => l.GetAttribute("stroke")).Should().Equal("red", "blue");
		timeline.FindAll("svg.tl-stacked-bar rect").Should().AllSatisfy(r => r.ClassList.Should().Contain("tl-hit-area"));
	}

	/// <summary>
	/// Verifies that the maximum label of a line chart is the largest single value, not a column's total.
	/// </summary>
	[Fact]
	public void Lines_MaxLabel_IsTheLargestSingleValue()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [4, 8] });
		_data.Add(new DataPoint { StartTime = Day(3), SeriesValues = [6, 5] });

		var timeline = RenderTimeline(p => p.Add(x => x.Options, LineOptions(new TimelineYAxisOptions { ShowMaxValue = true })));

		timeline.Find(".tl-max-value text").TextContent.Should().Be("8");
	}

	/// <summary>
	/// Verifies that a value that is not a number, or a column with no value for the series, breaks the line instead
	/// of plotting zero, and that a value with no neighbour is drawn as a dot.
	/// </summary>
	[Fact]
	public void Lines_BreakAtMissingValues_AndDrawALoneValueAsADot()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [1] });
		_data.Add(new DataPoint { StartTime = Day(3), SeriesValues = [double.NaN] });
		_data.Add(new DataPoint { StartTime = Day(4), SeriesValues = [3] });
		_data.Add(new DataPoint { StartTime = Day(5), SeriesValues = [4] });

		var timeline = RenderTimeline(p => p.Add(x => x.Options, LineOptions()));

		var dot = timeline.Find("circle.tl-series-point");
		dot.GetAttribute("cx").Should().Be("30");
		dot.GetAttribute("cy").Should().Be("75");
		timeline.FindAll("polyline.tl-series-line").Select(l => l.GetAttribute("points")).Should().Equal("70,25 90,0");
	}

	/// <summary>
	/// Verifies that a column's hover title lists the series it has a value for, leaving out a gap.
	/// </summary>
	[Fact]
	public void Lines_ColumnTitle_LeavesOutAGap()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [double.NaN, 5] });

		var timeline = RenderTimeline(p => p.Add(x => x.Options, LineOptions()));

		var title = timeline.FindAll("svg.tl-stacked-bar")[1].QuerySelector("title")!.TextContent;
		title.Should().Contain("Beta: 5").And.NotContain("Alpha").And.NotContain("NaN");
	}

	/// <summary>
	/// Verifies that reference lines raise the axis to include them, are drawn at their value in their colour and
	/// dash, and carry their label; the maximum label then names the highest of them.
	/// </summary>
	[Fact]
	public void ReferenceLines_RaiseTheAxis_AndDrawAtTheirValue()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [5] });
		var yAxis = new TimelineYAxisOptions
		{
			ShowMaxValue = true,
			ReferenceLines =
			[
				new TimelineReferenceLine { Value = 8, Label = "Amber", Colour = "orange" },
				new TimelineReferenceLine { Value = 10, Label = "Red", Colour = "red", DashArray = string.Empty }
			]
		};

		var timeline = RenderTimeline(p => p.Add(x => x.Options, LineOptions(yAxis)));

		var references = timeline.FindAll("g.tl-reference-line");
		references.Select(r => r.QuerySelector("line")!.GetAttribute("y1")).Should().Equal("20", "0");
		references.Select(r => r.QuerySelector("line")!.GetAttribute("stroke")).Should().Equal("orange", "red");
		references[0].QuerySelector("line")!.GetAttribute("stroke-dasharray").Should().Be("6 4");
		references.Select(r => r.QuerySelector("text")!.TextContent).Should().Equal("Amber", "Red");
		// Amber's label sits above its line; Red's line is the top edge, so its label goes below it to stay on the plot
		references.Select(r => r.QuerySelector("text")!.GetAttribute("y")).Should().Equal("17", "12");
		timeline.Find(".tl-max-value text").TextContent.Should().Be("10");
		timeline.Find("circle.tl-series-point").GetAttribute("cy").Should().Be("50");
	}

	/// <summary>
	/// Verifies that a reference line above a configured maximum is left off rather than drawn outside the plot.
	/// </summary>
	[Fact]
	public void ReferenceLines_AboveASetMaximum_AreNotDrawn()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [3] });
		var yAxis = new TimelineYAxisOptions
		{
			MaxValue = 8,
			ReferenceLines = [new TimelineReferenceLine { Value = 4 }, new TimelineReferenceLine { Value = 10 }]
		};

		var timeline = RenderTimeline(p => p.Add(x => x.Options, LineOptions(yAxis)));

		timeline.FindAll("g.tl-reference-line line").Select(l => l.GetAttribute("y1")).Should().Equal("50");
		timeline.FindAll("g.tl-reference-line text").Should().BeEmpty("a line with no label draws no text");
	}

	/// <summary>
	/// Verifies that reference lines work on a stacked chart too, and that one below the tallest bar leaves the axis
	/// and its label on that bar's total.
	/// </summary>
	[Fact]
	public void ReferenceLines_OnAStackedChart_BelowTheTallestBar_LeaveTheAxisAlone()
	{
		_data.Add(new DataPoint { StartTime = Day(2), SeriesValues = [6, 4] });
		var options = WithYAxis(new TimelineYAxisOptions
		{
			ShowMaxValue = true,
			ReferenceLines = [new TimelineReferenceLine { Value = 5, Label = "Half" }]
		});

		var timeline = RenderTimeline(p => p.Add(x => x.Options, options));

		timeline.Find(".tl-max-value text").TextContent.Should().Be("10");
		timeline.Find("g.tl-reference-line line").GetAttribute("y1").Should().Be("50");
	}
}

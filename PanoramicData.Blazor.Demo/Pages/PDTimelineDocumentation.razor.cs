namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTimelineDocumentation
{
	private readonly DateTime _minDate = new(2020, 1, 1);
	private readonly DateTime _maxDate = new(2025, 12, 31);

	private readonly DateTime _linesMinDate = new(2026, 1, 1);
	private readonly DateTime _linesMaxDate = new(2026, 3, 1);

	private readonly TimelineOptions _lineOptions = new()
	{
		General = new TimelineGeneralOptions { ChartType = TimelineChartType.Lines },
		Series =
		[
			new TimelineSeries { Label = "Server 1", Colour = "#4e79a7", Format = "0.0" },
			new TimelineSeries { Label = "Server 2", Colour = "#f28e2b", Format = "0.0" },
			new TimelineSeries { Label = "Server 3", Colour = "#59a14f", Format = "0.0" }
		],
		YAxis = new TimelineYAxisOptions
		{
			ShowMaxValue = true,
			ReferenceLines =
			[
				new TimelineReferenceLine { Value = 200, Label = "Amber", Colour = "#f0ad4e" },
				new TimelineReferenceLine { Value = 300, Label = "Red", Colour = "#d9534f" }
			]
		}
	};

	/// <summary>Three slowly growing sizes, with a missing reading for server 2 every tenth day.</summary>
	private ValueTask<DataPoint[]> GetLineDataAsync(DateTime start, DateTime end, TimelineScale scale, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		var points = new List<DataPoint>();
		for (var day = scale.PeriodStart(start); day < end && day < _linesMaxDate; day = day.AddDays(1))
		{
			var index = (day - _linesMinDate).TotalDays;
			points.Add(new DataPoint
			{
				StartTime = day,
				Count = 1,
				SeriesValues =
				[
					150 + index,
					index % 10 == 0 ? double.NaN : 120 + (index * 1.5),
					100 + (10 * Math.Sin(index / 4))
				]
			});
		}

		return ValueTask.FromResult(points.ToArray());
	}

	private const string _example1Code = """
		<PDTimeline MinDateTime="@_minDate"
		            MaxDateTime="@_maxDate" />

		@code {
		    private DateTime _minDate = new(2020, 1, 1);
		    private DateTime _maxDate = new(2025, 12, 31);
		}
		""";

	private const string _linesExampleCode = """
		<PDTimeline MinDateTime="@_minDate"
		            MaxDateTime="@_maxDate"
		            Scale="TimelineScale.Days"
		            DataProvider="GetLineDataAsync"
		            Options="@_options" />

		@code {
		    private readonly TimelineOptions _options = new()
		    {
		        General = new TimelineGeneralOptions { ChartType = TimelineChartType.Lines },
		        Series =
		        [
		            new TimelineSeries { Label = "Server 1", Colour = "#4e79a7", Format = "0.0" },
		            new TimelineSeries { Label = "Server 2", Colour = "#f28e2b", Format = "0.0" }
		        ],
		        YAxis = new TimelineYAxisOptions
		        {
		            ShowMaxValue = true,
		            ReferenceLines =
		            [
		                new TimelineReferenceLine { Value = 200, Label = "Amber", Colour = "#f0ad4e" },
		                new TimelineReferenceLine { Value = 300, Label = "Red", Colour = "#d9534f" }
		            ]
		        }
		    };

		    // One value per day per series; double.NaN is a missing reading.
		    private ValueTask<DataPoint[]> GetLineDataAsync(DateTime start, DateTime end, TimelineScale scale, CancellationToken cancellationToken)
		        => ValueTask.FromResult(LoadDailySizes(start, end));
		}
		""";
}

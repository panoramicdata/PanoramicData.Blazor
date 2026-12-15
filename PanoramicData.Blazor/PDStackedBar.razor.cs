namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that provides a stacked bar visualization for timeline data points.
/// </summary>
public partial class PDStackedBar : IEnablable
{
	/// <summary>
	/// Gets or sets the format for displaying dates.
	/// </summary>
	[Parameter]
	public string DateFormat { get; set; } = "dd/MM/yy HH:mm";

	/// <summary>
	/// Gets or sets the data point to be rendered.
	/// </summary>
	[Parameter]
	public DataPoint DataPoint { get; set; } = new DataPoint();

	/// <summary>
	/// Gets or sets the height of the bar.
	/// </summary>
	[Parameter]
	public double Height { get; set; }

	/// <summary>
	/// Gets or sets whether the component is enabled.
	/// </summary>
	[Parameter]
	public bool IsEnabled { get; set; } = true;

	/// <summary>
	/// Gets or sets the maximum value for the bar.
	/// </summary>
	[Parameter]
	public double MaxValue { get; set; } = 100;

	/// <summary>
	/// Gets or sets the timeline options.
	/// </summary>
	[Parameter]
	public TimelineOptions Options { get; set; } = new TimelineOptions();

	/// <summary>
	/// Gets or sets the X coordinate of the bar.
	/// </summary>
	[Parameter]
	public double X { get; set; }

	/// <summary>
	/// A function to transform the Y value of data points.
	/// </summary>
	[Parameter]
	public Func<double, double> YValueTransform { get; set; } = (v) => v;

	/// <summary>
	/// Disables the component.
	/// </summary>
	public void Disable()
	{
		IsEnabled = false;
		StateHasChanged();
	}

	/// <summary>
	/// Enables the component.
	/// </summary>
	public void Enable()
	{
		IsEnabled = true;
		StateHasChanged();
	}

	/// <summary>
	/// Sets whether the component is enabled.
	/// </summary>
	/// <param name="isEnabled">True to enable; false to disable.</param>
	public void SetEnabled(bool isEnabled)
	{
		IsEnabled = isEnabled;
		StateHasChanged();
	}

	private string GetTitle()
	{
		if (DataPoint is null)
		{
			return string.Empty;
		}

		var sb = new StringBuilder();
		sb.AppendLine(DataPoint.StartTime.ToString(DateFormat, CultureInfo.InvariantCulture));
		if (DataPoint != null && DataPoint.SeriesValues.Length > 0)
		{
			// A point may carry fewer values than there are series: only the series with a value are listed
			var count = Math.Min(Options.Series.Length, DataPoint.SeriesValues.Length);
			for (var i = 0; i < count; i++)
			{
				// a value that is not a number is a gap in a line chart, not a reading
				if (!double.IsFinite(DataPoint.SeriesValues[i]))
				{
					continue;
				}

				sb.Append(Options.Series[i].Label)
				  .Append(": ")
				  .AppendLine(DataPoint.SeriesValues[i].ToString(Options.Series[i].Format, CultureInfo.InvariantCulture));
			}
		}

		sb.Append(CultureInfo.InvariantCulture, $"{DataPoint.CountLabel}: ").AppendLine(DataPoint!.Count.ToString(CultureInfo.InvariantCulture));
		return sb.ToString();
	}
}

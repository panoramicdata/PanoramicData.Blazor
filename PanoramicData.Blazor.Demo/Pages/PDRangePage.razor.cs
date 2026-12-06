namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDRangePage
{
	[CascadingParameter] protected EventManager? EventManager { get; set; }

	protected bool IsEnabled { get; set; } = true;
	protected double? Playhead { get; set; } = 50;
	protected bool Invert { get; set; }
	protected NumericRange Range1 { get; set; } = new(25, 75);
	protected NumericRange Range2 { get; set; } = new(10, 18);
	protected NumericRange Range3 { get; set; } = new(20, 70);

	private readonly Dictionary<string, (double Start, double End)> _lastLogged = [];

	// RangeChanged is raised for every pointer move of a drag, so only a new start or end is logged
	private void LogRangeChanged(string name, NumericRange range)
	{
		if (_lastLogged.TryGetValue(name, out var last) && IsSame(last.Start, range.Start) && IsSame(last.End, range.End))
		{
			return;
		}

		_lastLogged[name] = (range.Start, range.End);
		EventManager?.Add(new Event("RangeChanged",
			new EventArgument("range", name),
			new EventArgument("start", range.Start),
			new EventArgument("end", range.End)));
	}

	private static bool IsSame(double a, double b) => Math.Abs(a - b) < 1e-9;
}

using PanoramicData.Blazor.Enums;

namespace PanoramicData.Blazor;

/// <summary>
/// Vertical audio fader control with configurable value range, labels, and styling.
/// </summary>
public partial class PDFader : PDAudioControl
{
	// The fader was always drawn 60 px wide whatever Width said (issue #452), so a fader that does not set Width keeps that
	private const int _defaultControlWidth = 60;

	// The marking lines were always drawn in the theme's border colour whatever MarkingColor said (issue #452)
	private const string _defaultMarkingStroke = "#aaa";

	// The track's centre line was always drawn in the theme's text colour whatever CenterLineColor said
	private const string _defaultCenterLineStroke = "#fff";

	// Set once the consumer supplies Width, MarkingColor or CenterLineColor, so a fader that does not set them looks as
	// it always has
	private bool _isWidthSet;
	private bool _isMarkingColorSet;
	private bool _isCenterLineColorSet;

	/// <summary>
	/// Gets or sets the width of the fader control, in pixels. The grip is three quarters of this width.
	/// </summary>
	/// <remarks>
	/// When it is not set, the control is drawn 60 px wide with a 30 px grip, as it always has, and the property reports
	/// its default of 40.
	/// </remarks>
	[Parameter] public int Width { get; set; } = 40;

	/// <summary>
	/// Gets or sets the height of the fader.
	/// </summary>
	[Parameter] public int Height { get; set; } = 150;

	/// <summary>
	/// Gets or sets the color of the fader.
	/// </summary>
	[Parameter] public string FaderColor { get; set; } = "#888";

	/// <summary>
	/// Gets or sets the color of the track's center line.
	/// </summary>
	/// <remarks>
	/// When it is not set, or set empty, the line is drawn in the theme's text colour, as it always has been, and the
	/// property reports its default of "#fff". The line across the grip is not affected.
	/// </remarks>
	[Parameter] public string CenterLineColor { get; set; } = "#fff";

	/// <summary>
	/// Gets or sets the color of the marking lines (the scale's tick marks).
	/// </summary>
	/// <remarks>
	/// When it is not set, or set empty, the markings are drawn in the theme's border colour, as they always have been,
	/// and the property reports its default of "#000".
	/// </remarks>
	[Parameter] public string MarkingColor { get; set; } = "#000";

	/// <summary>
	/// Gets or sets the minimum value of the fader.
	/// </summary>
	[Parameter] public int MinValue { get; set; }

	/// <summary>
	/// Gets or sets the maximum value of the fader.
	/// </summary>
	[Parameter] public int MaxValue { get; set; } = 10;

	/// <summary>
	/// Gets or sets the position of the fader labels.
	/// </summary>
	[Parameter] public PDFaderLabelPosition FaderLabelPosition { get; set; } = PDFaderLabelPosition.Both;

	/// <summary>
	/// Gets the JavaScript module path used by this control.
	/// </summary>
	protected override string JsFileName => "./_content/PanoramicData.Blazor/PDFader.razor.js";

	// Geometry

	/// <summary>
	/// Gets fader grip height.
	/// </summary>
	protected static double GripHeight => 20;
	/// <summary>
	/// Gets fader grip width.
	/// </summary>
	protected double GripWidth => Width * 0.75;
	/// <summary>
	/// Gets grip corner radius.
	/// </summary>
	protected static double GripRx => 2;
	/// <summary>
	/// Gets grip X position.
	/// </summary>
	protected double GripX => (Width - GripWidth) / 2;
	/// <summary>
	/// Gets grip Y position.
	/// </summary>
	protected double GripY => (Height - GripHeight) * (1 - Value);
	/// <summary>
	/// Gets right edge X position of the grip.
	/// </summary>
	protected double GripX2 => GripX + GripWidth;
	/// <summary>
	/// Gets center line Y position.
	/// </summary>
	protected double CenterLineY => GripY + (GripHeight / 2.0);
	/// <summary>
	/// Gets highlight color used by the grip.
	/// </summary>
	protected static string HighlightColor => "#aaa";
	/// <summary>
	/// Gets shadow color used by the grip.
	/// </summary>
	protected static string ShadowColor => "#666";

	// Markings
	/// <summary>
	/// Gets rendered fader markings.
	/// </summary>
	protected List<Mark> Markings => GetMarkings();
	/// <summary>
	/// Represents a single fader mark.
	/// </summary>
	protected record Mark(double Y, string Label);

	/// <summary>
	/// Gets the width the control is drawn at, in pixels.
	/// </summary>
	private int ControlWidth => _isWidthSet ? Width : _defaultControlWidth;

	/// <summary>
	/// Gets the stroke the marking lines are drawn with. The default is restyled to the theme's border colour by the
	/// component's CSS.
	/// </summary>
	private string MarkingStroke => HasMarkingColor ? MarkingColor : _defaultMarkingStroke;

	/// <summary>
	/// Gets the inline style for the marking lines, which puts a supplied colour ahead of the theme's, or null when none
	/// has been supplied.
	/// </summary>
	private string? MarkingStyle => HasMarkingColor ? $"stroke:{MarkingColor}" : null;

	private bool HasMarkingColor => _isMarkingColorSet && !string.IsNullOrWhiteSpace(MarkingColor);

	/// <summary>
	/// Gets the stroke the track's centre line is drawn with. The default is restyled to the theme's text colour by the
	/// component's CSS.
	/// </summary>
	private string CenterLineStroke => HasCenterLineColor ? CenterLineColor : _defaultCenterLineStroke;

	/// <summary>
	/// Gets the inline style for the track's centre line, which puts a supplied colour ahead of the theme's, or null when
	/// none has been supplied.
	/// </summary>
	private string? CenterLineStyle => HasCenterLineColor ? $"stroke:{CenterLineColor}" : null;

	private bool HasCenterLineColor => _isCenterLineColorSet && !string.IsNullOrWhiteSpace(CenterLineColor);

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters)
	{
		if (parameters.TryGetValue<int>(nameof(Width), out _))
		{
			_isWidthSet = true;
		}

		if (parameters.TryGetValue<string>(nameof(MarkingColor), out _))
		{
			_isMarkingColorSet = true;
		}

		if (parameters.TryGetValue<string>(nameof(CenterLineColor), out _))
		{
			_isCenterLineColorSet = true;
		}

		return base.SetParametersAsync(parameters);
	}

	/// <summary>
	/// Applies parameter-driven defaults for the fader.
	/// </summary>
	protected override void OnParametersSet()
	{
		// Only set SnapPoints if not already set by the user (i.e., SnapPoints is null)
		SnapPoints ??= MaxValue - MinValue + 1;

		base.OnParametersSet();
	}

	/// <summary>
	/// Builds mark positions and labels for the current range.
	/// </summary>
	/// <returns>Mark definitions.</returns>
	protected List<Mark> GetMarkings()
	{
		var marks = new List<Mark>();
		var step = CalculateMarkingStep(MaxValue - MinValue);
		for (var i = MinValue; i <= MaxValue; i += step)
		{
			var y = (Height - GripHeight) * (1 - (double)(i - MinValue) / (MaxValue - MinValue)) + (GripHeight / 2.0);
			marks.Add(new Mark(y, i.ToString(CultureInfo.InvariantCulture)));
		}

		return marks;
	}
}

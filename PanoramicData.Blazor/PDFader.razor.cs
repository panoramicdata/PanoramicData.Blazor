using PanoramicData.Blazor.Enums;

namespace PanoramicData.Blazor;

/// <summary>
/// Audio fader control, vertical or horizontal, with configurable value range, labels, and styling.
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
	/// Gets or sets the direction the track runs in: <see cref="PDFaderOrientation.Vertical"/> (the default), from bottom
	/// to top, or <see cref="PDFaderOrientation.Horizontal"/>, from left to right.
	/// </summary>
	/// <remarks>
	/// A horizontal fader is <see cref="Width"/> long and <see cref="Height"/> deep, drawn 150 by 60 px when they are not
	/// set. Its <see cref="PDFaderLabelPosition.Left"/> labels are drawn above the track and its
	/// <see cref="PDFaderLabelPosition.Right"/> labels below it.
	/// </remarks>
	[Parameter] public PDFaderOrientation Orientation { get; set; } = PDFaderOrientation.Vertical;

	/// <summary>
	/// Gets or sets whether the fader can be focused and moved from the keyboard: the arrow keys by one step (up and
	/// right increase it), Page Up and Page Down by a larger step, and Home and End to the ends. False by default, in
	/// either orientation, so a fader is not a tab stop and never takes a key unless the host asks for it.
	/// </summary>
	/// <remarks>
	/// The fader is described to assistive technology as a slider (its role, orientation and value) either way.
	/// </remarks>
	[Parameter] public bool IsKeyboardEnabled { get; set; }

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

	// Horizontal geometry. A horizontal fader that does not set Width and Height is drawn 150 px long and 60 px deep,
	// the vertical fader's default height and drawn width.
	private const int _defaultHorizontalLength = 150;
	private const int _defaultHorizontalDepth = 60;

	// The smallest gap, in pixels, between the centres of a horizontal fader's labels, so that they do not overlap
	private const double _minimumLabelSpacing = 24;

	// Set once the consumer supplies Height; Width is tracked with the colours above
	private bool _isHeightSet;
	/// <summary>
	/// Gets or sets the fader's container element, set by the component markup.
	/// </summary>
	internal ElementReference FaderElement { get; set; }

	private bool _keysRegistered;

	private bool IsHorizontal => Orientation == PDFaderOrientation.Horizontal;

	/// <inheritdoc />
	protected override bool IsHorizontalDrag => IsHorizontal;

	/// <summary>
	/// Gets how far the pointer moves to take the value across its range. A horizontal grip follows the pointer along
	/// its track; a vertical fader keeps the 150 px it has always used.
	/// </summary>
	protected override double DragSensitivity => IsHorizontal ? Math.Max(1, HorizontalTravel) : base.DragSensitivity;

	private double HorizontalLength => _isWidthSet ? Width : _defaultHorizontalLength;

	private double HorizontalDepth => _isHeightSet ? Height : _defaultHorizontalDepth;

	// The grip is GripHeight long along the track, as the vertical grip is GripHeight tall
	private double HorizontalTravel => HorizontalLength - GripHeight;

	private double HorizontalGripX => HorizontalTravel * Value;

	private double HorizontalGripDepth => HorizontalDepth * 0.5;

	private double HorizontalGripY => (HorizontalDepth - HorizontalGripDepth) / 2.0;

	private double HorizontalCenterLineX => HorizontalGripX + (GripHeight / 2.0);

	private string AriaOrientation => IsHorizontal ? "horizontal" : "vertical";

	private string AriaValueNow => (MinValue + (Math.Clamp(Value, 0, 1) * (MaxValue - MinValue))).ToString("0.##", CultureInfo.InvariantCulture);

	/// <summary>
	/// A mark along a horizontal fader: its X position, its label, and whether the label is drawn, and where.
	/// </summary>
	private sealed record HorizontalMark(double X, string Label, bool IsLabelled)
	{
		/// <summary>Gets the X position the label is anchored at.</summary>
		public double LabelX { get; init; } = X;

		/// <summary>Gets the label's text anchor: the end labels are drawn inwards, so they are not cut off.</summary>
		public string LabelAnchor { get; init; } = "middle";
	}

	/// <summary>
	/// Builds the marks along a horizontal fader, from the minimum at the left to the maximum at the right. Every mark
	/// gets a line; labels are thinned out so that they do not overlap on a short track.
	/// </summary>
	private List<HorizontalMark> GetHorizontalMarkings()
	{
		var marks = new List<HorizontalMark>();
		var range = MaxValue - MinValue;
		if (range <= 0)
		{
			return marks;
		}

		var step = CalculateMarkingStep(range);
		var spacing = HorizontalTravel * step / range;
		var labelEvery = spacing > 0 ? Math.Max(1, (int)Math.Ceiling(_minimumLabelSpacing / spacing)) : 1;
		var index = 0;
		for (var i = MinValue; i <= MaxValue; i += step)
		{
			var x = (HorizontalTravel * (i - MinValue) / range) + (GripHeight / 2.0);
			marks.Add(new HorizontalMark(x, i.ToString(CultureInfo.InvariantCulture), index % labelEvery == 0));
			index++;
		}

		marks[0] = marks[0] with { LabelX = 1, LabelAnchor = "start" };
		if (marks.Count > 1 && marks[^1].IsLabelled)
		{
			marks[^1] = marks[^1] with { LabelX = HorizontalLength - 1, LabelAnchor = "end" };
		}

		return marks;
	}


	/// <summary>
	/// Hands the fader's container to its script once the keyboard is enabled, which stops the keys the fader moves on
	/// from also scrolling.
	/// </summary>
	/// <param name="firstRender">True on the first render; otherwise false.</param>
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (IsKeyboardEnabled && !_keysRegistered)
		{
			_keysRegistered = true;
			await RegisterKeysAsync().ConfigureAwait(true);
		}

		await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
	}

	private async Task RegisterKeysAsync()
	{
		var module = await GetJsModuleAsync().ConfigureAwait(true);
		if (module is null)
		{
			return;
		}

		try
		{
			await module.InvokeVoidAsync("registerFaderKeys", FaderElement).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
		}
	}

	/// <summary>
	/// Moves the value from the keyboard: the arrow keys by one step (up and right increase it, down and left decrease
	/// it, so the arrow along the track moves the grip that way), Page Up and Page Down by a larger step, and Home and End
	/// to the minimum and maximum. Only when <see cref="IsKeyboardEnabled"/> is set.
	/// </summary>
	/// <param name="e">The key event.</param>
	/// <returns>An update task.</returns>
	private async Task OnKeyDownAsync(KeyboardEventArgs e)
	{
		if (!IsEnabled || !IsKeyboardEnabled)
		{
			return;
		}

		var step = SnapIncrement > 0 ? SnapIncrement : 0.01;
		var largeStep = Math.Max(step * 2, 0.1);
		double? target = e.Key switch
		{
			"ArrowUp" or "ArrowRight" => Value + step,
			"ArrowDown" or "ArrowLeft" => Value - step,
			"PageUp" => Value + largeStep,
			"PageDown" => Value - largeStep,
			"Home" => 0,
			"End" => 1,
			_ => null
		};
		if (target is null)
		{
			return;
		}

		var newValue = Math.Clamp(target.Value, 0, 1);
		if (SnapIncrement > 0)
		{
			newValue = Math.Clamp(Math.Round(newValue / SnapIncrement) * SnapIncrement, 0, 1);
		}

		if (Math.Abs(newValue - Value) > 0.0001)
		{
			await ValueChanged.InvokeAsync(newValue).ConfigureAwait(true);
		}
	}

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

		if (parameters.TryGetValue<int>(nameof(Height), out _))
		{
			_isHeightSet = true;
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

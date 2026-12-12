using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Enums;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Tests that <see cref="PDFader"/> draws its scale and grip from its parameters, snaps its value to the
/// configured range, and reports value changes from dragging and double-clicking.
/// </summary>
public class PDFaderTests : BunitContext
{
	private const string ModulePath = "./_content/PanoramicData.Blazor/PDFader.razor.js";

	/// <summary>Sets up the rendering context.</summary>
	public PDFaderTests() => JSInterop.Mode = JSRuntimeMode.Loose;

	/// <summary>
	/// Verifies that the default 0 to 10 range draws one marking per whole value, labelled on both sides.
	/// </summary>
	[Fact]
	public void The_default_range_draws_a_labelled_mark_per_value_on_both_sides()
	{
		var component = Render<PDFader>();

		var labels = component.FindAll("text").Select(t => t.TextContent.Trim()).ToList();
		labels.Should().HaveCount(22);
		labels.Distinct().Should().Equal("0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10");
		component.FindAll("text[text-anchor=start]").Should().HaveCount(11);
		component.FindAll("text[text-anchor=end]").Should().HaveCount(11);
	}

	/// <summary>
	/// Verifies that the label position parameter restricts labels to one side.
	/// </summary>
	[Theory]
	[InlineData(PDFaderLabelPosition.Left, "start")]
	[InlineData(PDFaderLabelPosition.Right, "end")]
	public void The_label_position_restricts_labels_to_one_side(PDFaderLabelPosition position, string anchor)
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.FaderLabelPosition, position));

		var labels = component.FindAll("text");
		labels.Should().HaveCount(11);
		labels.Should().OnlyContain(t => t.GetAttribute("text-anchor") == anchor);
	}

	/// <summary>
	/// Verifies that a wide range uses a coarser marking step, so the scale stays readable.
	/// </summary>
	[Fact]
	public void A_wide_range_uses_a_coarser_marking_step()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.MaxValue, 100)
			.Add(p => p.FaderLabelPosition, PDFaderLabelPosition.Left));

		component.FindAll("text").Select(t => t.TextContent.Trim())
			.Should().Equal("0", "10", "20", "30", "40", "50", "60", "70", "80", "90", "100");
	}

	/// <summary>
	/// Verifies that the marks are spaced over the travel of the grip, with the maximum at the top.
	/// </summary>
	[Fact]
	public void Marks_run_from_the_bottom_to_the_top_of_the_grip_travel()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Height, 150)
			.Add(p => p.FaderLabelPosition, PDFaderLabelPosition.Left));

		var labels = component.FindAll("text");
		labels[0].GetAttribute("y").Should().Be("140");
		labels[^1].GetAttribute("y").Should().Be("10");
	}

	/// <summary>
	/// Verifies that the grip is drawn in the fader colour at the position of the current value.
	/// </summary>
	[Fact]
	public void The_grip_is_drawn_at_the_value_in_the_fader_colour()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Value, 0.5)
			.Add(p => p.Height, 150)
			.Add(p => p.FaderColor, "#123456"));

		var grip = component.Find("rect[fill='#123456']");
		grip.GetAttribute("y").Should().Be("65");
		grip.GetAttribute("height").Should().Be("20");
	}

	/// <summary>
	/// Verifies that the disabled class and the label are rendered from their parameters.
	/// </summary>
	[Fact]
	public void Renders_the_disabled_class_and_the_label()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.IsEnabled, false)
			.Add(p => p.Label, "Volume"));

		component.Find(".pd-fader").ClassList.Should().Contain("disabled");
		component.Find(".pd-fader > div").TextContent.Should().Be("Volume");
	}

	/// <summary>
	/// Verifies that an enabled fader with no label has neither the disabled class nor a label.
	/// </summary>
	[Fact]
	public void An_enabled_fader_without_a_label_has_neither()
	{
		var component = Render<PDFader>();

		component.Find(".pd-fader").ClassList.Should().NotContain("disabled");
		component.FindAll(".pd-fader > div").Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that double-clicking resets to the default value, snapped to the whole-value steps.
	/// </summary>
	[Fact]
	public async Task Double_clicking_resets_to_the_snapped_default_value()
	{
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Value, 0.2)
			.Add(p => p.DefaultValue, 0.73)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		await component.InvokeAsync(() => component.Find("svg").DoubleClickAsync(new MouseEventArgs()));

		values.Should().ContainSingle().Which.Should().BeApproximately(0.7, 0.0001);
	}

	/// <summary>
	/// Verifies that dragging loads the module, registers for pointer events and reports snapped values.
	/// </summary>
	[Fact]
	public async Task Dragging_registers_events_and_reports_snapped_values()
	{
		var module = JSInterop.SetupModule(ModulePath);
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Value, 0.5)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		await component.InvokeAsync(() => component.Find("svg").PointerDownAsync(new PointerEventArgs { ClientY = 100 }));

		module.VerifyInvoke("registerAudioControlEvents");

		// Moving up by 30px at 150px per full travel adds 0.2.
		await component.InvokeAsync(() => component.Instance.OnPointerMove(70));
		values.Should().ContainSingle().Which.Should().BeApproximately(0.7, 0.0001);

		await component.InvokeAsync(() => component.Instance.OnPointerUp(70));
		await component.InvokeAsync(() => component.Instance.OnPointerMove(0));
		values.Should().ContainSingle("a move after the pointer is released is not part of the drag");
	}

	/// <summary>
	/// Verifies that a drag beyond the end of the travel is clamped to the maximum value.
	/// </summary>
	[Fact]
	public async Task Dragging_past_the_end_clamps_to_the_maximum()
	{
		JSInterop.SetupModule(ModulePath);
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Value, 0.5)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		await component.InvokeAsync(() => component.Find("svg").PointerDownAsync(new PointerEventArgs { ClientY = 500 }));
		await component.InvokeAsync(() => component.Instance.OnPointerMove(0));

		values.Should().ContainSingle().Which.Should().Be(1);
	}

	/// <summary>
	/// Verifies that a disabled fader does not start a drag.
	/// </summary>
	[Fact]
	public async Task A_disabled_fader_does_not_start_a_drag()
	{
		var module = JSInterop.SetupModule(ModulePath);
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.IsEnabled, false));

		await component.InvokeAsync(() => component.Find("svg").PointerDownAsync(new PointerEventArgs { ClientY = 100 }));

		module.Invocations["registerAudioControlEvents"].Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that changing the number of snap points snaps the current value to the new steps.
	/// </summary>
	[Fact]
	public void Changing_the_snap_points_snaps_the_value()
	{
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Value, 0.3)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		component.Render(parameters => parameters.Add(p => p.SnapPoints, 3));

		values.Should().ContainSingle().Which.Should().BeApproximately(0.5, 0.0001);
	}

	/// <summary>
	/// Verifies the grip geometry and colours that the fader exposes to derived controls.
	/// </summary>
	[Fact]
	public void The_grip_geometry_is_exposed_to_derived_controls()
	{
		var component = Render<GeometryFader>(parameters => parameters
			.Add(p => p.Width, 40)
			.Add(p => p.Height, 150)
			.Add(p => p.Value, 1));

		var fader = component.Instance;
		fader.Geometry.Should().Be((5d, 35d, 0d, 10d));
		fader.Colours.Should().Be(("#aaa", "#666"));
	}

	/// <summary>
	/// Verifies that a fader which does not set its width is drawn 60 px wide with a 30 px grip, as it always has been.
	/// </summary>
	[Fact]
	public void Without_a_width_the_fader_is_drawn_at_its_original_size()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.FaderColor, "#123456"));

		component.Instance.Width.Should().Be(40);
		component.Find(".pd-fader").GetAttribute("style").Should().Contain("width:60px");
		component.Find("svg").GetAttribute("width").Should().Be("60");
		component.Find("rect[fill='#222']").GetAttribute("width").Should().Be("60");
		var grip = component.Find("rect[fill='#123456']");
		grip.GetAttribute("x").Should().Be("15");
		grip.GetAttribute("width").Should().Be("30");
	}

	/// <summary>
	/// Verifies that the width sizes the whole control, its track, markings and grip (issue #452).
	/// </summary>
	[Fact]
	public void The_width_sizes_the_control_and_its_parts()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Width, 100)
			.Add(p => p.Height, 300)
			.Add(p => p.FaderColor, "#123456"));

		component.Find(".pd-fader").GetAttribute("style").Should().Contain("width:100px");
		var svg = component.Find("svg");
		svg.GetAttribute("width").Should().Be("100");
		svg.GetAttribute("height").Should().Be("300");
		component.Find("rect[fill='#222']").GetAttribute("width").Should().Be("100");
		var track = component.Find("rect[fill='#555']");
		track.GetAttribute("x").Should().Be("30");
		track.GetAttribute("width").Should().Be("40");
		component.FindAll("line[y1='10']").Should().Contain(l => l.GetAttribute("x2") == "100", "a marking spans the control");
		var grip = component.Find("rect[fill='#123456']");
		grip.GetAttribute("x").Should().Be("12.5");
		grip.GetAttribute("width").Should().Be("75");
	}

	/// <summary>
	/// Verifies that a fader which does not set a marking colour draws its markings in the themed default.
	/// </summary>
	[Fact]
	public void Without_a_marking_colour_the_markings_keep_the_themed_default()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.FaderLabelPosition, PDFaderLabelPosition.None));

		var markings = component.FindAll("line[stroke-width='1']").Where(l => l.GetAttribute("x1") == "0").ToList();
		markings.Should().HaveCount(11);
		markings.Should().OnlyContain(l => l.GetAttribute("stroke") == "#aaa" && !l.HasAttribute("style"));
	}

	/// <summary>
	/// Verifies that the marking colour is applied to the marking lines, ahead of the theme's colour (issue #452).
	/// </summary>
	[Fact]
	public void The_marking_colour_is_applied_to_the_markings()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.MarkingColor, "#f00"));

		var markings = component.FindAll("line[stroke='#f00']");
		markings.Should().HaveCount(11);
		markings.Should().OnlyContain(l => l.GetAttribute("style") == "stroke:#f00");
		component.FindAll("line[stroke='#aaa']").Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that an empty marking colour falls back to the themed default.
	/// </summary>
	[Fact]
	public void An_empty_marking_colour_keeps_the_themed_default()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.MarkingColor, string.Empty));

		component.FindAll("line[stroke='#aaa']").Should().HaveCount(11);
	}

	/// <summary>
	/// Verifies that a fader which does not set a centre line colour draws the track's centre line in the themed default.
	/// </summary>
	[Fact]
	public void Without_a_centre_line_colour_the_centre_line_keeps_the_themed_default()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Height, 150));

		var centreLine = component.Find("line[x1='30'][y1='0'][y2='150']");
		centreLine.GetAttribute("stroke").Should().Be("#fff");
		centreLine.HasAttribute("style").Should().BeFalse();
	}

	/// <summary>
	/// Verifies that the centre line colour is applied to the track's centre line only, ahead of the theme's colour.
	/// </summary>
	[Fact]
	public void The_centre_line_colour_is_applied_to_the_track_centre_line()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Height, 150)
			.Add(p => p.CenterLineColor, "#0f0"));

		var centreLine = component.Find("line[x1='30'][y1='0'][y2='150']");
		centreLine.GetAttribute("stroke").Should().Be("#0f0");
		centreLine.GetAttribute("style").Should().Be("stroke:#0f0");
		component.FindAll("line[stroke='#0f0']").Should().ContainSingle("the line across the grip keeps its colour");
	}

	/// <summary>
	/// Verifies that an empty centre line colour falls back to the themed default.
	/// </summary>
	[Fact]
	public void An_empty_centre_line_colour_keeps_the_themed_default()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Height, 150)
			.Add(p => p.CenterLineColor, " "));

		component.Find("line[x1='30'][y1='0'][y2='150']").GetAttribute("stroke").Should().Be("#fff");
	}

	/// <summary>
	/// Verifies that a fader is vertical by default and is exposed as a vertical slider over its scale (issue #456).
	/// </summary>
	[Fact]
	public void By_default_the_fader_is_a_vertical_slider()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Value, 0.5)
			.Add(p => p.MinValue, -10)
			.Add(p => p.MaxValue, 10)
			.Add(p => p.Label, "Master"));

		component.Instance.Orientation.Should().Be(PDFaderOrientation.Vertical);
		var svg = component.Find("svg");
		svg.GetAttribute("width").Should().Be("60");
		svg.GetAttribute("height").Should().Be("150");
		svg.GetAttribute("role").Should().Be("slider");
		svg.HasAttribute("tabindex").Should().BeFalse("the keyboard is opt-in, so a fader is not a tab stop by default");
		component.Instance.IsKeyboardEnabled.Should().BeFalse();
		svg.GetAttribute("aria-orientation").Should().Be("vertical");
		svg.GetAttribute("aria-valuemin").Should().Be("-10");
		svg.GetAttribute("aria-valuemax").Should().Be("10");
		svg.GetAttribute("aria-valuenow").Should().Be("0");
		svg.GetAttribute("aria-label").Should().Be("Master");
		svg.HasAttribute("aria-disabled").Should().BeFalse();
		component.Find(".pd-fader").ClassList.Should().NotContain("pd-fader-horizontal");
	}

	/// <summary>
	/// Verifies that a horizontal fader with no size set is drawn 150 px long and 60 px deep (issue #456).
	/// </summary>
	[Fact]
	public void A_horizontal_fader_without_a_size_is_150_by_60()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, PDFaderOrientation.Horizontal));

		component.Find(".pd-fader").ClassList.Should().Contain("pd-fader-horizontal");
		component.Find(".pd-fader").GetAttribute("style").Should().Contain("width:150px");
		var svg = component.Find("svg");
		svg.GetAttribute("width").Should().Be("150");
		svg.GetAttribute("height").Should().Be("60");
		svg.GetAttribute("aria-orientation").Should().Be("horizontal");
	}

	/// <summary>
	/// Verifies that a horizontal fader is Width long and Height deep, with the grip at the value along X (issue #456).
	/// </summary>
	[Fact]
	public void A_horizontal_fader_draws_its_grip_along_x()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, PDFaderOrientation.Horizontal)
			.Add(p => p.Width, 300)
			.Add(p => p.Height, 50)
			.Add(p => p.Value, 0.5)
			.Add(p => p.FaderColor, "#123456"));

		var svg = component.Find("svg");
		svg.GetAttribute("width").Should().Be("300");
		svg.GetAttribute("height").Should().Be("50");
		var track = component.Find("rect[fill='#555']");
		track.GetAttribute("y").Should().Be("15");
		track.GetAttribute("height").Should().Be("20");
		var grip = component.Find("rect[fill='#123456']");
		grip.GetAttribute("x").Should().Be("140");
		grip.GetAttribute("width").Should().Be("20");
		grip.GetAttribute("y").Should().Be("12.5");
		grip.GetAttribute("height").Should().Be("25");
	}

	/// <summary>
	/// Verifies that a horizontal fader marks every value from left to right, with labels above and below thinned out
	/// so that they do not overlap on a short track (issue #456).
	/// </summary>
	[Fact]
	public void A_horizontal_fader_marks_its_scale_from_left_to_right()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, PDFaderOrientation.Horizontal));

		var marks = component.FindAll("line[stroke='#aaa']");
		marks.Should().HaveCount(11);
		marks.Should().OnlyContain(l => l.GetAttribute("x1") == l.GetAttribute("x2") && l.GetAttribute("y1") == "0");
		marks[0].GetAttribute("x1").Should().Be("10");
		marks[^1].GetAttribute("x1").Should().Be("140");

		var above = component.FindAll("text[dominant-baseline='hanging']").Select(t => t.TextContent.Trim());
		above.Should().Equal("0", "2", "4", "6", "8", "10");
		component.FindAll("text[dominant-baseline='text-after-edge']").Should().HaveCount(6);

		// The end labels are drawn inwards from the edges, so they are not cut off
		var labels = component.FindAll("text[dominant-baseline='hanging']");
		labels[0].GetAttribute("text-anchor").Should().Be("start");
		labels[0].GetAttribute("x").Should().Be("1");
		labels[1].GetAttribute("text-anchor").Should().Be("middle");
		labels[^1].GetAttribute("text-anchor").Should().Be("end");
		labels[^1].GetAttribute("x").Should().Be("149");
	}

	/// <summary>
	/// Verifies that a long horizontal fader labels every mark, on the side the label position selects.
	/// </summary>
	[Fact]
	public void A_long_horizontal_fader_labels_every_mark_on_the_selected_side()
	{
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, PDFaderOrientation.Horizontal)
			.Add(p => p.Width, 400)
			.Add(p => p.FaderLabelPosition, PDFaderLabelPosition.Right));

		component.FindAll("text[dominant-baseline='hanging']").Should().BeEmpty();
		component.FindAll("text[dominant-baseline='text-after-edge']").Should().HaveCount(11);
	}

	/// <summary>
	/// Verifies that dragging a horizontal fader asks the script for the pointer's X position, and that the grip
	/// follows the pointer along its track (issue #456).
	/// </summary>
	[Fact]
	public async Task Dragging_a_horizontal_fader_follows_the_pointer_along_x()
	{
		var module = JSInterop.SetupModule(ModulePath);
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, PDFaderOrientation.Horizontal)
			.Add(p => p.Value, 0.5)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		await component.InvokeAsync(() => component.Find("svg").PointerDownAsync(new PointerEventArgs { ClientX = 100, ClientY = 500 }));

		module.VerifyInvoke("registerAudioControlEvents").Arguments.Should().HaveCount(2).And.Contain("x");

		// Moving right by 26px over the 130px the grip travels adds 0.2.
		await component.InvokeAsync(() => component.Instance.OnPointerMove(126));
		values.Should().ContainSingle().Which.Should().BeApproximately(0.7, 0.0001);

		// Moving left of the start reduces the value.
		await component.InvokeAsync(() => component.Instance.OnPointerMove(48));
		values[^1].Should().BeApproximately(0.1, 0.0001);
	}

	/// <summary>
	/// Verifies that dragging a vertical fader still registers for the pointer's Y position only.
	/// </summary>
	[Fact]
	public async Task Dragging_a_vertical_fader_registers_for_y()
	{
		var module = JSInterop.SetupModule(ModulePath);
		var component = Render<PDFader>();

		await component.InvokeAsync(() => component.Find("svg").PointerDownAsync(new PointerEventArgs { ClientX = 100, ClientY = 100 }));

		module.VerifyInvoke("registerAudioControlEvents").Arguments.Should().ContainSingle();
	}

	/// <summary>
	/// Verifies the keys that move a snapped fader in either orientation: the arrows by a step (up and right increase),
	/// Page Up and Page Down by two, and Home and End to the ends (issue #456).
	/// </summary>
	[Theory]
	[InlineData(PDFaderOrientation.Vertical, "ArrowUp", 0.6)]
	[InlineData(PDFaderOrientation.Vertical, "ArrowDown", 0.4)]
	[InlineData(PDFaderOrientation.Vertical, "PageUp", 0.7)]
	[InlineData(PDFaderOrientation.Vertical, "PageDown", 0.3)]
	[InlineData(PDFaderOrientation.Vertical, "Home", 0.0)]
	[InlineData(PDFaderOrientation.Vertical, "End", 1.0)]
	[InlineData(PDFaderOrientation.Horizontal, "ArrowRight", 0.6)]
	[InlineData(PDFaderOrientation.Horizontal, "ArrowLeft", 0.4)]
	[InlineData(PDFaderOrientation.Horizontal, "ArrowUp", 0.6)]
	[InlineData(PDFaderOrientation.Horizontal, "ArrowDown", 0.4)]
	[InlineData(PDFaderOrientation.Horizontal, "Home", 0.0)]
	[InlineData(PDFaderOrientation.Horizontal, "End", 1.0)]
	public async Task Keys_move_the_value(PDFaderOrientation orientation, string key, double expected)
	{
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, orientation)
			.Add(p => p.IsKeyboardEnabled, true)
			.Add(p => p.Value, 0.5)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		component.Find("svg").GetAttribute("tabindex").Should().Be("0");
		await component.InvokeAsync(() => component.Find("svg").KeyDownAsync(new KeyboardEventArgs { Key = key }));

		values.Should().ContainSingle().Which.Should().BeApproximately(expected, 0.0001);
	}

	/// <summary>
	/// Verifies that, without the keyboard enabled, a fader in either orientation is not a tab stop, ignores every key
	/// and does not hand its container to the script, while it is still described as a slider.
	/// </summary>
	[Theory]
	[InlineData(PDFaderOrientation.Vertical)]
	[InlineData(PDFaderOrientation.Horizontal)]
	public async Task Without_the_keyboard_enabled_keys_are_ignored(PDFaderOrientation orientation)
	{
		var module = JSInterop.SetupModule(ModulePath);
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.Orientation, orientation)
			.Add(p => p.Value, 0.5)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		var svg = component.Find("svg");
		svg.HasAttribute("tabindex").Should().BeFalse();
		svg.GetAttribute("role").Should().Be("slider");
		svg.GetAttribute("aria-orientation").Should().Be(orientation == PDFaderOrientation.Horizontal ? "horizontal" : "vertical");
		svg.GetAttribute("aria-valuenow").Should().Be("5");
		foreach (var key in new[] { "ArrowUp", "ArrowRight", "PageUp", "Home", "End" })
		{
			await component.InvokeAsync(() => component.Find("svg").KeyDownAsync(new KeyboardEventArgs { Key = key }));
		}

		values.Should().BeEmpty();
		module.Invocations["registerFaderKeys"].Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that enabling the keyboard after the first render makes the fader a tab stop and registers its keys.
	/// </summary>
	[Fact]
	public void Enabling_the_keyboard_later_makes_the_fader_a_tab_stop()
	{
		var module = JSInterop.SetupModule(ModulePath);
		var component = Render<PDFader>();

		component.Render(parameters => parameters.Add(p => p.IsKeyboardEnabled, true));

		component.Find("svg").GetAttribute("tabindex").Should().Be("0");
		module.Invocations["registerFaderKeys"].Should().ContainSingle();
	}

	/// <summary>
	/// Verifies that an unsnapped fader moves by a hundredth on the arrows and a tenth on the page keys, and stops at
	/// its ends.
	/// </summary>
	[Fact]
	public async Task An_unsnapped_fader_moves_by_small_steps_and_stops_at_its_ends()
	{
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.SnapPoints, 0)
			.Add(p => p.IsKeyboardEnabled, true)
			.Add(p => p.Value, 0.95)
			.Add(p => p.ValueChanged, v => values.Add(v)));
		var svg = component.Find("svg");

		await component.InvokeAsync(() => svg.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" }));
		await component.InvokeAsync(() => component.Find("svg").KeyDownAsync(new KeyboardEventArgs { Key = "PageUp" }));

		values.Should().HaveCount(2);
		values[0].Should().BeApproximately(0.96, 0.0001);
		values[1].Should().Be(1);
	}

	/// <summary>
	/// Verifies that other keys, and every key on a disabled fader, leave the value alone, and that a disabled fader
	/// cannot be focused and says it is disabled.
	/// </summary>
	[Fact]
	public async Task Other_keys_and_a_disabled_fader_do_not_move_the_value()
	{
		var values = new List<double>();
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.IsKeyboardEnabled, true)
			.Add(p => p.Value, 0.5)
			.Add(p => p.ValueChanged, v => values.Add(v)));

		await component.InvokeAsync(() => component.Find("svg").KeyDownAsync(new KeyboardEventArgs { Key = "a" }));
		await component.InvokeAsync(() => component.Find("svg").KeyDownAsync(new KeyboardEventArgs { Key = "Tab" }));

		component.Render(parameters => parameters.Add(p => p.IsEnabled, false));
		var svg = component.Find("svg");
		svg.HasAttribute("tabindex").Should().BeFalse();
		svg.GetAttribute("aria-disabled").Should().Be("true");
		await component.InvokeAsync(() => svg.KeyDownAsync(new KeyboardEventArgs { Key = "End" }));

		values.Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that the fader hands its container to the script once, so the keys it moves on do not scroll the page.
	/// </summary>
	[Fact]
	public void The_container_is_registered_for_keys_once()
	{
		var module = JSInterop.SetupModule(ModulePath);
		var component = Render<PDFader>(parameters => parameters
			.Add(p => p.IsKeyboardEnabled, true));

		component.Render(parameters => parameters.Add(p => p.Orientation, PDFaderOrientation.Horizontal));

		module.Invocations["registerFaderKeys"].Should().ContainSingle();
	}

	/// <summary>
	/// A fader that exposes its protected geometry.
	/// </summary>
	private sealed class GeometryFader : PDFader
	{
		/// <summary>Gets the grip left and right edges, top, and centre line.</summary>
		public (double X, double X2, double Y, double CentreY) Geometry => (GripX, GripX2, GripY, CenterLineY);

		/// <summary>Gets the grip highlight and shadow colours.</summary>
		public (string Highlight, string Shadow) Colours => (HighlightColor, ShadowColor);
	}
}

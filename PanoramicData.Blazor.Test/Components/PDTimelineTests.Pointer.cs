using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for pointer events that reach <see cref="PDTimeline"/> while it is still waiting on an earlier one:
/// for the canvas position from JavaScript, or for a consumer's event handler.
/// </summary>
public partial class PDTimelineTests
{
	/// <summary>Leaves the next canvas position requests unanswered until the returned handler is given a result.</summary>
	private JSRuntimeInvocationHandler<double> HoldCanvasX() => _common.Setup<double>("getX", _ => true);

	private static PointerEventArgs At(int column) => new() { ClientX = ColumnX(column), PointerId = 1 };

	private static AngleSharp.Dom.IElement Handle(IRenderedComponent<PDTimeline> timeline, int index)
		=> timeline.FindAll("rect.tl-selection-handle")[index];

	/// <summary>
	/// Verifies that the browser is asked to capture the pointer when the chart, either handle or the pan track is
	/// pressed, so a drag continues outside the timeline.
	/// </summary>
	[Fact]
	public void PressingTheTimeline_CapturesThePointer()
	{
		var timeline = RenderTimeline();
		ClickColumn(timeline, 3);

		var capture = _common.VerifyInvoke("capturePointerOnPress");

		capture.Arguments[0].Should().Be(timeline.Instance.TimelineElement);
		timeline.FindAll((string)capture.Arguments[1]!).Select(e => e.ClassName).Should()
			.Equal("tl-plot-area", "tl-selection-handle", "tl-selection-handle", "tl-pan");
	}

	/// <summary>
	/// Verifies that a click released before the canvas position is known still selects its column and ends the
	/// change, and that moving the pointer afterwards selects nothing more.
	/// </summary>
	[Fact]
	public async Task Click_ReleasedBeforeCanvasXIsKnown_SelectsItsColumnOnly()
	{
		var timeline = RenderTimeline();
		var canvasX = HoldCanvasX();

		var down = Plot(timeline).PointerDownAsync(At(3));
		var up = Plot(timeline).PointerUpAsync(At(3));
		canvasX.SetResult(10);
		await Task.WhenAll(down, up).WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);
		await Plot(timeline).PointerMoveAsync(At(9));

		_selections.Should().ContainSingle().Which.Should().BeEquivalentTo(Range(Day(4), Day(5)));
		_selectionChangeEnds.Should().Be(1);
	}

	/// <summary>
	/// Verifies that a click released before the canvas position is known uses the new position, not the one
	/// cached before the timeline moved.
	/// </summary>
	[Fact]
	public async Task Click_ReleasedBeforeCanvasXIsKnown_UsesTheNewPosition()
	{
		var timeline = RenderTimeline();
		var canvasX = HoldCanvasX();

		var down = Plot(timeline).PointerDownAsync(At(5));
		var up = Plot(timeline).PointerUpAsync(At(5));
		canvasX.SetResult(50);
		await Task.WhenAll(down, up).WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);

		_selections.Should().ContainSingle().Which.Should().BeEquivalentTo(Range(Day(4), Day(5)));
	}

	/// <summary>
	/// Verifies that a drag finished before the canvas position is known selects every column it covered.
	/// </summary>
	[Fact]
	public async Task Drag_ReleasedBeforeCanvasXIsKnown_SelectsTheColumnsItCovered()
	{
		var timeline = RenderTimeline();
		var canvasX = HoldCanvasX();

		var down = Plot(timeline).PointerDownAsync(At(2));
		await Plot(timeline).PointerMoveAsync(At(6));
		var up = Plot(timeline).PointerUpAsync(At(6));
		canvasX.SetResult(10);
		await Task.WhenAll(down, up).WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);

		_selections.Should().ContainSingle().Which.Should().BeEquivalentTo(Range(Day(3), Day(8)));
		_selectionChangeEnds.Should().Be(1);
	}

	/// <summary>
	/// Verifies that when the canvas position cannot be read only the press reports it, not its release as well.
	/// </summary>
	[Fact]
	public async Task Click_WhenCanvasXFails_ReportsItOnce()
	{
		var timeline = RenderTimeline();
		HoldCanvasX().SetException(new Microsoft.JSInterop.JSException("no element"));

		var down = () => Plot(timeline).PointerDownAsync(At(3));
		var up = () => Plot(timeline).PointerUpAsync(At(3));

		await down.Should().ThrowAsync<Microsoft.JSInterop.JSException>();
		await up.Should().NotThrowAsync();
		_selections.Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that moving the pointer after a click selects nothing while the consumer is still handling the
	/// end of that click.
	/// </summary>
	[Fact]
	public async Task Move_WhileSelectionChangeEndIsHandled_SelectsNothing()
	{
		var handled = new TaskCompletionSource();
		SelectionChangeEndHandled = handled.Task;
		var timeline = RenderTimeline();

		await Plot(timeline).PointerDownAsync(At(3));
		var up = Plot(timeline).PointerUpAsync(At(3));
		await Plot(timeline).PointerMoveAsync(At(9));
		handled.SetResult();
		await up.WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);

		_selections.Should().ContainSingle().Which.Should().BeEquivalentTo(Range(Day(4), Day(5)));
	}

	/// <summary>
	/// Verifies that a press the browser cancels, such as a touch that becomes a scroll, puts the highlight back and
	/// is over, so moving the pointer afterwards selects nothing.
	/// </summary>
	[Fact]
	public async Task Press_Cancelled_KeepsTheSelection()
	{
		var timeline = RenderTimeline();
		DragColumns(timeline, 2, 4);
		var ends = _selectionChangeEnds;

		await Plot(timeline).PointerDownAsync(At(9));
		await Plot(timeline).PointerCancelAsync(At(9));
		await Plot(timeline).PointerMoveAsync(At(15));

		timeline.Instance.GetSelection().Should().BeEquivalentTo(Range(Day(3), Day(6)));
		Highlight(timeline).Should().Be((2, 3));
		_selectionChangeEnds.Should().Be(ends);
	}

	/// <summary>
	/// Verifies that a cancelled press with nothing selected leaves nothing selected and reports nothing.
	/// </summary>
	[Fact]
	public async Task Press_CancelledWithoutASelection_ReportsNothing()
	{
		var timeline = RenderTimeline();

		await Plot(timeline).PointerDownAsync(At(9));
		await Plot(timeline).PointerCancelAsync(At(9));
		await Plot(timeline).PointerMoveAsync(At(15));

		_selections.Should().BeEmpty();
		_selectionChangeEnds.Should().Be(0);
		Highlight(timeline).Should().Be((-1, 0));
	}

	/// <summary>
	/// Verifies that a drag the browser cancels keeps what was selected so far and ends the change.
	/// </summary>
	[Fact]
	public async Task Drag_Cancelled_EndsTheChange()
	{
		var timeline = RenderTimeline();

		await Plot(timeline).PointerDownAsync(At(2));
		await Plot(timeline).PointerMoveAsync(At(6));
		await Plot(timeline).PointerCancelAsync(At(6));
		await Plot(timeline).PointerMoveAsync(At(15));

		_selections.Should().ContainSingle().Which.Should().BeEquivalentTo(Range(Day(3), Day(8)));
		_selectionChangeEnds.Should().Be(1);
	}

	/// <summary>
	/// Verifies that a handle drag the browser cancels lets go of the handle and ends the change.
	/// </summary>
	/// <param name="handle">The start handle (0) or the end handle (1).</param>
	/// <param name="from">The column the handle is dragged from.</param>
	/// <param name="to">The column the handle is dragged to.</param>
	[Theory]
	[InlineData(0, 2, 1)]
	[InlineData(1, 4, 6)]
	public async Task Handle_Cancelled_IsLetGo(int handle, int from, int to)
	{
		var timeline = RenderTimeline();
		DragColumns(timeline, 2, 4);
		var ends = _selectionChangeEnds;

		await Handle(timeline, handle).PointerDownAsync(At(from));
		await Handle(timeline, handle).PointerMoveAsync(At(to));
		var selected = timeline.Instance.GetSelection();
		await Handle(timeline, handle).PointerCancelAsync(At(to));
		await Handle(timeline, handle).PointerMoveAsync(At(3));

		timeline.Instance.GetSelection().Should().BeEquivalentTo(selected);
		_selectionChangeEnds.Should().Be(ends + 1);
	}

	/// <summary>
	/// Renders a timeline that is following now, with visible columns 14 to 16 selected.
	/// </summary>
	/// <param name="followNowChange">The consumer's handling of the end of following.</param>
	/// <param name="chartSelection">Whether pressing the chart itself may start a selection.</param>
	private async Task<IRenderedComponent<PDTimeline>> RenderFollowingWithSelectionAsync(Task followNowChange, bool chartSelection)
	{
		_renderMin = _now.Date.AddDays(-30);
		_renderMax = null;
		var timeline = RenderTimeline(p => p
			.Add(x => x.FollowNow, true)
			.Add(x => x.Clock, new ManualClock(_now))
			.Add(x => x.FollowNowChanged, (bool _) => followNowChange)
			.Add(x => x.Options, new TimelineOptions { Selection = new TimelineSelectionOptions { Enabled = chartSelection } }));

		// the viewport shows the last 20 of the 31 days, so its column 14 is day 25
		await timeline.InvokeAsync(() => timeline.Instance.SetSelection(_renderMin.AddDays(25), _renderMin.AddDays(28)));
		timeline.Render();
		return timeline;
	}

	/// <summary>
	/// Verifies that a handle released while the consumer is still handling the end of live following is let go,
	/// so moving the pointer over it afterwards does not resize the selection.
	/// </summary>
	/// <param name="handle">The start handle (0) or the end handle (1).</param>
	/// <param name="column">The column the handle is in.</param>
	[Theory]
	[InlineData(0, 14)]
	[InlineData(1, 16)]
	public async Task Handle_ReleasedWhileFollowNowChangeIsHandled_IsLetGo(int handle, int column)
	{
		var handled = new TaskCompletionSource();
		var timeline = await RenderFollowingWithSelectionAsync(handled.Task, false);

		var down = Handle(timeline, handle).PointerDownAsync(At(column));
		var up = Handle(timeline, handle).PointerUpAsync(At(column));
		handled.SetResult();
		await Task.WhenAll(down, up).WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);
		await Handle(timeline, handle).PointerMoveAsync(At(15));

		_selections.Should().ContainSingle();
	}

	/// <summary>
	/// Verifies that pressing a handle while following now does not also press the chart beneath it, which would
	/// clear the selection being resized.
	/// </summary>
	/// <param name="handle">The start handle (0) or the end handle (1).</param>
	/// <param name="column">The column the handle is in.</param>
	[Theory]
	[InlineData(0, 14)]
	[InlineData(1, 16)]
	public async Task Handle_PressedWhileFollowNowChangeIsHandled_KeepsTheSelection(int handle, int column)
	{
		var handled = new TaskCompletionSource();
		var timeline = await RenderFollowingWithSelectionAsync(handled.Task, true);

		var down = Handle(timeline, handle).PointerDownAsync(At(column));
		handled.SetResult();
		await down.WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);

		timeline.FindAll("rect.tl-selection-handle").Should().HaveCount(2);
	}

	/// <summary>
	/// Verifies that a handle moved before the canvas position is known still ends the selection change.
	/// </summary>
	/// <param name="handle">The start handle (0) or the end handle (1).</param>
	/// <param name="from">The column the handle is dragged from.</param>
	/// <param name="to">The column the handle is dragged to.</param>
	[Theory]
	[InlineData(0, 2, 1)]
	[InlineData(1, 4, 6)]
	public async Task Handle_MovedBeforeCanvasXIsKnown_EndsTheChange(int handle, int from, int to)
	{
		var timeline = RenderTimeline();
		DragColumns(timeline, 2, 4);
		var ends = _selectionChangeEnds;
		var canvasX = HoldCanvasX();

		var down = Handle(timeline, handle).PointerDownAsync(At(from));
		await Handle(timeline, handle).PointerMoveAsync(At(to));
		canvasX.SetResult(10);
		await down.WaitAsync(_wait, Xunit.TestContext.Current.CancellationToken);
		await Handle(timeline, handle).PointerUpAsync(At(to));

		_selectionChangeEnds.Should().Be(ends + 1);
	}
}

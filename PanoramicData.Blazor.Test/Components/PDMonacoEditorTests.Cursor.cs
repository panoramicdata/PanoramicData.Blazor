using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Where the cursor is: the browser reports each move, with the document it was made in, only once someone listens.
/// </summary>
public partial class PDMonacoEditorTests
{
	private int TrackCursorCalls() => _module.Invocations.Count(i => i.Identifier == "trackCursor");

	/// <summary>Bound from the start, the browser is asked to report the cursor once the editor exists, and only once.</summary>
	[Fact]
	public async Task Bound_from_the_start_the_cursor_is_tracked_once_the_editor_exists()
	{
		var create = JSInterop.HoldVoid("blazorMonaco.editor.create");
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.CursorPositionChanged, _ => { }));
		TrackCursorCalls().Should().Be(0);

		create.Release();
		await Eventually.HoldsAsync(() => TrackCursorCalls().Should().Be(1));
		await EditorCreatedAsync(component);
		component.Render(parameters => parameters.Add(p => p.Language, "sql"));

		TrackCursorCalls().Should().Be(1);
	}

	/// <summary>Unbound, the browser is never asked to report the cursor; bound later, it is asked then.</summary>
	[Fact]
	public async Task Unbound_the_cursor_is_not_tracked_until_it_is_bound()
	{
		var component = Render<PDMonacoEditor>();
		await EditorCreatedAsync(component);
		TrackCursorCalls().Should().Be(0);

		component.Render(parameters => parameters.Add(p => p.CursorPositionChanged, _ => { }));

		TrackCursorCalls().Should().Be(1);
	}

	/// <summary>A move the browser reports raises CursorPositionChanged with its document, line, column and selection.</summary>
	[Fact]
	public async Task A_reported_move_raises_CursorPositionChanged()
	{
		List<PDMonacoCursorPosition> positions = [];
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(component);

		await component.InvokeAsync(() => component.Instance.OnCursorPositionChangedAsync("a", 3, 5, 7));

		positions.Should().Equal(new PDMonacoCursorPosition("a", 3, 5, 7));
	}

	/// <summary>A host's handler that throws is logged and never reaches the browser.</summary>
	[Fact]
	public async Task A_failing_handler_is_not_thrown_to_the_browser()
	{
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.CursorPositionChanged, _ => throw new InvalidDataException("The host's handler failed.")));
		await EditorCreatedAsync(component);

		var report = () => component.InvokeAsync(() => component.Instance.OnCursorPositionChangedAsync(null, 1, 2, 0));

		await report.Should().NotThrowAsync();
	}
}

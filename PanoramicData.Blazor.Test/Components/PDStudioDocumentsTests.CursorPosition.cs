using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Where the code editor's cursor is in the document shown, passed on to the host for its footer's Ln and Col.
/// </summary>
public partial class PDStudioDocumentsTests
{
	private static readonly RenderFragment _hostEditor = builder => builder.AddMarkupContent(0, "<div class=\"rich\">Rich text</div>");

	// As the browser reports a move: the document it was made in, then the line, column and characters selected
	private static Task CursorMovedAsync(IRenderedComponent<PDStudio> studio, string? key, int line, int column, int selected)
		=> studio.InvokeAsync(() => studio.FindComponent<PDMonacoEditor>().Instance.OnCursorPositionChangedAsync(key, line, column, selected));

	private int TrackCursorCalls() => _editor.Invocations.Count(i => i.Identifier == "trackCursor");

	/// <summary>Without documents, a move raises CursorPositionChanged with its line, column and selection length, after
	/// line 1, column 1 for the editor as it starts.</summary>
	[Fact]
	public async Task Without_documents_a_move_raises_its_line_column_and_selection_length()
	{
		List<PDStudioCursorPosition?> positions = [];
		var studio = Render<PDStudio>(p => p
			.Add(x => x.Options, new PDStudioOptions())
			.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);

		await CursorMovedAsync(studio, null, 3, 5, 7);

		TrackCursorCalls().Should().Be(1);
		positions.Should().Equal(new PDStudioCursorPosition(null, 1, 1, 0), new PDStudioCursorPosition(null, 3, 5, 7));
	}

	/// <summary>Choosing another document raises where its cursor was left, line 1, column 1 for one never focused.</summary>
	[Fact]
	public async Task Choosing_another_document_raises_where_its_cursor_was_left()
	{
		List<PDStudioCursorPosition?> positions = [];
		var studio = RenderStudio(_two, p => p
			.Add(x => x.ChosenDocumentKey, "a")
			.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);
		await CursorMovedAsync(studio, "a", 3, 5, 7);

		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "b"));
		await CursorMovedAsync(studio, "b", 2, 4, 0);
		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "a"));

		positions.Should().Equal(
			new PDStudioCursorPosition("a", 1, 1, 0),
			new PDStudioCursorPosition("a", 3, 5, 7),
			new PDStudioCursorPosition("b", 1, 1, 0),
			new PDStudioCursorPosition("b", 2, 4, 0),
			new PDStudioCursorPosition("a", 3, 5, 7));
	}

	/// <summary>A move reported for a document no longer shown raises nothing, and is where its cursor shows when it is
	/// chosen again.</summary>
	[Fact]
	public async Task A_move_in_a_document_not_shown_raises_nothing_until_it_is_chosen()
	{
		List<PDStudioCursorPosition?> positions = [];
		var studio = RenderStudio(_two, p => p
			.Add(x => x.ChosenDocumentKey, "b")
			.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);

		await CursorMovedAsync(studio, "a", 3, 5, 7);
		positions.Should().Equal(new PDStudioCursorPosition("b", 1, 1, 0));

		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "a"));
		positions.Should().HaveCount(2).And.EndWith(new PDStudioCursorPosition("a", 3, 5, 7));
	}

	/// <summary>A position is raised once, however often it is reported or the studio renders.</summary>
	[Fact]
	public async Task The_same_position_is_raised_once()
	{
		List<PDStudioCursorPosition?> positions = [];
		var studio = RenderStudio(_two, p => p.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);

		await CursorMovedAsync(studio, "a", 3, 5, 7);
		await CursorMovedAsync(studio, "a", 3, 5, 7);
		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "a"));

		positions.Should().Equal(new PDStudioCursorPosition("a", 1, 1, 0), new PDStudioCursorPosition("a", 3, 5, 7));
	}

	/// <summary>A document in the host's own editor has no position in the code editor, so null is raised.</summary>
	[Fact]
	public async Task A_document_in_the_hosts_editor_raises_null()
	{
		PDStudioDocument form = new("r", "Form.html") { UsesCodeEditor = false };
		List<PDStudioCursorPosition?> positions = [];
		var studio = RenderStudio([.. _two, form], p => p
			.Add(x => x.EditorContent, _hostEditor)
			.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);
		await CursorMovedAsync(studio, "a", 3, 5, 7);

		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "r"));
		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "a"));

		positions.Should().Equal(
			new PDStudioCursorPosition("a", 1, 1, 0),
			new PDStudioCursorPosition("a", 3, 5, 7),
			null,
			new PDStudioCursorPosition("a", 3, 5, 7));
	}

	/// <summary>Without documents, the host's editor in the code editor's place raises null, and clearing it raises the
	/// code editor's position again.</summary>
	[Fact]
	public async Task Without_documents_the_hosts_editor_raises_null()
	{
		List<PDStudioCursorPosition?> positions = [];
		var studio = Render<PDStudio>(p => p
			.Add(x => x.Options, new PDStudioOptions())
			.Add(x => x.EditorContent, _hostEditor)
			.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);

		studio.Render(p => p.Add(x => x.EditorContent, (RenderFragment?)null));

		positions.Should().Equal(null, new PDStudioCursorPosition(null, 1, 1, 0));
	}

	/// <summary>A document closed and given again starts at line 1, column 1, as its model was closed.</summary>
	[Fact]
	public async Task A_document_closed_and_given_again_starts_at_the_first_line()
	{
		List<PDStudioCursorPosition?> positions = [];
		var studio = RenderStudio(_two, p => p.Add(x => x.CursorPositionChanged, positions.Add));
		await EditorCreatedAsync(studio);
		await CursorMovedAsync(studio, "a", 3, 5, 7);

		studio.Render(p => p.Add(x => x.Documents, [_two[1]]));
		studio.Render(p => p.Add(x => x.Documents, _two).Add(x => x.ChosenDocumentKey, "a"));

		positions.Should().EndWith(new PDStudioCursorPosition("a", 1, 1, 0));
	}

	/// <summary>Without a handler the browser is never asked to report the cursor, and a move it reports changes nothing.</summary>
	[Fact]
	public async Task Without_a_handler_the_cursor_is_not_tracked()
	{
		var studio = RenderStudio(_two);
		await EditorCreatedAsync(studio);

		var move = () => CursorMovedAsync(studio, "a", 3, 5, 7);

		await move.Should().NotThrowAsync();
		studio.FindComponent<PDMonacoEditor>().Instance.CursorPositionChanged.HasDelegate.Should().BeFalse();
		TrackCursorCalls().Should().Be(0);
	}

	/// <summary>A host's handler that throws is logged, and the studio and the circuit carry on.</summary>
	[Fact]
	public async Task A_failing_handler_leaves_the_circuit_running()
	{
		var studio = RenderStudio(_two, p => p
			.Add(x => x.CursorPositionChanged, _ => throw new InvalidDataException("The host's handler failed.")));
		await EditorCreatedAsync(studio);

		await CursorMovedAsync(studio, "a", 3, 5, 7);
		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "b"));

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing handler must not end the circuit");
		studio.Instance.ShownDocumentKey.Should().Be("b");
	}
}

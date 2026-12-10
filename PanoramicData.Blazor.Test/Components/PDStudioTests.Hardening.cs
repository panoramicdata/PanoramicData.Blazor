using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// What a host or the browser does wrong never ends the circuit: documents with repeated or missing keys, option texts
/// that are not valid formats, a host editor that fails, host handlers that throw, and the Ctrl+Enter key's release.
/// </summary>
public partial class PDStudioTests
{
	private const string HostFailure = "The host's handler failed.";

	/// <summary>Documents with a repeated or missing key are shown once, or not at all, rather than ending the circuit as
	/// the tabs are put in their new order.</summary>
	[Fact]
	public void Documents_with_repeated_or_missing_keys_are_shown_once_and_never_end_the_circuit()
	{
		var studio = RenderDocuments();

		studio.Render(p => p.Add(x => x.Documents, [_queries[1], _queries[0], _queries[0] with { Title = "Copy" }, new PDStudioDocument(null!, "No key")]));

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("repeated keys must not end the circuit");
		studio.FindAll(".pd-studio-doc-tab").Select(tab => tab.GetAttribute("data-key")).Should().Equal("o", "q");
		studio.Instance.ShownDocumentKey.Should().Be("q");
	}

	/// <summary>No documents at all, given as null, is a studio without tabs.</summary>
	[Fact]
	public void Documents_given_as_null_are_no_documents()
	{
		var studio = RenderStudio(new PDStudioOptions(), p => p.Add(x => x.Documents, null!));

		studio.Instance.UsesDocuments.Should().BeFalse();
		studio.FindAll(".pd-studio-doc-tabs").Should().BeEmpty();
	}

	/// <summary>Option texts that are not valid formats are shown as they are rather than throwing as the studio renders.</summary>
	[Fact]
	public async Task Option_texts_that_are_not_valid_formats_are_shown_as_they_are()
	{
		var options = new PDStudioOptions
		{
			RunningElsewhereToolTip = "{doc} is running",
			StopRunningElsewhereToolTip = "Stop {doc}",
			GoToRunningDocumentToolTip = "Go to {1}",
			ChangedSinceLastRunToolTip = "Changed {"
		};
		var studio = RenderDocuments(options, p => p.Add(x => x.ExecuteMenuItems, [new MenuItem { Key = "explain", Text = "Explain" }]));
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => DotOf(studio, "q").Should().NotBeNull());
		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("q", "SELECT 11"));

		var hold = StartHeldRun(studio);
		Choose(studio, "o");

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's option text must not end the circuit");
		PlayButtonComponent(studio).ToolTip.Should().Be("Stop {doc}");
		studio.FindComponents<PDToolbarDropdown>().Single(d => d.Instance.Key == "execute-menu").Instance.ToolTip.Should().Be("{doc} is running");
		studio.Find(".pd-studio-results-status").GetAttribute("title").Should().Be("Go to {1}");
		hold.SetResult();
		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
	}

	/// <summary>A host editor that failed for one document shows again for the next, rather than leaving the error in
	/// its place for as long as the studio is open.</summary>
	[Fact]
	public void A_host_editor_that_failed_for_one_document_shows_again_for_the_next()
	{
		PDStudioDocument[] forms = [new("bad", "Bad.html") { UsesCodeEditor = false }, new("good", "Good.html") { UsesCodeEditor = false }];
		var shown = "bad";
		RenderFragment editor = builder =>
		{
			builder.OpenComponent<SometimesFailingEditor>(0);
			builder.AddAttribute(1, nameof(SometimesFailingEditor.Key), shown);
			builder.CloseComponent();
		};
		var studio = RenderStudio(new PDStudioOptions(), p => p
			.Add(x => x.Documents, forms)
			.Add(x => x.ChosenDocumentKey, "bad")
			.Add(x => x.EditorContent, editor));

		studio.FindAll(".pd-studio-editor-content .blazor-error-boundary").Should().ContainSingle();

		shown = "good";
		Choose(studio, "good");

		studio.FindAll(".pd-studio-editor-content .blazor-error-boundary").Should().BeEmpty();
		studio.Find(".pd-studio-editor-content .host-editor").TextContent.Should().Be("good");
		Renderer.UnhandledException.IsCompleted.Should().BeFalse();
	}

	/// <summary>Host handlers reached from Execute, its menu, New and Examples that throw are logged, and the studio and
	/// the circuit carry on.</summary>
	[Fact]
	public async Task Host_handlers_reached_from_the_toolbar_that_throw_leave_the_circuit_running()
	{
		var studio = RenderStudio(new PDStudioOptions(), p => p
			.Add(x => x.OnExecutionStateChanged, _ => throw new InvalidDataException(HostFailure))
			.Add(x => x.ExecuteMenuItems, [new MenuItem { Key = "explain", Text = "Explain" }])
			.Add(x => x.ExecuteMenuClick, _ => throw new InvalidDataException(HostFailure))
			.Add(x => x.ConfirmNewAsync, () => throw new InvalidDataException(HostFailure))
			.Add(x => x.Examples, [new PDStudioExample("Greeting", "<p>Hello</p>")]));
		await TypeAsync(studio, "SELECT 1");
		studio.Render(p => p.Add(x => x.CodeChanged, _ => throw new InvalidDataException(HostFailure)));
		var executeMenu = studio.FindComponents<PDToolbarDropdown>().Single(d => d.Instance.Key == "execute-menu").Instance;

		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		await studio.InvokeAsync(() => executeMenu.Click.InvokeAsync("explain"));
		await ToolbarButton(studio, "new").ClickAsync(new MouseEventArgs());
		await MenuAsync(studio, "Examples", "example-0");

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing handler must not end the circuit");
		_service.Calls.Should().ContainSingle();
	}

	/// <summary>Code to run from the host's own editor that throws is logged, and the studio and the circuit carry on.</summary>
	[Fact]
	public async Task Host_editor_code_that_throws_leaves_the_circuit_running()
	{
		var studio = RenderStudio(new PDStudioOptions(), p => p
			.Add(x => x.Documents, [new PDStudioDocument("form", "Form.html") { UsesCodeEditor = false }])
			.Add(x => x.EditorContent, b => b.AddMarkupContent(0, "<div>Form</div>"))
			.Add(x => x.EditorContentCode, () => throw new InvalidDataException(HostFailure)));

		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing editor must not end the circuit");
		_service.Calls.Should().BeEmpty();
		PlayButton(studio).TextContent.Should().Contain("Execute");
	}

	/// <summary>A run whose document has been closed can still be stopped, from whichever document shows; its overlay
	/// covers no document.</summary>
	[Fact]
	public async Task A_run_whose_document_has_been_closed_can_be_stopped_from_any_document()
	{
		var studio = RenderDocuments(new PDStudioOptions { IsEditingEnabledDuringExecution = false }, _ => { });
		StartHeldRun(studio);

		studio.Render(p => p.Add(x => x.Documents, [_queries[1]]));

		PlayButton(studio).TextContent.Should().Contain("Cancel");
		studio.FindAll(".pd-studio-editor-overlay").Should().BeEmpty();
		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
		PlayButton(studio).TextContent.Should().Contain("Execute");
	}

	/// <summary>Letting go of Ctrl+Enter does not cancel the run its press started: only the press runs or stops code.</summary>
	[Fact]
	public void Letting_go_of_CtrlEnter_does_not_cancel_the_run_it_started()
	{
		var studio = RenderDocuments();
		var events = Services.GetRequiredService<IGlobalEventService>();
		_service.Hold = new TaskCompletionSource();

		events.KeyDown(new KeyboardInfo { Key = "Enter", Code = "Enter", CtrlKey = true });
		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().Be("q"));
		events.KeyUp(new KeyboardInfo { Key = "Enter", Code = "Enter", CtrlKey = true });

		studio.Instance.ExecutingDocumentKey.Should().Be("q");
		PlayButton(studio).GetAttribute("title").Should().Contain("Ctrl");
		_service.Hold.SetResult();
		studio.WaitForAssertion(() => DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-success"));
	}

	private sealed class SometimesFailingEditor : ComponentBase
	{
		[Parameter] public string Key { get; set; } = string.Empty;

		protected override void OnParametersSet()
		{
			if (Key == "bad")
			{
				throw new InvalidOperationException("The host's editor failed.");
			}
		}

		protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
		{
			builder.OpenElement(0, "div");
			builder.AddAttribute(1, "class", "host-editor");
			builder.AddContent(2, Key);
			builder.CloseElement();
		}
	}
}

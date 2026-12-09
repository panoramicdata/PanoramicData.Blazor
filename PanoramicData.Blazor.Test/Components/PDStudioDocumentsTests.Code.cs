using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Each document's code: typed or set, shown or not, reported with the document it belongs to; the strip's gestures
/// reaching the host; and nothing a host or the browser does wrong ending the circuit.
/// </summary>
public partial class PDStudioDocumentsTests
{
	private static Task TypeAsync(IRenderedComponent<PDStudio> studio, string key, string code)
	{
		var editor = studio.FindComponent<PDMonacoEditor>().Instance;
		return studio.InvokeAsync(() => editor.ModelValueChanged.InvokeAsync(new PDMonacoModelValue(key, code)));
	}

	/// <summary>Typing in a document no longer shown raises DocumentCodeChanged only, leaving Code and CodeChanged to the
	/// document shown; typing the same text again raises nothing.</summary>
	[Fact]
	public async Task A_typed_change_to_a_hidden_document_raises_DocumentCodeChanged_only()
	{
		var codeChanges = new List<string>();
		var documentChanges = new List<PDStudioDocumentCodeChangedEventArgs>();
		var studio = RenderStudio(_two, p => p
			.Add(x => x.ChosenDocumentKey, "a")
			.Add(x => x.CodeChanged, code => codeChanges.Add(code))
			.Add(x => x.DocumentCodeChanged, change => documentChanges.Add(change)));

		await TypeAsync(studio, "b", "SELECT 22");

		codeChanges.Should().BeEmpty();
		studio.Instance.Code.Should().Be("SELECT 1");
		studio.Instance.GetDocumentCode("b").Should().Be("SELECT 22");

		await TypeAsync(studio, "a", "SELECT 11");
		await TypeAsync(studio, "a", "SELECT 11");

		codeChanges.Should().Equal("SELECT 11");
		studio.Instance.Code.Should().Be("SELECT 11");
		documentChanges.Should().Equal(new PDStudioDocumentCodeChangedEventArgs("b", "SELECT 22"), new PDStudioDocumentCodeChangedEventArgs("a", "SELECT 11"));
	}

	/// <summary>A change reported for a document that has gone is ignored.</summary>
	[Fact]
	public async Task A_typed_change_to_a_gone_document_is_ignored()
	{
		var documentChanges = new List<PDStudioDocumentCodeChangedEventArgs>();
		var studio = RenderStudio(_two, p => p.Add(x => x.DocumentCodeChanged, change => documentChanges.Add(change)));

		await TypeAsync(studio, "gone", "SELECT 3");

		documentChanges.Should().BeEmpty();
		studio.Instance.GetDocumentCode("gone").Should().BeNull();
	}

	/// <summary>Setting a hidden document's code sets its model, when it has one, and its code; one never shown yet
	/// starts with it; a key that names no document changes nothing.</summary>
	[Fact]
	public async Task SetDocumentCodeAsync_sets_a_hidden_documents_model_and_code()
	{
		PDStudioDocument third = new("c", "Gamma.sql") { Language = "sql" };
		var documentChanges = new List<PDStudioDocumentCodeChangedEventArgs>();
		var studio = RenderStudio([.. _two, third], p => p
			.Add(x => x.ChosenDocumentKey, "b")
			.Add(x => x.DocumentCodeChanged, change => documentChanges.Add(change)));
		await EditorCreatedAsync(studio);
		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "a"));

		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("b", "SELECT 99"));
		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("c", "SELECT 3"));
		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("gone", "SELECT 0"));

		EditorCalls("setModelValue").Should().ContainSingle().Which.Should().Equal("b", "SELECT 99");
		studio.Instance.GetDocumentCode("b").Should().Be("SELECT 99");
		studio.Instance.Code.Should().Be("SELECT 1");
		documentChanges.Select(change => change.Key).Should().Equal("b", "c");

		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "c"));

		EditorCalls("showModel").Last().Should().Equal("c", "SELECT 3", "sql");
		studio.Instance.Code.Should().Be("SELECT 3");
	}

	/// <summary>With documents, SetCodeAsync sets the shown document's code, through its own model.</summary>
	[Fact]
	public async Task SetCodeAsync_sets_the_shown_documents_code()
	{
		var codeChanges = new List<string>();
		var studio = RenderStudio(_two, p => p.Add(x => x.ChosenDocumentKey, "b").Add(x => x.CodeChanged, code => codeChanges.Add(code)));
		await EditorCreatedAsync(studio);

		await studio.InvokeAsync(() => studio.Instance.SetCodeAsync("SELECT 42"));

		EditorCalls("setModelValue").Should().ContainSingle().Which.Should().Equal("b", "SELECT 42");
		studio.Instance.Code.Should().Be("SELECT 42");
		studio.Instance.GetDocumentCode("b").Should().Be("SELECT 42");
		codeChanges.Should().Equal("SELECT 42");
	}

	/// <summary>Each of the strip's gestures reaches the host through the studio's own event.</summary>
	[Fact]
	public void The_strips_gestures_reach_the_host()
	{
		var chosen = new List<string>();
		var closing = new List<string>();
		var added = 0;
		var renames = new List<PDStudioDocumentRenamedEventArgs>();
		var moves = new List<PDStudioDocumentMovedEventArgs>();
		var menus = new List<PDStudioDocumentContextMenuEventArgs>();
		var studio = RenderStudio([_two[0], new("u", "Untitled 1") { IsUntitled = true }], p => p
			.Add(x => x.ChosenDocumentKeyChanged, key => chosen.Add(key))
			.Add(x => x.DocumentCloseRequested, key => closing.Add(key))
			.Add(x => x.DocumentAddRequested, () => added++)
			.Add(x => x.DocumentRenamed, rename => renames.Add(rename))
			.Add(x => x.DocumentMoved, move => moves.Add(move))
			.Add(x => x.DocumentContextMenu, menu => menus.Add(menu)));

		studio.Find(".pd-studio-doc-tab[data-key='u']").Click();
		studio.Find(".pd-studio-doc-tab[data-key='a'] .pd-studio-doc-tab-close").Click();
		studio.Find(".pd-studio-doc-tabs-add").Click();
		studio.Find(".pd-studio-doc-tab[data-key='u'] .pd-studio-doc-tab-title").DoubleClick();
		studio.Find(".pd-studio-doc-tab-rename").Input("Ticket Summary");
		studio.Find(".pd-studio-doc-tab-rename").KeyDown(new KeyboardEventArgs { Key = "Enter" });
		studio.Find(".pd-studio-doc-tab[data-key='a']").DragStart();
		studio.Find(".pd-studio-doc-tab[data-key='u']").Drop();
		studio.Find(".pd-studio-doc-tab[data-key='a']").ContextMenu(new MouseEventArgs { ClientX = 5, ClientY = 6 });

		chosen.Should().Equal("u");
		closing.Should().Equal("a");
		added.Should().Be(1);
		renames.Should().Equal(new PDStudioDocumentRenamedEventArgs("u", "Ticket Summary"));
		moves.Should().Equal(new PDStudioDocumentMovedEventArgs("a", 1));
		menus.Should().Equal(new PDStudioDocumentContextMenuEventArgs("a", 5, 6));
	}

	/// <summary>The studio's refusal reaches the strip: + is disabled with it as its tooltip and nothing asks for a new
	/// document; without one, + and a double-click on empty strip space both reach the host.</summary>
	[Fact]
	public void DocumentAddRefusal_disables_plus_until_it_is_withdrawn()
	{
		const string refusal = "You have 2 tabs open. Close one to open another.";
		var added = 0;
		var studio = RenderStudio(_two, p => p.Add(x => x.DocumentAddRequested, () => added++).Add(x => x.DocumentAddRefusal, refusal));

		var plus = studio.Find(".pd-studio-doc-tabs-add");
		plus.HasAttribute("disabled").Should().BeTrue();
		plus.GetAttribute("aria-disabled").Should().Be("true");
		plus.GetAttribute("title").Should().Be(refusal);
		plus.Click();
		studio.Find(".pd-studio-doc-tabs-space").DoubleClick();
		added.Should().Be(0);

		studio.Render(p => p.Add(x => x.DocumentAddRefusal, null));
		studio.Find(".pd-studio-doc-tabs-add").Click();
		studio.Find(".pd-studio-doc-tabs-space").DoubleClick();

		added.Should().Be(2);
		studio.Find(".pd-studio-doc-tabs-add").HasAttribute("disabled").Should().BeFalse();
		studio.Find(".pd-studio-doc-tabs-add").GetAttribute("title").Should().Be("New Tab");
	}

	/// <summary>Host handlers that throw are logged, and the studio and the circuit carry on.</summary>
	[Fact]
	public async Task Host_handlers_that_throw_leave_the_circuit_running()
	{
		var studio = RenderStudio(_two, p => p
			.Add(x => x.CodeChanged, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.DocumentCodeChanged, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.ChosenDocumentKeyChanged, _ => throw new InvalidDataException("The host's handler failed.")));

		await TypeAsync(studio, "a", "SELECT 11");
		await TypeAsync(studio, "b", "SELECT 22");
		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("b", "SELECT 23"));
		studio.Find(".pd-studio-doc-tab[data-key='b']").Click();

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing handler must not end the circuit");
		studio.Instance.Code.Should().Be("SELECT 11");
		studio.Instance.GetDocumentCode("b").Should().Be("SELECT 23");
	}

	/// <summary>The code editor failing in the browser as it switches or closes documents leaves the circuit running.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Editor_calls_that_fail_in_the_browser_leave_the_circuit_running(bool browserGone)
	{
		Exception failure = browserGone ? new JSDisconnectedException("The circuit has gone.") : new JSException("monaco is not defined");
		foreach (var identifier in new[] { "showModel", "closeModel", "setModelValue" })
		{
			_editor.SetupVoid(identifier, _ => true).SetException(failure);
		}

		var studio = RenderStudio(_two);
		await EditorCreatedAsync(studio);
		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "b"));
		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("b", "SELECT 3"));
		studio.Render(p => p.Add(x => x.Documents, [_two[1]]));

		ModelCallNames().Should().Equal("showModel", "showModel", "setModelValue", "closeModel");
		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a failure in the browser must not end the circuit");
	}

	/// <summary>A host editor that fails shows an error in its place, and the studio and the circuit carry on.</summary>
	[Fact]
	public void A_failing_host_editor_shows_an_error_and_leaves_the_circuit_running()
	{
		var studio = RenderStudio([new("r", "Form.html") { UsesCodeEditor = false }], p => p
			.Add(x => x.EditorContent, builder =>
			{
				builder.OpenComponent<FailingEditor>(0);
				builder.CloseComponent();
			}));

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing editor must not end the circuit");
		studio.Find(".pd-studio-editor-content .blazor-error-boundary").Should().NotBeNull();
		studio.FindAll(".pd-studio-doc-tab").Should().ContainSingle();
	}

	private sealed class FailingEditor : ComponentBase
	{
		protected override void OnInitialized() => throw new InvalidOperationException("The host's editor failed.");
	}
}

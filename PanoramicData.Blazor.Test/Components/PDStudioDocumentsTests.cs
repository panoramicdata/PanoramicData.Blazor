using AwesomeAssertions;
using BlazorMonaco.Editor;
using Bunit;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests that <see cref="PDStudio"/> shows its documents as tabs, the chosen one in the code editor through its own model,
/// or in the host's editor, and closes the models of documents that have gone.
/// </summary>
/// <remarks>
/// Unlike <see cref="PDStudioTests"/>, these keep the real code editor, answering its browser calls, so they can see
/// which document's model the studio asks it to show.
/// </remarks>
public partial class PDStudioDocumentsTests : BunitContext
{
	private const string EditorModulePath = "./_content/PanoramicData.Blazor/PDMonacoEditor.razor.js";

	private static readonly PDStudioDocument[] _two =
	[
		new("a", "Alpha.sql") { InitialCode = "SELECT 1", Language = "sql" },
		new("b", "Beta.sql") { InitialCode = "SELECT 2", Language = "sql" }
	];

	private readonly BunitJSModuleInterop _editor;

	/// <summary>Sets up the rendering context, the code editor's module and the strip's.</summary>
	public PDStudioDocumentsTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		Services.AddPanoramicDataBlazor();
		_editor = JSInterop.SetupModule(EditorModulePath);
		_editor.Setup<bool>("waitForMonaco", _ => true).SetResult(true);
		JSInterop.Setup<TextModel>(invocation => invocation.Identifier.EndsWith("getInstanceModel", StringComparison.Ordinal))
			.SetResult(new TextModel { Id = "model-1", Uri = "inmemory://model/1" });
		JSInterop.SetupModule("./_content/PanoramicData.Blazor/PDStudioDocumentTabs.razor.js");
	}

	private IRenderedComponent<PDStudio> RenderStudio(
		IReadOnlyList<PDStudioDocument> documents,
		Action<ComponentParameterCollectionBuilder<PDStudio>> parameters)
		=> Render<PDStudio>(builder =>
		{
			builder.Add(p => p.Documents, documents).Add(p => p.Options, new PDStudioOptions());
			parameters(builder);
		});

	private IRenderedComponent<PDStudio> RenderStudio(IReadOnlyList<PDStudioDocument> documents)
		=> RenderStudio(documents, _ => { });

	private static Task EditorCreatedAsync(IRenderedComponent<PDStudio> studio)
		=> studio.InvokeAsync(() => studio.FindComponent<StandaloneCodeEditor>().Instance.OnDidInit.InvokeAsync());

	// The arguments after the editor's own key, which is private to it
	private List<object?[]> EditorCalls(string identifier)
		=> [.. _editor.Invocations.Where(i => i.Identifier == identifier).Select(i => i.Arguments.Skip(1).ToArray())];

	private List<string> ModelCallNames()
		=> [.. _editor.Invocations.Select(i => i.Identifier).Where(identifier => identifier is "showModel" or "closeModel" or "setModelValue")];

	/// <summary>Without documents there is no strip, and the code editor shows and reports typing as it always has.</summary>
	[Fact]
	public async Task Without_documents_no_strip_shows_and_the_editor_works_as_it_always_has()
	{
		var studio = Render<PDStudio>(p => p.Add(x => x.Options, new PDStudioOptions()));
		await EditorCreatedAsync(studio);

		studio.FindAll(".pd-studio-doc-tabs").Should().BeEmpty();
		studio.Find(".pd-studio-editor-container").HasAttribute("hidden").Should().BeFalse();
		studio.Instance.UsesDocuments.Should().BeFalse();
		studio.Instance.ShownDocumentKey.Should().BeNull();
		var editor = studio.FindComponent<PDMonacoEditor>().Instance;
		editor.ValueChanged.HasDelegate.Should().BeTrue();
		editor.ModelValueChanged.HasDelegate.Should().BeFalse();
		ModelCallNames().Should().BeEmpty();
	}

	/// <summary>With documents the strip sits between the toolbar and the code editor, and a keystroke is read once, for
	/// the document it was made in.</summary>
	[Fact]
	public void With_documents_the_strip_sits_between_the_toolbar_and_the_editor()
	{
		var studio = RenderStudio(_two);

		var children = studio.Find(".pd-studio-editor-wrapper").Children.ToList();
		children.Should().HaveCountGreaterThanOrEqualTo(3);
		children[0].OuterHtml.Should().Contain("pd-studio-toolbar");
		children[1].ClassList.Should().Contain("pd-studio-doc-tabs");
		children[2].ClassList.Should().Contain("pd-studio-editor-container");
		studio.FindAll("[role=tab][data-key]").Select(tab => tab.GetAttribute("data-key")).Should().Equal("a", "b");
		var editor = studio.FindComponent<PDMonacoEditor>().Instance;
		editor.ValueChanged.HasDelegate.Should().BeFalse();
		editor.ModelValueChanged.HasDelegate.Should().BeTrue();
	}

	/// <summary>The chosen document shows in the code editor with its code and language, or the studio's language when
	/// it has none, and becomes the studio's Code.</summary>
	[Fact]
	public async Task The_chosen_document_shows_with_its_code_and_language()
	{
		PDStudioDocument plain = new("c", "Plain") { InitialCode = "<p>Hi</p>" };
		var studio = RenderStudio([.. _two, plain], p => p.Add(x => x.ChosenDocumentKey, "b"));
		await EditorCreatedAsync(studio);

		studio.Instance.ShownDocumentKey.Should().Be("b");
		studio.Instance.Code.Should().Be("SELECT 2");
		studio.Find(".pd-studio-doc-tab.active").GetAttribute("data-key").Should().Be("b");

		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "c"));

		EditorCalls("showModel").Should().SatisfyRespectively(
			first => first.Should().Equal("b", "SELECT 2", "sql"),
			second => second.Should().Equal("c", "<p>Hi</p>", "html"));
		studio.Instance.Code.Should().Be("<p>Hi</p>");
	}

	/// <summary>A host giving new records for the same documents, even with other code, shows no model again and keeps
	/// the code each document has.</summary>
	[Fact]
	public async Task New_records_for_the_same_documents_show_no_model_again()
	{
		var studio = RenderStudio(_two);
		await EditorCreatedAsync(studio);

		studio.Render(p => p.Add(x => x.Documents, [.. _two.Select(document => document with { InitialCode = "changed" })]));
		studio.Render(p => p.Add(x => x.Documents, [.. _two.Select(document => document with { InitialCode = "changed again" })]));

		ModelCallNames().Should().Equal("showModel");
		studio.Instance.Code.Should().Be("SELECT 1");
		studio.Instance.GetDocumentCode("a").Should().Be("SELECT 1");
	}

	/// <summary>A chosen key that names no document shows the first.</summary>
	[Fact]
	public async Task A_chosen_key_that_names_no_document_shows_the_first()
	{
		var studio = RenderStudio(_two, p => p.Add(x => x.ChosenDocumentKey, "gone"));
		await EditorCreatedAsync(studio);

		studio.Instance.ShownDocumentKey.Should().Be("a");
		EditorCalls("showModel").Should().ContainSingle().Which[0].Should().Be("a");
		studio.Find(".pd-studio-doc-tab.active").GetAttribute("data-key").Should().Be("a");
	}

	/// <summary>Removing the chosen document shows the next first, then closes the removed one's model, so a model is
	/// never closed while it shows.</summary>
	[Fact]
	public async Task Removing_the_chosen_document_shows_the_next_then_closes_its_model()
	{
		var studio = RenderStudio(_two, p => p.Add(x => x.ChosenDocumentKey, "a"));
		await EditorCreatedAsync(studio);

		studio.Render(p => p.Add(x => x.Documents, [_two[1]]));

		ModelCallNames().Should().Equal("showModel", "showModel", "closeModel");
		EditorCalls("showModel")[1][0].Should().Be("b");
		EditorCalls("closeModel").Should().ContainSingle().Which.Should().Equal("a");
		studio.Instance.GetDocumentCode("a").Should().BeNull();
	}

	/// <summary>A document in the host's own editor shows EditorContent in the code editor's place; while a code document
	/// shows, EditorContent stays in the page, hidden, so the host's editor is not made again.</summary>
	[Fact]
	public async Task A_document_in_the_hosts_editor_shows_EditorContent_which_stays_in_the_page_when_hidden()
	{
		PDStudioDocument form = new("r", "Form.html") { UsesCodeEditor = false };
		var studio = RenderStudio([_two[0], form], p => p
			.Add(x => x.ChosenDocumentKey, "a")
			.Add(x => x.EditorContent, b => b.AddMarkupContent(0, "<div class=\"rich\">Rich text</div>")));
		await EditorCreatedAsync(studio);

		studio.Find(".pd-studio-editor-container").HasAttribute("hidden").Should().BeFalse();
		studio.Find(".pd-studio-editor-content").HasAttribute("hidden").Should().BeTrue();
		studio.FindAll(".rich").Should().ContainSingle();

		studio.Render(p => p.Add(x => x.ChosenDocumentKey, "r"));

		studio.Find(".pd-studio-editor-container").HasAttribute("hidden").Should().BeTrue();
		studio.Find(".pd-studio-editor-content").HasAttribute("hidden").Should().BeFalse();
		ModelCallNames().Should().Equal("showModel");
	}

	/// <summary>Documents given before the browser has created the editor show once it has.</summary>
	[Fact]
	public async Task Documents_given_before_the_editor_exists_show_once_it_does()
	{
		// bUnit finishes creating the editor at once unless the browser's create call is held
		var create = JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var studio = RenderStudio(_two, p => p.Add(x => x.ChosenDocumentKey, "b"));

		ModelCallNames().Should().BeEmpty();
		studio.Instance.ShownDocumentKey.Should().Be("b");

		// Released only once made: a release before the call is made does not reach it
		await Eventually.HoldsAsync(() => JSInterop.Invocations["blazorMonaco.editor.create"].Should().NotBeEmpty());
		create.SetVoidResult();

		await Eventually.HoldsAsync(() => EditorCalls("showModel").Should().ContainSingle().Which.Should().Equal("b", "SELECT 2", "sql"));
	}
}

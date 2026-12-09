using AwesomeAssertions;
using BlazorMonaco.Editor;
using Bunit;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// A model per document: each shown in one call where it was left, closed, given new text, and each change reported with
/// the document it was made in.
/// </summary>
public partial class PDMonacoEditorTests
{
	private static readonly string[] _modelCalls = ["showModel", "closeModel", "setModelValue"];

	// The arguments after the editor's own key, which is private to the component
	private List<object?[]> ModelArguments(string identifier)
		=> [.. _module.Invocations.Where(i => i.Identifier == identifier).Select(i => i.Arguments.Skip(1).ToArray())];

	private List<string> ModelCallNames() => [.. _module.Invocations.Select(i => i.Identifier).Where(_modelCalls.Contains)];

	/// <summary>A document asked for before the browser has created the editor shows once it has.</summary>
	[Fact]
	public async Task A_document_asked_for_before_the_editor_exists_shows_once_it_does()
	{
		var create = JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var component = Render<PDMonacoEditor>();
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1", "sql"));

		ModelCallNames().Should().BeEmpty();
		component.Instance.ModelKey.Should().Be("a");

		// Released only once made: a release before the call is made does not reach it
		await Eventually.HoldsAsync(() => JSInterop.Invocations["blazorMonaco.editor.create"].Should().NotBeEmpty());
		create.SetVoidResult();

		await Eventually.HoldsAsync(() => ModelArguments("showModel").Should().ContainSingle().Which.Should().Equal("a", "SELECT 1", "sql"));
	}

	/// <summary>Each switch is one call to the browser, which saves, switches and restores together, so nothing jumps.</summary>
	[Fact]
	public async Task Each_switch_is_one_call()
	{
		var component = Render<PDMonacoEditor>();
		await EditorCreatedAsync(component);

		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1", "sql"));
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("b", "SELECT 2", "sql"));

		ModelCallNames().Should().Equal("showModel", "showModel");
		component.Instance.ModelKey.Should().Be("b");
	}

	/// <summary>A document shown without a language takes the editor's.</summary>
	[Fact]
	public async Task A_document_shown_without_a_language_takes_the_editors()
	{
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Language, "sql"));
		await EditorCreatedAsync(component);

		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1"));

		ModelArguments("showModel").Should().ContainSingle().Which[2].Should().Be("sql");
	}

	/// <summary>Closing disposes another document's model, never the one showing.</summary>
	[Fact]
	public async Task Closing_disposes_another_documents_model_but_never_the_one_showing()
	{
		var component = Render<PDMonacoEditor>();
		await EditorCreatedAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1"));
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("b", "SELECT 2"));

		await component.InvokeAsync(() => component.Instance.CloseModelAsync("a"));
		await component.InvokeAsync(() => component.Instance.CloseModelAsync("b"));

		ModelArguments("closeModel").Should().ContainSingle().Which.Should().Equal("a");
	}

	/// <summary>New text goes to the document named, whether or not it shows.</summary>
	[Fact]
	public async Task New_text_goes_to_the_document_named()
	{
		var component = Render<PDMonacoEditor>();
		await EditorCreatedAsync(component);

		await component.InvokeAsync(() => component.Instance.SetModelValueAsync("a", "SELECT 3"));

		ModelArguments("setModelValue").Should().ContainSingle().Which.Should().Equal("a", "SELECT 3");
	}

	/// <summary>New text for the document waiting to show, before the editor exists, is the text it shows with.</summary>
	[Fact]
	public async Task New_text_for_the_document_waiting_to_show_is_the_text_it_shows_with()
	{
		var create = JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Language, "sql"));
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1"));
		await component.InvokeAsync(() => component.Instance.SetModelValueAsync("a", "SELECT 3"));

		// Released only once made: a release before the call is made does not reach it
		await Eventually.HoldsAsync(() => JSInterop.Invocations["blazorMonaco.editor.create"].Should().NotBeEmpty());
		create.SetVoidResult();

		await Eventually.HoldsAsync(() => ModelArguments("showModel").Should().ContainSingle().Which.Should().Equal("a", "SELECT 3", "sql"));
		ModelArguments("setModelValue").Should().BeEmpty();
	}

	/// <summary>
	/// A change is reported with the document it was made in, even when another document shows by the time its text is read:
	/// the last keystrokes before a switch must never land in the next document.
	/// </summary>
	[Fact]
	public async Task A_change_is_reported_with_the_document_it_was_made_in_even_after_a_switch()
	{
		_module.Setup<string?>("getModelValue", i => (string?)i.Arguments[1] == "a").SetResult("text of a");
		_module.Setup<string?>("getModelValue", i => (string?)i.Arguments[1] == "b").SetResult("text of b");
		var readingTheEditor = JSInterop.Setup<string>("blazorMonaco.editor.model.getValue", _ => true);
		var reported = new List<PDMonacoModelValue>();

		// Bound to both, as a host may be: reading the editor's own text first is what leaves time for a switch
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.ModelValueChanged, value => reported.Add(value))
			.Add(p => p.ValueChanged, _ => { }));
		await EditorCreatedAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "text of a"));
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		var changing = component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("b", "text of b"));
		readingTheEditor.SetResult("text of b");
		await changing;

		reported.Should().Equal(new PDMonacoModelValue("a", "text of a"));
	}

	/// <summary>
	/// A document shown while the editor is still being set up, after another was asked for before it existed, is the one
	/// that shows: the older request is never shown after it.
	/// </summary>
	[Fact]
	public async Task A_document_shown_during_set_up_is_not_replaced_by_an_older_request()
	{
		var create = JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var tracking = _module.SetupVoid("trackEditor", _ => true);
		// Options asked for before the editor exists are sent after the waiting document, so their update shows set-up has finished
		var component = Render<PDMonacoEditor>();
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1"));
		await component.InvokeAsync(() => component.Instance.UpdateOptions(new EditorUpdateOptions { TabSize = 2 }));

		// Released only once made: a release before the call is made does not reach it
		await Eventually.HoldsAsync(() => JSInterop.Invocations["blazorMonaco.editor.create"].Should().NotBeEmpty());
		create.SetVoidResult();
		await Eventually.HoldsAsync(() => _module.Invocations.Select(i => i.Identifier).Should().Contain("trackEditor"));
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("b", "SELECT 2"));
		tracking.SetVoidResult();

		await Eventually.HoldsAsync(() => JSInterop.Invocations.Select(i => i.Identifier).Should().Contain(i => i.EndsWith("updateOptions", StringComparison.Ordinal)));
		ModelArguments("showModel").Select(arguments => arguments[0]).Should().Equal("b");
		component.Instance.ModelKey.Should().Be("b");
	}

	/// <summary>
	/// A change that arrives while a switch is still on its way to the browser was made in the document that showed, so it
	/// is reported with that document, not the one being switched to.
	/// </summary>
	[Fact]
	public async Task A_change_arriving_during_a_switch_is_reported_with_the_document_that_showed()
	{
		_module.Setup<string?>("getModelValue", i => (string?)i.Arguments[1] == "a").SetResult("text of a");
		_module.Setup<string?>("getModelValue", i => (string?)i.Arguments[1] == "b").SetResult("text of b");
		var reported = new List<PDMonacoModelValue>();
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.ModelValueChanged, value => reported.Add(value)));
		await EditorCreatedAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "text of a"));
		var switching = _module.SetupVoid("showModel", i => (string?)i.Arguments[1] == "b");
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		var switched = component.InvokeAsync(() => component.Instance.ShowModelAsync("b", "text of b"));
		await component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));
		switching.SetVoidResult();
		await switched;

		reported.Should().Equal(new PDMonacoModelValue("a", "text of a"));
		component.Instance.ModelKey.Should().Be("b");
	}

	/// <summary>
	/// With the browser gone, or a script error in the browser, the document calls do nothing and report nothing, rather
	/// than throw and end the circuit.
	/// </summary>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Document_calls_that_fail_in_the_browser_do_not_throw(bool browserGone)
	{
		Exception gone = browserGone ? new JSDisconnectedException("The circuit has gone.") : new JSException("monaco is not defined");
		_module.SetupVoid("showModel", _ => true).SetException(gone);
		_module.SetupVoid("closeModel", _ => true).SetException(gone);
		_module.SetupVoid("setModelValue", _ => true).SetException(gone);
		_module.Setup<string?>("getModelValue", _ => true).SetException(gone);
		var reported = new List<PDMonacoModelValue>();
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.ModelValueChanged, value => reported.Add(value)));
		await EditorCreatedAsync(component);
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		var calls = async () =>
		{
			await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "SELECT 1"));
			await component.InvokeAsync(() => component.Instance.ShowModelAsync("b", "SELECT 2"));
			await component.InvokeAsync(() => component.Instance.CloseModelAsync("a"));
			await component.InvokeAsync(() => component.Instance.SetModelValueAsync("b", "SELECT 3"));
			await component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));
		};

		await calls.Should().NotThrowAsync();
		reported.Should().BeEmpty();
		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a failure in the browser must not end the circuit");
	}

	/// <summary>A host's ModelValueChanged or ValueChanged handler that throws is logged, and the circuit carries on.</summary>
	[Fact]
	public async Task A_host_handler_that_throws_leaves_the_circuit_running()
	{
		_module.Setup<string?>("getModelValue", _ => true).SetResult("text of a");
		JSInterop.Setup<string>("blazorMonaco.editor.model.getValue", _ => true).SetResult("text of a");
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.ModelValueChanged, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(p => p.ValueChanged, _ => throw new InvalidDataException("The host's handler failed.")));
		await EditorCreatedAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "text of a"));
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		var change = () => component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));

		await change.Should().NotThrowAsync();
		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing handler must not end the circuit");
	}

	/// <summary>
	/// Each change reads the text from the browser only for the events someone listens to, as each read sends the whole
	/// document: a studio listening per document reads it once, not twice.
	/// </summary>
	[Fact]
	public async Task A_change_reads_the_text_only_for_the_events_someone_listens_to()
	{
		_module.Setup<string?>("getModelValue", _ => true).SetResult("text of a");
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.ModelValueChanged, _ => { }));
		await EditorCreatedAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowModelAsync("a", "text of a"));
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		await component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));

		_module.Invocations["getModelValue"].Should().ContainSingle();
		JSInterop.Invocations.Should().NotContain(i => i.Identifier == "blazorMonaco.editor.model.getValue");
	}
}

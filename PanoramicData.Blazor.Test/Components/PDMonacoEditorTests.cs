using AwesomeAssertions;
using BlazorMonaco;
using BlazorMonaco.Editor;
using Bunit;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Models.Monaco;
using Range = BlazorMonaco.Range;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests that <see cref="PDMonacoEditor"/> configures its Monaco editor, registers languages and completions
/// through its JavaScript module, relays editor events and forwards its commands to the editor.
/// </summary>
/// <remarks>
/// The Monaco editor itself runs only in a browser; here its JavaScript calls are answered by bUnit's
/// JavaScript interop, so these tests pin what the component asks of the editor and what it does with the
/// answers.
/// </remarks>
public partial class PDMonacoEditorTests : BunitContext
{
	private const string ModulePath = "./_content/PanoramicData.Blazor/PDMonacoEditor.razor.js";

	private readonly BunitJSModuleInterop _module;

	/// <summary>Sets up the rendering context, the component's module and the editor's model.</summary>
	public PDMonacoEditorTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		_module = JSInterop.SetupModule(ModulePath);
		_module.Setup<bool>("waitForMonaco", _ => true).SetResult(true);
		JSInterop.Setup<TextModel>(invocation => invocation.Identifier.EndsWith("getInstanceModel", StringComparison.Ordinal))
			.SetResult(new TextModel { Id = "model-1", Uri = "inmemory://model/1" });
	}

	/// <summary>The editor is created with the language, theme and value, and InitializeOptions can amend them.</summary>
	[Fact]
	public void The_editor_is_created_with_the_configured_options()
	{
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.Id, "ed")
			.Add(p => p.Language, "sql")
			.Add(p => p.Theme, "vs-dark")
			.Add(p => p.Value, "select 1")
			.Add(p => p.InitializeOptions, options => options.ReadOnly = true));

		var create = JSInterop.VerifyInvoke("blazorMonaco.editor.create");
		create.Arguments[0].Should().Be("ed");
		var options = create.Arguments[1]!.ToString();
		options.Should().Contain("\"language\":\"sql\"").And.Contain("\"theme\":\"vs-dark\"")
			.And.Contain("\"value\":\"select 1\"").And.Contain("\"readOnly\":true").And.Contain("\"automaticLayout\":true");
		component.Find(".pd-monacoeditor").Should().NotBeNull();
		_module.VerifyInvoke("initialize");
	}

	/// <summary>
	/// The editor failing as it starts, as it does when its page is left before Monaco has wired up its events, shows
	/// the could-not-load message instead of ending the circuit.
	/// </summary>
	[Fact]
	public void An_editor_that_fails_as_it_starts_shows_a_message_and_leaves_the_circuit_running()
	{
		JSInterop.SetupVoid("blazorMonaco.editor.setEventListener", _ => true)
			.SetException(new JSException("Couldn't find the editor with id: ed editors.length: 0"));

		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Id, "ed"));

		component.WaitForAssertion(() => component.Find(".pd-monacoeditor-unavailable").TextContent
			.Should().Be("The code editor could not be loaded. Refresh the page to try again."));
		Renderer.UnhandledException.IsCompleted.Should().BeFalse("an editor that fails must not end the circuit");
	}

	/// <summary>
	/// The editor failing as it starts after its page has been left, when the editor and its error boundary have
	/// already been removed, does not end the circuit either.
	/// </summary>
	[Fact]
	public async Task An_editor_that_fails_after_its_page_is_left_leaves_the_circuit_running()
	{
		var attachingListeners = JSInterop.SetupVoid("blazorMonaco.editor.setEventListener", _ => true);
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Id, "ed"));
		component.WaitForAssertion(() => JSInterop.VerifyInvoke("blazorMonaco.editor.setEventListener"));

		await DisposeComponentsAsync();
		attachingListeners.SetException(new JSException("Couldn't find the editor with id: ed editors.length: 0"));
		await Renderer.Dispatcher.InvokeAsync(() => { });

		var circuitEndedBy = Renderer.UnhandledException.IsCompleted ? (await Renderer.UnhandledException).Message : null;
		circuitEndedBy.Should().BeNull("an editor that fails after its page has gone must not end the circuit");
	}

	/// <summary>
	/// Registered languages are passed to the module and, once accepted, initialised; languages the module
	/// refuses are not; both cache initialisers then run.
	/// </summary>
	[Fact]
	public void Languages_and_caches_are_initialised_after_first_render()
	{
		_module.Setup<bool>("registerLanguage", invocation => (string?)invocation.Arguments[0] == "accepted").SetResult(true);
		_module.Setup<bool>("registerLanguage", invocation => (string?)invocation.Arguments[0] == "refused").SetResult(false);
		var initialised = new List<string>();
		var caches = new List<string>();
		Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.RegisterLanguages, languages =>
			{
				languages.Add(new Language { Id = "accepted" });
				languages.Add(new Language { Id = "refused" });
			})
			.Add(p => p.InitializeLanguage, language => initialised.Add($"sync {language.Id}"))
			.Add(p => p.InitializeLanguageAsync, language =>
			{
				initialised.Add($"async {language.Id}");
				return Task.CompletedTask;
			})
			.Add(p => p.InitializeCache, _ => caches.Add("sync"))
			.Add(p => p.InitializeCacheAsync, _ =>
			{
				caches.Add("async");
				return Task.CompletedTask;
			}));

		_module.Invocations["registerLanguage"].Should().HaveCount(2);
		initialised.Should().Equal("sync accepted", "async accepted");
		caches.Should().Equal("sync", "async");
	}

	/// <summary>Completions and signatures come from the method cache for the editor's language, unless suggestions are off.</summary>
	[Fact]
	public void Completions_and_signatures_come_from_the_method_cache()
	{
		var language = $"lang-{Guid.NewGuid():N}";
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.Language, language)
			.Add(p => p.InitializeCache, cache => cache.AddMethod(language, new MethodCache.Method { MethodName = "Sum", Description = "Adds" })));

		var completions = component.Instance.GetCompletions(new Range(1, 1, 1, 1), string.Empty);
		completions.Select(c => c.InsertText).Should().Equal("Sum");
		component.Instance.GetSignatures("Sum").Should().NotBeEmpty();

		component.Render(parameters => parameters.Add(p => p.ShowSuggestions, false));
		component.Instance.GetCompletions(new Range(1, 1, 1, 1), string.Empty).Should().BeEmpty();
		component.Instance.GetSignatures("Sum").Should().BeEmpty();
	}

	/// <summary>ResolveCompletionAsync asks UpdateCacheAsync for the method in the editor's language, and does nothing without it.</summary>
	[Fact]
	public async Task ResolveCompletion_updates_the_cache()
	{
		var requests = new List<string>();
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.Language, "calc")
			.Add(p => p.UpdateCacheAsync, (_, language, method) =>
			{
				requests.Add($"{language}.{method}");
				return Task.CompletedTask;
			}));

		await component.Instance.ResolveCompletionAsync("Max");
		requests.Should().Equal("calc.Max");

		var without = Render<PDMonacoEditor>();
		await FluentActions.Invoking(() => without.Instance.ResolveCompletionAsync("Max")).Should().NotThrowAsync();
	}

	/// <summary>A content change raises ValueChanged with the model's text.</summary>
	[Fact]
	public async Task A_content_change_raises_ValueChanged()
	{
		JSInterop.Setup<string>("blazorMonaco.editor.model.getValue", _ => true).SetResult("typed");
		var values = new List<string>();
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.ValueChanged, (string v) => values.Add(v)));
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		await component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));
		await component.InvokeAsync(() => editor.OnDidBlurEditorText.InvokeAsync());

		values.Should().Equal("typed");
	}

	/// <summary>With UpdateValueOnBlur only leaving the editor raises ValueChanged.</summary>
	[Fact]
	public async Task UpdateValueOnBlur_raises_ValueChanged_on_blur_only()
	{
		JSInterop.Setup<string>("blazorMonaco.editor.model.getValue", _ => true).SetResult("blurred");
		var values = new List<string>();
		var component = Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.UpdateValueOnBlur, true)
			.Add(p => p.ValueChanged, (string v) => values.Add(v)));
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;

		await component.InvokeAsync(() => editor.OnDidChangeModelContent.InvokeAsync(new ModelContentChangedEvent()));
		await component.InvokeAsync(() => editor.OnDidBlurEditorText.InvokeAsync());

		values.Should().Equal("blurred");
	}

	/// <summary>A selection change in the editor raises SelectionChanged with the new selection.</summary>
	[Fact]
	public async Task A_selection_change_raises_SelectionChanged()
	{
		Selection? received = null;
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.SelectionChanged, (Selection s) => received = s));
		var editor = component.FindComponent<StandaloneCodeEditor>().Instance;
		var selection = new Selection { StartLineNumber = 2, EndLineNumber = 3 };

		await component.InvokeAsync(() => editor.OnDidChangeCursorSelection.InvokeAsync(new CursorSelectionChangedEvent { Selection = selection }));

		received.Should().BeSameAs(selection);
	}

	/// <summary>Inserted text leaves the cursor at its end, as typing it would, on whichever line it ends.</summary>
	[Theory]
	[InlineData("[Calculate: value=1]", 3, 25)]
	[InlineData("", 3, 5)]
	[InlineData("line one\nline two", 4, 9)]
	[InlineData("one\r\ntwo\r\n", 5, 1)]
	public void Inserted_text_leaves_the_cursor_at_its_end(string text, int line, int column)
	{
		var selected = new Selection { StartLineNumber = 3, StartColumn = 5, EndLineNumber = 4, EndColumn = 2 };

		var cursor = PDMonacoEditor.CursorAfter(selected, text);

		(cursor.PositionLineNumber, cursor.PositionColumn).Should().Be((line, column));
		(cursor.SelectionStartLineNumber, cursor.SelectionStartColumn).Should().Be((line, column), "nothing is left selected");
	}

	/// <summary>The value, a range of it and the selection are read from the editor.</summary>
	[Fact]
	public async Task Values_and_selection_are_read_from_the_editor()
	{
		JSInterop.Setup<string>("blazorMonaco.editor.model.getValue", _ => true).SetResult("all");
		JSInterop.Setup<string>("blazorMonaco.editor.model.getValueInRange", _ => true).SetResult("part");
		JSInterop.Setup<Selection>(invocation => invocation.Identifier.EndsWith("getSelection", StringComparison.Ordinal))
			.SetResult(new Selection { StartLineNumber = 4 });
		var component = Render<PDMonacoEditor>();

		(await component.InvokeAsync(() => component.Instance.GetMonacoValueAsync(EndOfLinePreference.LF, false))).Should().Be("all");
		(await component.InvokeAsync(() => component.Instance.GetMonacoValueAsync(new Range(1, 1, 1, 4), EndOfLinePreference.CRLF))).Should().Be("part");
		(await component.InvokeAsync(component.Instance.GetSelection))!.StartLineNumber.Should().Be(4);
	}

	/// <summary>Commands are forwarded to the editor and its module.</summary>
	[Fact]
	public async Task Commands_are_forwarded_to_the_editor()
	{
		var component = Render<PDMonacoEditor>();
		var editor = component.Instance;

		await component.InvokeAsync(() => editor.SetMonacoValueAsync("new text"));
		await component.InvokeAsync(() => editor.SetSelectionAsync(new Selection(), "test"));
		await component.InvokeAsync(() => editor.UpdateOptions(new EditorUpdateOptions { ReadOnly = true }));
		await component.InvokeAsync(editor.ForceLayoutUpdateAsync);
		await component.InvokeAsync(() => editor.ExecuteEdits("test", [new IdentifiedSingleEditOperation { Text = "x" }]));
		await component.InvokeAsync(() => editor.DisableKeyBindingAsync(13, ctrlKey: true));
		await component.InvokeAsync(() => editor.EnableKeyBindingAsync(13, false, false, shiftKey: true));

		var identifiers = JSInterop.Invocations.Select(i => i.Identifier).ToList();
		identifiers.Should().Contain("blazorMonaco.editor.model.setValue")
			.And.Contain("blazorMonaco.editor.setSelection")
			.And.Contain("blazorMonaco.editor.updateOptions")
			.And.Contain("blazorMonaco.editor.layout")
			.And.Contain("blazorMonaco.editor.executeEdits");
		_module.VerifyInvoke("disableKeyBinding").Arguments.Should().Equal(13, true, false, false);
		_module.VerifyInvoke("enableKeyBinding").Arguments.Should().Equal(13, false, false, true);
	}

	/// <summary>Each key-binding overload passes the modifiers it was given, and no others, to the module.</summary>
	[Fact]
	public async Task Key_binding_overloads_pass_only_the_modifiers_given()
	{
		var component = Render<PDMonacoEditor>();
		var editor = component.Instance;

		await component.InvokeAsync(() => editor.DisableKeyBindingAsync(13));
		await component.InvokeAsync(() => editor.DisableKeyBindingAsync(14, true, true));
		await component.InvokeAsync(() => editor.EnableKeyBindingAsync(15, true));
		await component.InvokeAsync(() => editor.EnableKeyBindingAsync(16, false, true));

		_module.Invocations["disableKeyBinding"].Select(i => i.Arguments).Should().BeEquivalentTo(
			[new object[] { 13, false, false, false }, new object[] { 14, true, true, false }],
			options => options.WithStrictOrdering());
		_module.Invocations["enableKeyBinding"].Select(i => i.Arguments).Should().BeEquivalentTo(
			[new object[] { 15, true, false, false }, new object[] { 16, false, true, false }],
			options => options.WithStrictOrdering());
	}

	/// <summary>A theme change after the editor exists is applied to it once, and an unchanged theme is not re-sent.</summary>
	[Fact]
	public async Task A_theme_change_updates_the_editor_once()
	{
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Theme, "vs"));
		await EditorCreatedAsync(component);
		var atStartUp = UpdateOptionsCalls();

		component.Render(parameters => parameters.Add(p => p.Theme, "vs-dark"));
		component.Render(parameters => parameters.Add(p => p.Theme, "vs-dark"));

		UpdateOptionsCalls().Should().Be(atStartUp + 1);
	}

	/// <summary>A theme that arrives while the browser is still creating the editor is applied once it exists,
	/// rather than sent to an editor that is not there yet and then never sent again.</summary>
	[Fact]
	public void A_theme_set_while_the_editor_is_being_created_is_applied_once_it_exists()
	{
		// The browser has not finished creating the editor until this completes.
		var create = JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Theme, "sql-light"));

		component.Render(parameters => parameters.Add(p => p.Theme, "sql-dark"));
		UpdateOptionsCalls().Should().Be(0);

		create.SetVoidResult();

		component.WaitForAssertion(() => JSInterop.Invocations
			.Where(i => i.Identifier == "blazorMonaco.editor.updateOptions")
			.Should().ContainSingle().Which.Arguments[1]!.ToString().Should().Contain("sql-dark"));
	}

	/// <summary>Options given while the browser is still creating the editor are sent again once it exists, so they are
	/// not lost to an editor that was not there yet.</summary>
	[Fact]
	public async Task Options_given_while_the_editor_is_being_created_are_applied_once_it_exists()
	{
		var create = JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var component = Render<PDMonacoEditor>();
		await component.InvokeAsync(() => component.Instance.UpdateOptions(new EditorUpdateOptions { ReadOnly = true }));
		var beforeCreation = UpdateOptionsCalls();

		create.SetVoidResult();

		component.WaitForAssertion(() => UpdateOptionsCalls().Should().Be(beforeCreation + 1));
		JSInterop.Invocations.Last(i => i.Identifier == "blazorMonaco.editor.updateOptions")
			.Arguments[1]!.ToString().Should().Contain("\"readOnly\":true");
	}

	/// <summary>Options given once the editor exists are sent once, and not again.</summary>
	[Fact]
	public async Task Options_given_once_the_editor_exists_are_sent_once()
	{
		var component = Render<PDMonacoEditor>();
		await EditorCreatedAsync(component);
		var atStartUp = UpdateOptionsCalls();

		await component.InvokeAsync(() => component.Instance.UpdateOptions(new EditorUpdateOptions { ReadOnly = true }));
		await EditorCreatedAsync(component);

		UpdateOptionsCalls().Should().Be(atStartUp + 1);
	}

	/// <summary>A theme the editor was created with is not sent to it again.</summary>
	[Fact]
	public async Task The_creation_theme_is_not_sent_again()
	{
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Theme, "vs-dark"));

		await EditorCreatedAsync(component);

		UpdateOptionsCalls().Should().Be(0);
	}

	// BlazorMonaco raises OnDidInit once the browser has created the editor.
	private static Task EditorCreatedAsync(IRenderedComponent<PDMonacoEditor> component)
		=> component.InvokeAsync(() => component.FindComponent<StandaloneCodeEditor>().Instance.OnDidInit.InvokeAsync());

	/// <summary>A key disabled before Monaco has created the editor is given to it again once it has, as the first
	/// request can reach a page where Monaco has not loaded; a key enabled again since is not.</summary>
	[Fact]
	public async Task Keys_disabled_before_the_editor_exists_are_given_to_it_once_it_does()
	{
		var component = Render<PDMonacoEditor>();
		var editor = component.Instance;
		await component.InvokeAsync(() => editor.DisableKeyBindingAsync(13, ctrlKey: true));
		await component.InvokeAsync(() => editor.DisableKeyBindingAsync(9));
		await component.InvokeAsync(() => editor.EnableKeyBindingAsync(9));

		await EditorCreatedAsync(component);

		_module.Invocations["disableKeyBinding"].Select(i => i.Arguments).Should().BeEquivalentTo(
			[new object[] { 13, true, false, false }, new object[] { 9, false, false, false }, new object[] { 13, true, false, false }],
			options => options.WithStrictOrdering());
	}

	/// <summary>Custom languages, and the themes a host defines with them, are set up before the editor is created,
	/// so a custom theme exists when the editor asks for it.</summary>
	[Fact]
	public void Custom_languages_are_set_up_before_the_editor_is_created()
	{
		_module.Setup<bool>("registerLanguage", _ => true).SetResult(true);
		var createdBeforeLanguage = true;

		Render<PDMonacoEditor>(parameters => parameters
			.Add(p => p.RegisterLanguages, languages => languages.Add(new Language { Id = "sql" }))
			.Add(p => p.InitializeLanguageAsync, _ =>
			{
				createdBeforeLanguage = JSInterop.Invocations.Any(i => i.Identifier == "blazorMonaco.editor.create");
				return Task.CompletedTask;
			}));

		createdBeforeLanguage.Should().BeFalse();
		JSInterop.VerifyInvoke("blazorMonaco.editor.create");
	}

	/// <summary>If monaco never loads the editor is not created, which would throw where nothing can catch it, and a
	/// message says so instead.</summary>
	[Fact]
	public void When_monaco_never_loads_the_editor_is_not_created()
	{
		using var context = new BunitContext();
		context.JSInterop.Mode = JSRuntimeMode.Loose;
		context.JSInterop.SetupModule(ModulePath).Setup<bool>("waitForMonaco", _ => true).SetResult(false);

		var component = context.Render<PDMonacoEditor>();

		component.Find(".pd-monacoeditor-unavailable").TextContent.Should().Contain("could not be loaded");
		context.JSInterop.Invocations.Should().NotContain(i => i.Identifier == "blazorMonaco.editor.create");
	}

	private int UpdateOptionsCalls() => JSInterop.Invocations.Count(i => i.Identifier == "blazorMonaco.editor.updateOptions");

	/// <summary>A JavaScript failure while applying a theme is swallowed.</summary>
	[Fact]
	public async Task A_theme_update_failure_is_ignored()
	{
		JSInterop.SetupVoid("blazorMonaco.editor.updateOptions", _ => true).SetException(new JSException("gone"));
		var component = Render<PDMonacoEditor>();
		await EditorCreatedAsync(component);

		var act = () => component.Render(parameters => parameters.Add(p => p.Theme, "hc-black"));

		act.Should().NotThrow();
		UpdateOptionsCalls().Should().Be(1);
	}

	/// <summary>BlazorMonaco leaves the browser's editor alive when its component goes, and disposes it only when another
	/// editor takes its id, by when its .NET reference is released; so the component disposes the editor it created, by
	/// the key it recorded once the browser had created it.</summary>
	[Fact]
	public async Task Disposing_the_component_disposes_the_editor_the_browser_created_for_it()
	{
		var component = Render<PDMonacoEditor>(parameters => parameters.Add(p => p.Id, "Notes"));
		IReadOnlyList<object?> tracked = [];
		component.WaitForAssertion(() => tracked = _module.Invocations.Where(i => i.Identifier == "trackEditor").Should().ContainSingle().Subject.Arguments);
		tracked[1].Should().Be("Notes");

		await component.InvokeAsync(() => component.Instance.DisposeAsync().AsTask());

		_module.Invocations.Where(i => i.Identifier == "disposeEditor").Should().ContainSingle()
			.Which.Arguments.Should().Equal(tracked[0]);
	}

	/// <summary>A component gone before the browser created its editor asks for nothing to be disposed: it owns none.</summary>
	[Fact]
	public async Task A_component_gone_before_its_editor_was_created_disposes_nothing_in_the_browser()
	{
		// The browser is still creating the editor when the component goes
		JSInterop.SetupVoid("blazorMonaco.editor.create", _ => true);
		var component = Render<PDMonacoEditor>();

		await component.InvokeAsync(() => component.Instance.DisposeAsync().AsTask());

		_module.Invocations.Should().NotContain(i => i.Identifier == "disposeEditor");
	}

	/// <summary>After disposal the commands and reads do nothing.</summary>
	[Fact]
	public async Task After_disposal_commands_do_nothing()
	{
		var component = Render<PDMonacoEditor>();
		var editor = component.Instance;
		await editor.DisposeAsync();
		var before = JSInterop.Invocations.Count;

		(await editor.GetMonacoValueAsync(EndOfLinePreference.LF, false)).Should().BeEmpty();
		(await editor.GetMonacoValueAsync(new Range(1, 1, 1, 1), EndOfLinePreference.LF)).Should().BeEmpty();
		(await editor.GetSelection()).Should().BeNull();
		await editor.SetMonacoValueAsync("x");
		await editor.SetSelectionAsync(new Selection());
		await editor.UpdateOptions(new EditorUpdateOptions());
		await editor.ForceLayoutUpdateAsync();
		await editor.ExecuteEdits("x", []);
		await editor.DisableKeyBindingAsync(1);
		await editor.EnableKeyBindingAsync(1);

		JSInterop.Invocations.Count.Should().Be(before);
	}
}
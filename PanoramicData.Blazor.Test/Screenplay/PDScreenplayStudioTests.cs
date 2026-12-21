using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Screenplay;

/// <summary>
/// Tests for <see cref="PDScreenplayStudio"/>: what it reads from and writes to its host, its panels, and its read-only
/// states. The keystroke grammar runs in the browser, and its own tests run the conformance fixtures under Node.
/// </summary>
public partial class PDScreenplayStudioTests : BunitContext
{
	private const string Play = ">ACT ONE<\n\n.SCENE 1\n\nA kitchen.\n\nANNA\nIs it raining?\n\nBEN\nNo.\n\nANNA\nGood.\n";
	private readonly FakeScreenplayHost _host = new() { Text = Play };
	private readonly BunitJSModuleInterop _module;

	/// <summary>Sets up the rendering context.</summary>
	public PDScreenplayStudioTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		_module = JSInterop.SetupModule("./_content/PanoramicData.Blazor/PDScreenplayStudio.razor.js");
		_module.Mode = JSRuntimeMode.Loose;
		ComponentFactories.Add<PDMonacoEditor, HeadlessEditor>();
		Services.AddPanoramicDataBlazor();
		_host.Cast.Add(new ScreenplayCharacter("ANNA") { Colour = "#336699", Description = "A cook" });
		_host.Cast.Add(new ScreenplayCharacter("BEN"));
	}

	private IRenderedComponent<PDScreenplayStudio> RenderStudio(bool history = true, ScreenplaySurface surface = ScreenplaySurface.Computer, bool preview = false)
		=> Render<PDScreenplayStudio>(parameters =>
		{
			parameters
				.Add(p => p.DocumentSource, _host)
				.Add(p => p.CastSource, _host)
				.Add(p => p.Abbreviations, _host)
				.Add(p => p.Surface, surface)
				.Add(p => p.Documents, [new PDStudioDocument("play", "Play.fountain")]);
			if (history)
			{
				parameters.Add(p => p.History, _host);
			}

			if (preview)
			{
				parameters.Add(p => p.Preview, _host);
			}
		});

	private static Task ChangeAsync(IRenderedComponent<PDScreenplayStudio> studio, params ScreenplayTextChange[] changes)
		=> studio.InvokeAsync(() => studio.Instance.OnChangesAsync(changes));

	private static AngleSharp.Dom.IElement Button(IRenderedComponent<PDScreenplayStudio> studio, string text)
		=> studio.FindAll("button").First(button => button.TextContent.Trim() == text);

	/// <summary>The outline lists acts and scenes, and the cast lists the host's characters with their speeches.</summary>
	[Fact]
	public void Load_ShowsOutlineAndCast()
	{
		var studio = RenderStudio();

		_host.Calls.Should().Contain("Load play");
		studio.FindAll(".pd-screenplay-outline li").Select(item => item.TextContent.Trim()).Should().Equal("ACT ONE", "SCENE 1");
		studio.FindAll(".pd-screenplay-cast-name").Select(name => name.TextContent).Should().Equal("ANNA", "BEN");
		studio.FindAll(".pd-screenplay-cast-count").Select(count => count.TextContent).Should().Equal("2 speeches", "1 speech");
		studio.Find(".pd-screenplay-cast-swatch").GetAttribute("style").Should().Be("background-color: #336699");
		studio.Find(".pd-screenplay-cast-name").GetAttribute("title").Should().Be("A cook");
	}

	/// <summary>A colour that is not a plain colour is not written into the swatch's style.</summary>
	[Fact]
	public void Swatch_IgnoresUnsafeColour()
	{
		_host.Cast[0] = _host.Cast[0] with { Colour = "red; background-image: url(x)" };

		var studio = RenderStudio();

		studio.Find(".pd-screenplay-cast-swatch").HasAttribute("style").Should().BeFalse();
	}

	/// <summary>The editor is told the text, the cast and the abbreviations once it is attached.</summary>
	[Fact]
	public void Attach_SendsDocumentAndContext()
	{
		RenderStudio();

		_module.Invocations.Select(invocation => invocation.Identifier).Should().Contain(["attach", "setContext", "openDocument", "setReadOnly"]);
		var opened = _module.Invocations.Single(invocation => invocation.Identifier == "openDocument");
		opened.Arguments[1].Should().Be("play");
		opened.Arguments[2].Should().Be(Play);
	}

	/// <summary>Renders while the editor is still starting do not start it again, which would handle every key twice.</summary>
	[Fact]
	public void Attach_OnceWhileStarting()
	{
		var starting = _module.SetupVoid("attach", _ => true);
		var studio = RenderStudio();

		studio.Render();
		studio.Render();

		_module.Invocations.Count(invocation => invocation.Identifier == "attach").Should().Be(1);
		starting.SetVoidResult();
		studio.WaitForAssertion(() => _module.Invocations.Should().Contain(invocation => invocation.Identifier == "openDocument"));
	}

	/// <summary>Changes from the editor are applied against the version loaded, then the panels follow them.</summary>
	[Fact]
	public async Task Changes_AreSavedAndRead()
	{
		var studio = RenderStudio();

		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "\nBEN\nYes.\n"));

		_host.Applied.Should().ContainSingle().Which.BaseVersion.Should().Be(1);
		_host.Text.Should().EndWith("BEN\nYes.\n");
		studio.Instance.Text.Should().Be(_host.Text);
		studio.Instance.SaveStatus.Should().Be("Saved");
		studio.FindAll(".pd-screenplay-cast-count").Select(count => count.TextContent).Should().Equal("2 speeches", "2 speeches");

		await ChangeAsync(studio, new ScreenplayTextChange(0, 0, "Title: Rain\n\n"));

		_host.Applied[1].BaseVersion.Should().Be(2, "each save is against the version the last one made");
	}

	/// <summary>The preview is the component's own, with the script's text encoded.</summary>
	[Fact]
	public async Task Preview_EncodesText()
	{
		var studio = RenderStudio();

		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "\n<script>alert(1)</script>\n"));

		studio.Find(".pd-screenplay-preview").InnerHtml.Should().NotContain("<script>").And.Contain("&lt;script&gt;");
	}

	/// <summary>A save that conflicts makes the script read-only until the writer reloads it.</summary>
	[Fact]
	public async Task Conflict_ShowsBannerUntilReload()
	{
		var studio = RenderStudio();
		_host.ConflictNext = true;

		await ChangeAsync(studio, new ScreenplayTextChange(0, 0, "X"));

		studio.Instance.IsReadOnly.Should().BeTrue();
		studio.Instance.SaveStatus.Should().Be("Not saved");
		studio.Find(".alert-warning").TextContent.Should().Contain("changed elsewhere");
		_module.Invocations.Last(invocation => invocation.Identifier == "setReadOnly").Arguments[1].Should().Be(true);

		await ChangeAsync(studio, new ScreenplayTextChange(0, 0, "Y"));
		_host.Applied.Should().HaveCount(1, "nothing is saved while read-only");

		await studio.InvokeAsync(() => Button(studio, "Reload").Click());

		studio.Instance.IsReadOnly.Should().BeFalse();
		studio.Instance.Text.Should().EndWith("Elsewhere.");
		studio.FindAll(".alert-warning").Should().BeEmpty();
	}

	/// <summary>Another writer's changes show as they arrive, read-only, until this writer takes over.</summary>
	[Fact]
	public async Task RemoteChange_ShowsPenHolderUntilTakeOver()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => _host.RaiseRemote("play", new ScreenplaySnapshot(Play + "\nA bell.\n", 5) { PenHolder = "Sam" }));

		studio.WaitForAssertion(() => studio.Find(".alert-info").TextContent.Should().Contain("Sam is writing"));
		studio.Instance.IsReadOnly.Should().BeTrue();
		studio.Instance.Text.Should().EndWith("A bell.\n");
		studio.FindAll(".pd-screenplay-cast button").Where(button => button.TextContent == "Rename").Should().OnlyContain(button => button.HasAttribute("disabled"));

		await studio.InvokeAsync(() => Button(studio, "Take over").Click());

		_host.Calls.Should().Contain("TakeOver play");
		studio.Instance.IsReadOnly.Should().BeFalse();
		studio.FindAll(".alert-info").Should().BeEmpty();
	}

	/// <summary>Changes to another script, or older than the one shown, are ignored.</summary>
	[Fact]
	public async Task RemoteChange_IgnoresOtherKeysAndOldVersions()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => _host.RaiseRemote("other", new ScreenplaySnapshot("Other.", 9)));
		await studio.InvokeAsync(() => _host.RaiseRemote("play", new ScreenplaySnapshot("Old.", 1)));

		studio.Instance.Text.Should().Be(Play);
	}

	/// <summary>Renaming a character renames them with the host and rewrites their cues.</summary>
	[Fact]
	public async Task Rename_RenamesWithHostAndRewritesCues()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.FindAll("button[aria-label='Rename ANNA']").Single().Click());
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-cast input").Change("Hannah"));
		await studio.InvokeAsync(() => Button(studio, "Rename").Click());

		_host.Calls.Should().Contain("Rename ANNA HANNAH");
		_host.Text.Should().Contain("HANNAH\nIs it raining?").And.Contain("HANNAH\nGood.").And.NotContain("ANNA\n");
		studio.FindAll(".pd-screenplay-cast-name").Select(name => name.TextContent).Should().Equal("HANNAH", "BEN");
	}

	/// <summary>Escape cancels a rename.</summary>
	[Fact]
	public async Task Rename_EscapeCancels()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.Find("button[aria-label='Rename BEN']").Click());
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-cast input").KeyDown(new KeyboardEventArgs { Key = "Escape" }));

		studio.WaitForAssertion(() => studio.FindAll(".pd-screenplay-cast input.form-control-sm[aria-label^='New name']").Should().BeEmpty());
		_host.Calls.Should().NotContain(call => call.StartsWith("Rename", StringComparison.Ordinal));
	}

	/// <summary>Merging a character into another merges them with the host and gives their speeches to the other.</summary>
	[Fact]
	public async Task Merge_MergesWithHostAndRewritesCues()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.Find("button[aria-label='Merge BEN into another character']").Click());
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-cast .btn-primary").Click());

		_host.Calls.Should().Contain("Merge BEN ANNA");
		_host.Text.Should().Contain("ANNA\nNo.");
		studio.FindAll(".pd-screenplay-cast-name").Select(name => name.TextContent).Should().Equal("ANNA");
	}

	/// <summary>A character added in the panel, or by typing a new cue, is added with the host once.</summary>
	[Fact]
	public async Task AddCharacter_AddsOnce()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-add input").Change("Clara"));
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-add").Submit());
		await studio.InvokeAsync(() => studio.Instance.OnCharacterAddedAsync("CLARA"));
		await studio.InvokeAsync(() => studio.Instance.OnCharacterAddedAsync("DAN"));

		_host.Calls.Where(call => call.StartsWith("Add", StringComparison.Ordinal)).Should().Equal("Add CLARA", "Add DAN");
		studio.FindAll(".pd-screenplay-cast-name").Select(name => name.TextContent).Should().Equal("ANNA", "BEN", "CLARA", "DAN");
	}

	/// <summary>The history pane shows only with a history, opens a point and restores it.</summary>
	[Fact]
	public async Task History_OpensAndRestores()
	{
		RenderStudio(history: false).FindAll(".pd-screenplay-pane-tabs [role=tab]").Select(tab => tab.TextContent).Should().Equal("Preview", "Directions");

		var studio = RenderStudio();
		await studio.InvokeAsync(() => Button(studio, "History").Click());

		studio.FindAll(".pd-screenplay-timeline li").Should().HaveCount(2);
		studio.Find(".pd-screenplay-timeline .badge").TextContent.Should().Be("Read-through");

		await studio.InvokeAsync(() => studio.FindAll(".pd-screenplay-timeline button")[1].Click());
		studio.Find(".pd-screenplay-history .pd-screenplay-preview").TextContent.Should().Contain("number 1");

		await studio.InvokeAsync(() => Button(studio, "Restore this version").Click());

		_host.Calls.Should().Contain("Restore 1");
		studio.Instance.Text.Should().Be("An old version, number 1.");
		studio.FindAll(".pd-screenplay-timeline").Should().ContainSingle("the pane is back to the list");
	}

	/// <summary>The print preview asks the host for a PDF in the chosen house style.</summary>
	[Fact]
	public async Task Preview_AsksHostForPdf()
	{
		var studio = RenderStudio(preview: true);

		await studio.InvokeAsync(() => Button(studio, "Print preview").Click());

		_host.Calls.Should().Contain("Pdf Stage");
		studio.Find("iframe.pd-screenplay-pdf").GetAttribute("src").Should().StartWith("data:application/pdf;base64,");
	}

	/// <summary>Edited abbreviations and wording are saved, and a bad row is refused.</summary>
	[Fact]
	public async Task Directions_SaveAndRefuse()
	{
		var studio = RenderStudio();
		await studio.InvokeAsync(() => Button(studio, "Directions").Click());
		var rows = studio.FindAll(".pd-screenplay-directions-table tbody tr");
		rows.Should().HaveCount(ScreenplayAbbreviationSet.Defaults.Entries.Count);

		await studio.InvokeAsync(() => studio.Find($"#{studio.Instance.Id}-convention").Change(nameof(ScreenplayConvention.Classic)));
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-directions .btn-secondary").Click());
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-directions").Submit());

		studio.Find(".pd-screenplay-directions .text-danger").TextContent.Should().Contain("letters only");
		_host.Saved.Should().BeNull();

		var last = studio.FindAll(".pd-screenplay-directions-table tbody tr")[^1];
		await studio.InvokeAsync(() => last.QuerySelectorAll("input")[0].Change("k"));
		await studio.InvokeAsync(() => studio.FindAll(".pd-screenplay-directions-table tbody tr")[^1].QuerySelectorAll("input")[1].Change("Kneels"));
		await studio.InvokeAsync(() => studio.FindAll(".pd-screenplay-directions-table tbody tr")[^1].QuerySelectorAll("input")[2].Change("{who} kneels."));
		await studio.InvokeAsync(() => studio.FindAll(".pd-screenplay-directions-table tbody tr")[^1].QuerySelectorAll("input")[3].Change("{who} kneels."));
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-directions").Submit());

		_host.Saved.Should().NotBeNull();
		_host.Saved!.Convention.Should().Be(ScreenplayConvention.Classic);
		_host.Saved.Entries[^1].Should().Match<ScreenplayAbbreviation>(entry => entry.Abbreviation == "k" && entry.Name == "Kneels" && entry.Classic.One == "{who} kneels.");
		_host.Saved.Entries[0].Should().Be(ScreenplayAbbreviationSet.Defaults.Entries[0], "an unedited row keeps its plural and everyone wording");
	}

	/// <summary>Two rows with the same letters are refused.</summary>
	[Fact]
	public async Task Directions_RefuseDuplicates()
	{
		var studio = RenderStudio();
		await studio.InvokeAsync(() => Button(studio, "Directions").Click());

		await studio.InvokeAsync(() => studio.FindAll(".pd-screenplay-directions-table tbody tr")[1].QuerySelectorAll("input")[0].Change("E"));
		await studio.InvokeAsync(() => studio.Find(".pd-screenplay-directions").Submit());

		studio.Find(".pd-screenplay-directions .text-danger").TextContent.Should().Contain("more than once");
		_host.Saved.Should().BeNull();
	}

	/// <summary>A phone gets the text area and keyboard bar; a computer the code editor.</summary>
	[Fact]
	public async Task Surface_PhoneHasTextAreaAndKeyboardBar()
	{
		var phone = RenderStudio(surface: ScreenplaySurface.Phone);
		phone.FindAll("textarea.pd-screenplay-textarea").Should().ContainSingle();
		phone.Find(".pd-screenplay-keyboard-bar").TextContent.Should().Contain("Direction").And.Contain("Structure");
		phone.Find(".pd-screenplay-studio").ClassList.Should().Contain("pd-screenplay-phone");

		await phone.InvokeAsync(() => Button(phone, "Enter").Click());
		_module.Invocations.Should().Contain(invocation => invocation.Identifier == "bar" && Equals(invocation.Arguments[1], "enter"));

		var computer = RenderStudio();
		computer.FindAll("textarea").Should().BeEmpty();
		computer.FindAll(".headless-editor").Should().ContainSingle();
	}

	/// <summary>The reading view's settings toggle and are sent to the editor.</summary>
	[Fact]
	public async Task Reading_TogglesClasses()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.Find("button[title='Show the text larger']").Click());
		await studio.InvokeAsync(() => studio.Find("button[title='Show the text in high contrast']").Click());

		studio.Find(".pd-screenplay-studio").ClassList.Should().Contain(["pd-screenplay-larger", "pd-screenplay-contrast"]);
		studio.Find(".pd-screenplay-studio").ClassList.Should().NotContain("pd-screenplay-dyslexia");
		studio.FindComponent<PDMonacoEditor>().Instance.Theme.Should().Be("hc-black");
		_module.Invocations.Should().Contain(invocation => invocation.Identifier == "setReading");
	}

	/// <summary>The suggestions are a labelled listbox and the prompt and live region are in place.</summary>
	[Fact]
	public void Accessibility_ListboxPromptAndLiveRegion()
	{
		var studio = RenderStudio();
		var id = studio.Instance.Id;

		studio.Find($"#{id}-listbox").GetAttribute("role").Should().Be("listbox");
		studio.Find($"#{id}-live").GetAttribute("aria-live").Should().Be("polite");
		studio.FindAll($"#{id}-prompt").Should().ContainSingle();
	}

	/// <summary>Choosing another tab saves what is unsent, tells the host and loads the other script.</summary>
	[Fact]
	public async Task ChooseTab_LoadsOtherScript()
	{
		string? chosen = null;
		var studio = Render<PDScreenplayStudio>(parameters => parameters
			.Add(p => p.DocumentSource, _host)
			.Add(p => p.CastSource, _host)
			.Add(p => p.Abbreviations, _host)
			.Add(p => p.Surface, ScreenplaySurface.Computer)
			.Add(p => p.Documents, [new PDStudioDocument("play", "Play.fountain"), new PDStudioDocument("other", "Other.fountain")])
			.Add(p => p.ChosenKeyChanged, key => chosen = key));

		await studio.InvokeAsync(() => studio.FindComponent<PDStudioDocumentTabs>().Instance.Chosen.InvokeAsync("other"));

		chosen.Should().Be("other");
		studio.Instance.CurrentKey.Should().Be("other");
		_host.Calls.Should().Contain("Load other");
		_module.Invocations.Should().Contain(invocation => invocation.Identifier == "flushPending");
	}

	/// <summary>The component stops listening to its host as it goes, saving what the editor had not sent.</summary>
	[Fact]
	public async Task Dispose_StopsListening()
	{
		RenderStudio();
		_host.HasListeners.Should().BeTrue();

		await DisposeComponentsAsync();

		_host.HasListeners.Should().BeFalse();
		_module.Invocations.Should().Contain(invocation => invocation.Identifier == "detach");
	}

	private sealed class HeadlessEditor : PDMonacoEditor
	{
		protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder __builder)
			=> __builder.AddMarkupContent(0, "<div class=\"headless-editor\"></div>");
	}
}
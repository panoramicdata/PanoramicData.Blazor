using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Screenplay;

// The tabs, commands, save failures and PDF layouts a host such as a document editor with a File menu relies on.
public partial class PDScreenplayStudioTests
{
	private static readonly PDStudioDocument[] TwoScripts = [new("play", "Play.fountain"), new("film", "Film.fountain")];

	private static Task ChooseTabAsync(IRenderedComponent<PDScreenplayStudio> studio, string key)
		=> studio.InvokeAsync(() => studio.FindComponent<PDStudioDocumentTabs>().Instance.Chosen.InvokeAsync(key));

	// Changes that a host which is down fails to save
	private async Task FailToSaveAsync(IRenderedComponent<PDScreenplayStudio> studio, string text)
	{
		_host.FailApply = true;
		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, text));
	}

	private IRenderedComponent<PDScreenplayStudio> RenderTabs(bool preview = false, Action<ComponentParameterCollectionBuilder<PDScreenplayStudio>>? more = null)
		=> RenderStudio(history: false, preview: preview, documents: TwoScripts, more: more);

	private IEnumerable<string> Calls(string identifier)
		=> _module.Invocations.Where(invocation => invocation.Identifier == identifier).Select(invocation => string.Join('|', invocation.Arguments.Skip(1)));

	private static IEnumerable<string> HouseStyleOptions(IRenderedComponent<PDScreenplayStudio> studio)
		=> studio.FindAll("select[aria-label='House style'] option").Select(option => option.TextContent);

	/// <summary>Each script goes into an editor model of its own, so a tab keeps its text, caret and undo history.</summary>
	[Fact]
	public async Task Tabs_OpenEachScriptInItsOwnModel()
	{
		var studio = RenderTabs();
		await ChooseTabAsync(studio, "film");
		await ChooseTabAsync(studio, "play");

		Calls("openDocument").Should().Equal($"play|{Play}", $"film|{Play}", $"play|{Play}");
		Calls("setDocument").Should().BeEmpty();
	}

	/// <summary>A script the host closes is dropped from the editor, with the changes the host failed to save.</summary>
	[Fact]
	public async Task Tabs_ClosedScriptIsForgotten()
	{
		var studio = RenderTabs();
		await FailToSaveAsync(studio, "Title: Rain\n\n");
		studio.Instance.HasUnsavedChanges.Should().BeTrue();

		studio.Render(parameters => parameters.Add(p => p.Documents, [TwoScripts[1]]));

		Calls("forgetDocument").Should().Equal("play");
		studio.Instance.CurrentKey.Should().Be("film");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>A tab's last changes, still unsent when another tab is chosen, are saved to the tab they were made in.</summary>
	[Fact]
	public async Task Tabs_UnsentChangesGoToTheirOwnScript()
	{
		var studio = RenderTabs();
		_module.Setup<ScreenplayTextChange[]>("flushPending", _ => true).SetResult([new ScreenplayTextChange(0, 0, "Title: Rain\n\n")]);

		await ChooseTabAsync(studio, "film");

		_host.Calls.Should().Contain("Apply play").And.NotContain("Apply film");
		_host.Calls.IndexOf("Apply play").Should().BeLessThan(_host.Calls.IndexOf("Load film"));
	}

	/// <summary>The host's menu items are in the toolbar, and its Download actions use the script as written.</summary>
	[Fact]
	public async Task Host_ToolbarContentAndText()
	{
		var studio = RenderTabs(more: parameters => parameters.Add(p => p.ToolbarContent, builder => builder.AddMarkupContent(0, "<span class=\"host-file-menu\">File</span>")));
		_module.Setup<ScreenplayTextChange[]>("flushPending", _ => true).SetResult([new ScreenplayTextChange(Play.Length, 0, "More.\n")]);

		var text = await studio.InvokeAsync(() => studio.Instance.GetTextAsync());

		studio.Find(".pd-screenplay-toolbar .host-file-menu").TextContent.Should().Be("File");
		text.Should().EndWith("More.\n");
		_host.Text.Should().Be(text);
	}

	/// <summary>Each command is a toolbar button that asks the editor to run it, as one change.</summary>
	[Theory]
	[InlineData("Start a new character's cue", ScreenplayCommand.NewCharacter)]
	[InlineData("Write the other speaker's cue (Alt+Enter)", ScreenplayCommand.SwitchCharacter)]
	[InlineData("Write the next scene's heading (Ctrl+Enter)", ScreenplayCommand.AddScene)]
	[InlineData("Write the next act's heading", ScreenplayCommand.AddAct)]
	[InlineData("Start a stage direction or action", ScreenplayCommand.StageDirection)]
	[InlineData("Write a parenthetical", ScreenplayCommand.Parenthetical)]
	public async Task Commands_ToolbarButtonRunsCommand(string title, ScreenplayCommand command)
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.Find($"button[title=\"{title}\"]").Click());

		Calls("command").Should().Equal($"{command}|");
	}

	/// <summary>A host runs a command with an argument, such as the new character's name, but not while the script is read-only.</summary>
	[Fact]
	public async Task Commands_ExecuteWithArgumentUnlessReadOnly()
	{
		var studio = RenderStudio();
		await studio.InvokeAsync(() => studio.Instance.ExecuteAsync(ScreenplayCommand.NewCharacter, "CARL"));
		await studio.InvokeAsync(() => _host.RaiseRemote("play", new ScreenplaySnapshot(Play, 5) { PenHolder = "Sam" }));

		await studio.InvokeAsync(() => studio.Instance.ExecuteAsync(ScreenplayCommand.AddScene));

		Calls("command").Should().Equal("NewCharacter|CARL");
		studio.Find("button[title=\"Write a parenthetical\"]").HasAttribute("disabled").Should().BeTrue();
	}

	/// <summary>A host can hide the commands, such as when it has its own menu for them.</summary>
	[Fact]
	public void Commands_CanBeHidden()
	{
		var studio = RenderTabs(more: parameters => parameters.Add(p => p.ShowCommands, false));

		studio.FindAll("button[title=\"Write a parenthetical\"]").Should().BeEmpty();
	}

	/// <summary>A host that fails to save leaves the changes in the component, which says so and reports it for the tab's marker.</summary>
	[Fact]
	public async Task SaveFailure_KeepsChangesAndReports()
	{
		var reports = new List<ScreenplaySaveEventArgs>();
		var studio = RenderTabs(more: parameters => parameters.Add(p => p.SaveStateChanged, report => reports.Add(report)));

		await FailToSaveAsync(studio, "More.\n");

		studio.Instance.SaveStatus.Should().Be("Save failed");
		studio.Instance.HasUnsavedChanges.Should().BeTrue();
		studio.Instance.Text.Should().EndWith("More.\n");
		studio.Find(".alert-danger").TextContent.Should().Contain("not saved");
		reports.Should().ContainSingle().Which.Should().Match<ScreenplaySaveEventArgs>(report => report.Key == "play" && report.State == ScreenplaySaveState.Failed && report.Error!.Message == "The store is unavailable.");
	}

	/// <summary>The next change sends the failed ones too, and the tab is saved.</summary>
	[Fact]
	public async Task SaveFailure_NextChangeSendsBoth()
	{
		var reports = new List<ScreenplaySaveEventArgs>();
		var studio = RenderTabs(more: parameters => parameters.Add(p => p.SaveStateChanged, report => reports.Add(report)));
		await FailToSaveAsync(studio, "One.\n");
		_host.FailApply = false;

		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length + 5, 0, "Two.\n"));

		_host.Text.Should().EndWith("One.\nTwo.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
		studio.Instance.SaveStatus.Should().Be("Saved");
		studio.FindAll(".alert-danger").Should().BeEmpty();
		reports.Select(report => report.State).Should().Equal(ScreenplaySaveState.Failed, ScreenplaySaveState.Saved);
	}

	/// <summary>Try again sends the kept changes without another keystroke.</summary>
	[Fact]
	public async Task SaveFailure_TryAgainSends()
	{
		var studio = RenderTabs();
		await FailToSaveAsync(studio, "One.\n");
		_host.FailApply = false;

		await studio.InvokeAsync(() => Button(studio, "Try again").Click());

		_host.Text.Should().EndWith("One.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>Changes that failed to save are still in the tab when another is chosen and the first is chosen again.</summary>
	[Fact]
	public async Task SaveFailure_SurvivesChangingTab()
	{
		var studio = RenderTabs();
		await FailToSaveAsync(studio, "One.\n");

		await ChooseTabAsync(studio, "film");
		_host.FailApply = false;
		await ChooseTabAsync(studio, "play");

		studio.Instance.Text.Should().EndWith("One.\n");
		_host.Text.Should().EndWith("One.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>A change that arrives while a save is in flight is sent after it, once, against the version it made.</summary>
	[Fact]
	public async Task SaveOverlap_ChangeDuringSendIsSentOnce()
	{
		var studio = RenderTabs();
		_host.Gate = new TaskCompletionSource();
		var first = ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "A.\n"));
		var second = ChangeAsync(studio, new ScreenplayTextChange(Play.Length + 3, 0, "B.\n"));

		_host.Gate.SetResult();
		await Task.WhenAll(first, second);

		_host.Applied.Select(call => string.Concat(call.Changes.Select(change => change.Text))).Should().Equal("A.\n", "B.\n");
		_host.Text.Should().Be(Play + "A.\nB.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>An edit that fails while the next one waits is sent with it, in order, and not lost or sent twice.</summary>
	[Fact]
	public async Task SaveOverlap_FailureThenChangeSendsBothOnce()
	{
		var studio = RenderTabs();
		_host.FailApply = true;
		_host.Gate = new TaskCompletionSource();
		var first = ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "A.\n"));
		var second = ChangeAsync(studio, new ScreenplayTextChange(Play.Length + 3, 0, "B.\n"));
		_host.FailApply = false;

		_host.Gate.SetResult();
		await Task.WhenAll(first, second);

		_host.Applied.Select(call => string.Concat(call.Changes.Select(change => change.Text))).Should().Equal("A.\n", "A.\nB.\n");
		_host.Text.Should().Be(Play + "A.\nB.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>A retry in flight while the writer types is not repeated by the next save.</summary>
	[Fact]
	public async Task SaveOverlap_RetryThenChangeDoesNotApplyTwice()
	{
		var studio = RenderTabs();
		await FailToSaveAsync(studio, "A.\n");
		_host.FailApply = false;
		_host.Gate = new TaskCompletionSource();
		var retry = studio.InvokeAsync(() => Button(studio, "Try again").Click());
		var typing = ChangeAsync(studio, new ScreenplayTextChange(Play.Length + 3, 0, "B.\n"));

		_host.Gate.SetResult();
		await Task.WhenAll(retry, typing);

		_host.Applied.Select(call => string.Concat(call.Changes.Select(change => change.Text))).Should().Equal("A.\n", "A.\n", "B.\n");
		_host.Text.Should().Be(Play + "A.\nB.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>The layouts offered follow the script shown, so a host can offer those of its type.</summary>
	[Fact]
	public async Task Preview_HouseStylesFollowTheScript()
	{
		var studio = RenderTabs(preview: true);
		HouseStyleOptions(studio).Should().Equal("Stage", "Screen");

		await ChooseTabAsync(studio, "film");

		HouseStyleOptions(studio).Should().Equal("Feature");
		await studio.InvokeAsync(() => Button(studio, "Print preview").Click());
		_host.Calls.Should().Contain("Pdf Feature");
	}

	/// <summary>A host's Download PDF gets the bytes, Preview PDF shows the pane, and without a printer there is no PDF.</summary>
	[Fact]
	public async Task Preview_HostDownloadsAndShowsPdf()
	{
		var studio = RenderTabs(preview: true);

		var pdf = await studio.InvokeAsync(() => studio.Instance.RenderPdfAsync("Screen"));
		await studio.InvokeAsync(() => studio.Instance.ShowPreviewAsync());
		var plain = RenderTabs();
		var none = await plain.InvokeAsync(() => plain.Instance.RenderPdfAsync());

		pdf.Should().Equal("%PDF-1.4"u8.ToArray());
		none.Should().BeNull();
		_host.Calls.Should().Contain(["Pdf Screen", "Pdf Stage"]);
		studio.Find("iframe.pd-screenplay-pdf").GetAttribute("src").Should().StartWith("data:application/pdf;base64,");
	}
}

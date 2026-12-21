using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Screenplay;

// The tabs, commands, save failures and PDF layouts a host such as a document editor with a File menu relies on.
public partial class PDScreenplayStudioTests
{
	private static readonly PDStudioDocument[] TwoScripts = [new("play", "Play.fountain"), new("film", "Film.fountain")];

	private IRenderedComponent<PDScreenplayStudio> RenderTabs(IReadOnlyList<PDStudioDocument> documents, bool preview = false, Action<ComponentParameterCollectionBuilder<PDScreenplayStudio>>? more = null)
		=> Render<PDScreenplayStudio>(parameters =>
		{
			parameters
				.Add(p => p.DocumentSource, _host)
				.Add(p => p.CastSource, _host)
				.Add(p => p.Abbreviations, _host)
				.Add(p => p.Surface, ScreenplaySurface.Computer)
				.Add(p => p.Documents, documents)
				.Add(p => p.Preview, preview ? _host : null);
			more?.Invoke(parameters);
		});

	private IEnumerable<string> Calls(string identifier)
		=> _module.Invocations.Where(invocation => invocation.Identifier == identifier).Select(invocation => string.Join('|', invocation.Arguments.Skip(1)));

	/// <summary>Each script goes into an editor model of its own, so a tab keeps its text, caret and undo history.</summary>
	[Fact]
	public async Task Tabs_OpenEachScriptInItsOwnModel()
	{
		var studio = RenderTabs(TwoScripts);
		await studio.InvokeAsync(() => studio.FindComponent<PDStudioDocumentTabs>().Instance.Chosen.InvokeAsync("film"));
		await studio.InvokeAsync(() => studio.FindComponent<PDStudioDocumentTabs>().Instance.Chosen.InvokeAsync("play"));

		Calls("openDocument").Should().Equal($"play|{Play}", $"film|{Play}", $"play|{Play}");
		Calls("setDocument").Should().BeEmpty();
	}

	/// <summary>A script the host closes is dropped from the editor, with the changes the host failed to save.</summary>
	[Fact]
	public async Task Tabs_ClosedScriptIsForgotten()
	{
		var studio = RenderTabs(TwoScripts);
		_host.FailApply = true;
		await ChangeAsync(studio, new ScreenplayTextChange(0, 0, "Title: Rain\n\n"));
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
		var studio = RenderTabs(TwoScripts);
		_module.Setup<ScreenplayTextChange[]>("flushPending", _ => true).SetResult([new ScreenplayTextChange(0, 0, "Title: Rain\n\n")]);

		await studio.InvokeAsync(() => studio.FindComponent<PDStudioDocumentTabs>().Instance.Chosen.InvokeAsync("film"));

		_host.Calls.Should().Contain("Apply play").And.NotContain("Apply film");
		_host.Calls.IndexOf("Apply play").Should().BeLessThan(_host.Calls.IndexOf("Load film"));
	}

	/// <summary>The host's menu items are in the toolbar, and its Download actions use the script as written.</summary>
	[Fact]
	public async Task Host_ToolbarContentAndText()
	{
		var studio = RenderTabs(TwoScripts, more: parameters => parameters.Add(p => p.ToolbarContent, builder => builder.AddMarkupContent(0, "<span class=\"host-file-menu\">File</span>")));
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

	/// <summary>A host runs a command with an argument, such as the new character's name.</summary>
	[Fact]
	public async Task Commands_ExecuteWithArgument()
	{
		var studio = RenderStudio();

		await studio.InvokeAsync(() => studio.Instance.ExecuteAsync(ScreenplayCommand.NewCharacter, "CARL"));

		Calls("command").Should().Equal("NewCharacter|CARL");
	}

	/// <summary>No command runs while someone else holds the pen, and the buttons are disabled.</summary>
	[Fact]
	public async Task Commands_NotWhileReadOnly()
	{
		var studio = RenderStudio();
		await studio.InvokeAsync(() => _host.RaiseRemote("play", new ScreenplaySnapshot(Play, 5) { PenHolder = "Sam" }));

		await studio.InvokeAsync(() => studio.Instance.ExecuteAsync(ScreenplayCommand.AddScene));

		Calls("command").Should().BeEmpty();
		studio.Find("button[title=\"Write a parenthetical\"]").HasAttribute("disabled").Should().BeTrue();
	}

	/// <summary>A host can hide the commands, such as when it has its own menu for them.</summary>
	[Fact]
	public void Commands_CanBeHidden()
	{
		var studio = RenderTabs(TwoScripts, more: parameters => parameters.Add(p => p.ShowCommands, false));

		studio.FindAll("button[title=\"Write a parenthetical\"]").Should().BeEmpty();
	}

	/// <summary>A host that fails to save leaves the changes in the component, which says so and reports it for the tab's marker.</summary>
	[Fact]
	public async Task SaveFailure_KeepsChangesAndReports()
	{
		var reports = new List<ScreenplaySaveEventArgs>();
		var studio = RenderTabs(TwoScripts, more: parameters => parameters.Add(p => p.SaveStateChanged, report => reports.Add(report)));
		_host.FailApply = true;

		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "More.\n"));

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
		var studio = RenderTabs(TwoScripts, more: parameters => parameters.Add(p => p.SaveStateChanged, report => reports.Add(report)));
		_host.FailApply = true;
		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "One.\n"));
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
		var studio = RenderTabs(TwoScripts);
		_host.FailApply = true;
		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "One.\n"));
		_host.FailApply = false;

		await studio.InvokeAsync(() => Button(studio, "Try again").Click());

		_host.Text.Should().EndWith("One.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>Changes that failed to save are still in the tab when another is chosen and the first is chosen again.</summary>
	[Fact]
	public async Task SaveFailure_SurvivesChangingTab()
	{
		var studio = RenderTabs(TwoScripts);
		_host.FailApply = true;
		await ChangeAsync(studio, new ScreenplayTextChange(Play.Length, 0, "One.\n"));
		var tabs = studio.FindComponent<PDStudioDocumentTabs>().Instance;

		await studio.InvokeAsync(() => tabs.Chosen.InvokeAsync("film"));
		_host.FailApply = false;
		await studio.InvokeAsync(() => tabs.Chosen.InvokeAsync("play"));

		studio.Instance.Text.Should().EndWith("One.\n");
		_host.Text.Should().EndWith("One.\n");
		studio.Instance.HasUnsavedChanges.Should().BeFalse();
	}

	/// <summary>The layouts offered follow the script shown, so a host can offer those of its type.</summary>
	[Fact]
	public async Task Preview_HouseStylesFollowTheScript()
	{
		var studio = RenderTabs(TwoScripts, preview: true);
		studio.FindAll("select[aria-label='House style'] option").Select(option => option.TextContent).Should().Equal("Stage", "Screen");

		await studio.InvokeAsync(() => studio.FindComponent<PDStudioDocumentTabs>().Instance.Chosen.InvokeAsync("film"));

		studio.FindAll("select[aria-label='House style'] option").Select(option => option.TextContent).Should().Equal("Feature");
		await studio.InvokeAsync(() => Button(studio, "Print preview").Click());
		_host.Calls.Should().Contain("Pdf Feature");
	}

	/// <summary>A host's Download PDF gets the bytes, and Preview PDF shows the pane.</summary>
	[Fact]
	public async Task Preview_HostDownloadsAndShowsPdf()
	{
		var studio = RenderTabs(TwoScripts, preview: true);

		var pdf = await studio.InvokeAsync(() => studio.Instance.RenderPdfAsync("Screen"));
		await studio.InvokeAsync(() => studio.Instance.ShowPreviewAsync());

		pdf.Should().Equal("%PDF-1.4"u8.ToArray());
		_host.Calls.Should().Contain(["Pdf Screen", "Pdf Stage"]);
		studio.Find("iframe.pd-screenplay-pdf").GetAttribute("src").Should().StartWith("data:application/pdf;base64,");
	}

	/// <summary>Without a printer from the host, there is no PDF to download.</summary>
	[Fact]
	public async Task Preview_NoPrinterGivesNoPdf()
	{
		var studio = RenderTabs(TwoScripts);

		(await studio.InvokeAsync(() => studio.Instance.RenderPdfAsync())).Should().BeNull();
	}
}
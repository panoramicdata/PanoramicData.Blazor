using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Each document keeps its own run output: a run belongs to the document shown as it starts, whichever shows while it
/// runs; another document cannot run, though it can stop it; the status bar follows it; and it leaves a result dot.
/// </summary>
public partial class PDStudioTests
{
	private static readonly PDStudioDocument[] _queries =
	[
		new("q", "Query.sql") { InitialCode = "SELECT 1" },
		new("o", "Other.sql") { InitialCode = "SELECT 2" }
	];

	private IRenderedComponent<PDStudio> RenderDocuments(
		PDStudioOptions options,
		Action<ComponentParameterCollectionBuilder<PDStudio>> more)
		=> RenderStudio(options, p =>
		{
			p.Add(x => x.Documents, _queries).Add(x => x.ChosenDocumentKey, "q");
			more(p);
		});

	private IRenderedComponent<PDStudio> RenderDocuments() => RenderDocuments(new PDStudioOptions(), _ => { });

	private static PDToolbarButton PlayButtonComponent(IRenderedComponent<PDStudio> studio)
		=> studio.FindComponents<PDToolbarButton>().Single(b => b.Instance.Key == "play").Instance;

	private static void Choose(IRenderedComponent<PDStudio> studio, string key)
		=> studio.Render(p => p.Add(x => x.ChosenDocumentKey, key));

	private static AngleSharp.Dom.IElement? DotOf(IRenderedComponent<PDStudio> studio, string key)
		=> studio.Find($".pd-studio-doc-tab[data-key='{key}']").QuerySelector(".pd-studio-doc-tab-dot");

	// Starts a run of the shown document that lasts until the returned source is set
	private TaskCompletionSource StartHeldRun(IRenderedComponent<PDStudio> studio)
	{
		var hold = new TaskCompletionSource();
		_service.Hold = hold;
		_ = PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().NotBeNull());
		return hold;
	}

	/// <summary>A run's results and messages stay with its document while another is chosen, and show again with it.</summary>
	[Fact]
	public void A_run_keeps_its_results_and_messages_with_its_document_when_another_is_chosen()
	{
		var studio = RenderDocuments();
		var hold = StartHeldRun(studio);

		Choose(studio, "o");
		_service.Raise(new StudioExecutionEventArgs { EventType = StudioExecutionEventType.UpdateOutput, Output = "<p>Query rows</p>" });
		_service.Raise(new StudioExecutionEventArgs { EventType = StudioExecutionEventType.Log, LogLevel = LogLevel.Warning, Status = "Query says hello" });
		hold.SetResult();

		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
		studio.FindAll("iframe.pd-studio-results-iframe").Should().BeEmpty();
		LogMessages(studio).Should().BeEmpty();

		Choose(studio, "q");

		studio.Find("iframe.pd-studio-results-iframe").GetAttribute("srcdoc").Should().Contain("<p>Done</p>");
		LogMessages(studio).Should().Contain("Query says hello").And.Contain("Code execution completed successfully");
	}

	/// <summary>ResultSet and Messages are the shown document's.</summary>
	[Fact]
	public async Task ResultSet_and_Messages_are_the_shown_documents()
	{
		_service.ResultSet = new PDStudioResultSet { Columns = [new PDStudioResultColumn("n", "integer")], Rows = [[1]] };
		var studio = RenderDocuments();

		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => studio.Instance.ResultSet.Should().NotBeNull());
		studio.Instance.Messages.Should().NotBeEmpty();

		Choose(studio, "o");

		studio.Instance.ResultSet.Should().BeNull();
		studio.Instance.Messages.Should().BeEmpty();
	}

	/// <summary>While a document runs, Execute is Cancel on another too, naming the run it stops, while Execute's menu is
	/// greyed there, naming the one running.</summary>
	[Fact]
	public void While_a_document_runs_Execute_is_Cancel_on_another_naming_it_and_its_menu_is_greyed()
	{
		var studio = RenderDocuments(new PDStudioOptions(), p => p.Add(x => x.ExecuteMenuItems, [new MenuItem { Key = "explain", Text = "Explain" }]));
		var hold = StartHeldRun(studio);

		PlayButton(studio).TextContent.Should().Contain("Cancel");
		PlayButtonComponent(studio).ToolTip.Should().Be(CancelWithShortcut);

		Choose(studio, "o");

		var play = PlayButtonComponent(studio);
		play.IsEnabled.Should().BeTrue();
		play.ToolTip.Should().Be("Stop Query.sql", "Ctrl+Enter here stops nothing, so no shortcut is offered");
		PlayButton(studio).TextContent.Should().Contain("Cancel");
		PlayButton(studio).ClassList.Should().Contain("btn-danger");
		var menu = studio.FindComponents<PDToolbarDropdown>().Single(d => d.Instance.Key == "execute-menu").Instance;
		menu.IsEnabled.Should().BeFalse();
		menu.ToolTip.Should().Be("Query.sql is running");

		Choose(studio, "q");

		PlayButton(studio).TextContent.Should().Contain("Cancel");
		PlayButtonComponent(studio).IsEnabled.Should().BeTrue();
		PlayButtonComponent(studio).ToolTip.Should().Be(CancelWithShortcut);
		hold.SetResult();
	}

	/// <summary>Ctrl+Enter on another document neither starts a run nor stops the one running.</summary>
	[Fact]
	public void CtrlEnter_on_another_document_starts_and_stops_nothing()
	{
		var studio = RenderDocuments();
		var hold = StartHeldRun(studio);
		Choose(studio, "o");

		Services.GetRequiredService<IGlobalEventService>().KeyDown(new KeyboardInfo { Key = "Enter", Code = "Enter", CtrlKey = true });
		hold.SetResult();

		// Had it stopped the run, the dot would be the grey of a stopped run
		studio.WaitForAssertion(() => DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-success"));
		_service.Calls.Should().ContainSingle().Which.Code.Should().Be("SELECT 1");
	}

	/// <summary>The busy overlay covers only the running document.</summary>
	[Fact]
	public void The_overlay_covers_only_the_running_document()
	{
		var studio = RenderDocuments(new PDStudioOptions { IsEditingEnabledDuringExecution = false }, _ => { });
		var hold = StartHeldRun(studio);

		studio.FindAll(".pd-studio-editor-overlay").Should().ContainSingle();

		Choose(studio, "o");

		studio.FindAll(".pd-studio-editor-overlay").Should().BeEmpty();
		hold.SetResult();
	}

	/// <summary>The status bar follows the run, naming its document while another shows; clicking it then asks for the
	/// running document.</summary>
	[Fact]
	public void The_status_bar_follows_the_run_and_clicking_it_chooses_the_running_document()
	{
		var chosen = new List<string>();
		var studio = RenderDocuments(new PDStudioOptions(), p => p.Add(x => x.ChosenDocumentKeyChanged, key => chosen.Add(key)));
		var hold = StartHeldRun(studio);

		studio.Find(".pd-studio-results-status").HasAttribute("role").Should().BeFalse("the running document shows");

		Choose(studio, "o");

		Status(studio).Should().StartWith("Query.sql: ");
		studio.FindAll(".pd-studio-results-status .spinner-border").Should().ContainSingle();
		var status = studio.Find(".pd-studio-results-status");
		status.GetAttribute("role").Should().Be("button");
		status.GetAttribute("title").Should().Be("Go to Query.sql");
		status.Click();
		chosen.Should().Equal("q");

		hold.SetResult();
		studio.WaitForAssertion(() => Status(studio).Should().Be("Ready"));
		studio.Find(".pd-studio-results-status").HasAttribute("role").Should().BeFalse();
	}

	/// <summary>With ShowRunningOnArrowsAndList, the arrow hiding the running document's tab pulses and names it, as the
	/// studio gives its strip the run, until the run ends.</summary>
	[Fact]
	public async Task The_arrow_hiding_the_running_documents_tab_names_it_until_the_run_ends()
	{
		var studio = RenderDocuments(new PDStudioOptions { ShowRunningOnArrowsAndList = true }, _ => { });
		var hold = StartHeldRun(studio);
		Choose(studio, "o");
		var strip = studio.FindComponent<PDStudioDocumentTabs>();

		await strip.InvokeAsync(() => strip.Instance.OnOverflowChanged(["q"], []));

		var arrow = studio.FindAll(".pd-studio-doc-tabs-arrow")[0];
		arrow.ClassList.Should().Contain("pd-studio-doc-tabs-arrow-running");
		arrow.GetAttribute("title").Should().Be("Earlier tabs. Running: Query.sql");

		hold.SetResult();

		studio.WaitForAssertion(() => studio.FindAll(".pd-studio-doc-tabs-arrow")[0].ClassList.Should().NotContain("pd-studio-doc-tabs-arrow-running"));
		studio.FindAll(".pd-studio-doc-tabs-arrow")[0].GetAttribute("title").Should().Be("Earlier tabs");
	}

	/// <summary>An ended run leaves a dot on its document's tab: green succeeded, red failed, grey stopped.</summary>
	[Theory]
	[InlineData("succeeded", "pd-studio-doc-tab-dot-success", "Last run succeeded")]
	[InlineData("failed", "pd-studio-doc-tab-dot-error", "Last run failed")]
	[InlineData("stopped", null, "Last run stopped")]
	public async Task An_ended_run_leaves_its_result_dot(string ending, string? kindCssClass, string toolTip)
	{
		var studio = RenderDocuments();
		if (ending == "failed")
		{
			_service.Failure = new InvalidOperationException("boom");
		}

		if (ending == "stopped")
		{
			var hold = StartHeldRun(studio);
			await PlayButton(studio).ClickAsync(new MouseEventArgs());
			hold.TrySetResult();
		}
		else
		{
			await PlayButton(studio).ClickAsync(new MouseEventArgs());
		}

		studio.WaitForAssertion(() => DotOf(studio, "q").Should().NotBeNull());
		var dot = DotOf(studio, "q")!;
		dot.GetAttribute("title").Should().Be(toolTip);
		string[] kindCssClasses = kindCssClass is null ? [] : [kindCssClass];
		dot.ClassList.Where(c => c.StartsWith("pd-studio-doc-tab-dot-", StringComparison.Ordinal)).Should().Equal(kindCssClasses);
		DotOf(studio, "o").Should().BeNull();
	}

	/// <summary>A run the service reports as failed stays failed when the service's call then returns normally.</summary>
	[Fact]
	public void A_run_reported_as_failed_stays_failed_when_its_call_returns()
	{
		var studio = RenderDocuments();
		var hold = StartHeldRun(studio);

		_service.Raise(new StudioExecutionEventArgs { EventType = StudioExecutionEventType.Error, Status = "boom" });
		hold.SetResult();

		studio.WaitForAssertion(() => DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-error"));
	}

	/// <summary>A run is in its document's own language, else the studio's.</summary>
	[Fact]
	public async Task A_run_is_in_its_documents_language()
	{
		var studio = RenderStudio(new PDStudioOptions { Language = "html" }, p => p
			.Add(x => x.Documents, [_queries[0] with { Language = "sql" }, _queries[1]])
			.Add(x => x.ChosenDocumentKey, "q"));

		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		Choose(studio, "o");
		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		_service.Calls.Select(call => call.Language).Should().Equal("sql", "html");
	}

	/// <summary>A result dot turns hollow once its document changes, and says so; another document changing leaves it.</summary>
	[Fact]
	public async Task The_result_dot_turns_hollow_when_its_document_is_edited()
	{
		var studio = RenderDocuments();
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => DotOf(studio, "q").Should().NotBeNull());

		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("o", "SELECT 22"));

		DotOf(studio, "q")!.ClassList.Should().NotContain("pd-studio-doc-tab-dot-hollow");

		await studio.InvokeAsync(() => studio.Instance.SetDocumentCodeAsync("q", "SELECT 11"));

		var dot = DotOf(studio, "q")!;
		dot.ClassList.Should().Contain("pd-studio-doc-tab-dot-hollow").And.Contain("pd-studio-doc-tab-dot-success");
		dot.GetAttribute("title").Should().Be("Last run succeeded, before your latest changes");

		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		studio.WaitForAssertion(() => DotOf(studio, "q")!.ClassList.Should().NotContain("pd-studio-doc-tab-dot-hollow"));
	}

	/// <summary>A document's own badge replaces its result dot.</summary>
	[Fact]
	public async Task A_host_badge_replaces_the_result_dot()
	{
		var badge = new PDStudioTabBadge { Kind = PDStudioTabBadgeKind.Warning, ToolTip = "2 warnings" };
		var studio = RenderStudio(new PDStudioOptions(), p => p
			.Add(x => x.Documents, [_queries[0] with { Badge = badge }, _queries[1]])
			.Add(x => x.ChosenDocumentKey, "q"));

		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => _service.Calls.Should().ContainSingle());

		var dot = DotOf(studio, "q")!;
		dot.ClassList.Should().Contain("pd-studio-doc-tab-dot-warning").And.NotContain("pd-studio-doc-tab-dot-success");
		dot.GetAttribute("title").Should().Be("2 warnings");
	}

	/// <summary>A document removed while it runs lets the run go on and end; its output goes with it.</summary>
	[Fact]
	public void Removing_the_running_document_lets_the_run_end_and_drops_its_output()
	{
		var studio = RenderDocuments();
		var hold = StartHeldRun(studio);

		studio.Render(p => p.Add(x => x.Documents, [_queries[1]]));

		studio.Instance.ExecutingDocumentKey.Should().Be("q");
		PlayButton(studio).TextContent.Should().Contain("Cancel", "with its document closed, any document can stop the run");
		Status(studio).Should().StartWith("Query.sql: ");
		studio.Find(".pd-studio-results-status").HasAttribute("role").Should().BeFalse("there is no document to go to");

		hold.SetResult();
		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
		studio.Render(p => p.Add(x => x.Documents, _queries));

		DotOf(studio, "q").Should().BeNull();
		studio.Instance.Messages.Should().BeEmpty();
		studio.FindAll("iframe.pd-studio-results-iframe").Should().BeEmpty();
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// The timed running message beside the rest of the studio: other documents, a host's own tab, the editor's cover, the
/// Messages count, New, runs its service starts itself, and its disposal.
/// </summary>
public partial class PDStudioTests
{
	/// <summary>A host's own tab keeps the Results tab's time by asking the studio, which draws it again at each change.</summary>
	[Fact]
	public async Task A_hosts_own_tab_keeps_the_same_time()
	{
		PDStudio? instance = null;
		string OwnText() => instance switch
		{
			{ IsRunningMessageShown: true } => "Running",
			{ ResultSet: { } results } => $"Row {results.Rows[0][0]}",
			_ => "Nothing yet"
		};
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p
			.Add(x => x.OutputTabs, [new PDStudioOutputTab("own", "Own", b => b.AddMarkupContent(0, $"<p class=\"own\">{OwnText()}</p>"))]));
		instance = studio.Instance;
		string Own() => studio.Find(".own").TextContent;

		var hold = StartHeldRun(studio);
		Own().Should().Be("Row 1");

		await PassAsync(studio, 300);
		studio.WaitForAssertion(() => Own().Should().Be("Running"));

		EndHeldRun(studio, hold);
		Own().Should().Be("Running");

		await PassAsync(studio, 500);
		studio.WaitForAssertion(() => Own().Should().Be("Row 2"));
	}

	/// <summary>A host told that the run has ended can read its results then, though the message still shows.</summary>
	[Fact]
	public async Task A_host_told_of_the_runs_end_can_read_its_results_while_the_message_still_shows()
	{
		PDStudio? instance = null;
		var read = new List<PDStudioResultSet?>();
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p
			.Add(x => x.OnExecutionStateChanged, isExecuting => read.Add(isExecuting ? null : instance?.ResultSet)));
		instance = studio.Instance;
		read.Clear();
		var hold = await StartRunUntilItsMessageShowsAsync(studio);

		EndHeldRun(studio, hold);

		studio.Instance.IsRunningMessageShown.Should().BeTrue();
		read.Should().Equal(null, _secondRows);
	}

	/// <summary>On another document the status bar names the run once its message shows, and the document itself, which is
	/// not running, shows none.</summary>
	[Fact]
	public async Task Another_documents_status_bar_names_the_run_once_its_message_shows()
	{
		var reported = new List<bool>();
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p.Add(x => x.RunningMessageShownChanged, isShown => reported.Add(isShown)));
		var hold = StartHeldRun(studio);
		Choose(studio, "o");

		Status(studio).Should().Be("Ready");
		studio.Find(".pd-studio-results-status").HasAttribute("role").Should().BeFalse();

		await PassAsync(studio, 300);

		studio.WaitForAssertion(() => Status(studio).Should().Be("Query.sql: Starting execution..."));
		studio.Instance.IsRunningMessageShown.Should().BeFalse("the document shown is not the one running");
		Choose(studio, "q");
		studio.Instance.IsRunningMessageShown.Should().BeTrue();
		Choose(studio, "o");
		reported.Should().Equal(true, false);

		EndHeldRun(studio, hold);
		Status(studio).Should().StartWith("Query.sql: ");
		await PassAsync(studio, 500);

		studio.WaitForAssertion(() => Status(studio).Should().Be("Ready"));
	}

	/// <summary>Running a document again while its last run's message stays goes on showing it, with no gap.</summary>
	[Fact]
	public async Task Running_again_while_the_message_stays_goes_on_showing_it()
	{
		var reported = new List<bool>();
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p.Add(x => x.RunningMessageShownChanged, isShown => reported.Add(isShown)));
		EndHeldRun(studio, await StartRunUntilItsMessageShowsAsync(studio));
		var drawn = RecordMarkup(studio);

		var hold = StartHeldRun(studio);
		await PassAsync(studio, 500);
		studio.Instance.IsRunningMessageShown.Should().BeTrue();
		reported.Should().Equal(true);
		drawn.Should().OnlyContain(markup => markup.Contains(SpinnerMarkup) && !markup.Contains(RowsMarkup));

		EndHeldRun(studio, hold);
		Numbers(studio).Should().Equal("2");
	}

	/// <summary>A run that starts just as the last one's message was about to go keeps it, though the wait has ended.</summary>
	[Fact]
	public async Task Running_again_just_as_the_message_was_going_keeps_it()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		EndHeldRun(studio, await StartRunUntilItsMessageShowsAsync(studio));
		var hold = new TaskCompletionSource();
		_service.Hold = hold;

		await studio.InvokeAsync(() =>
		{
			// On a thread of its own, as a timer is, so that hiding the message is queued behind the click
			var timer = new Thread(() => _runClock.Advance(TimeSpan.FromMilliseconds(500)));
			timer.Start();
			timer.Join();
			_ = PlayButton(studio).ClickAsync(new MouseEventArgs());
		});
		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().Be("q"));
		await PassAsync(studio, 0);

		studio.Instance.IsRunningMessageShown.Should().BeTrue();
		Numbers(studio).Should().BeEmpty();
		hold.SetResult();
	}

	/// <summary>Running another document while the last one's message stays shows the last one's results, and gives the new
	/// run a delay of its own.</summary>
	[Fact]
	public async Task Running_another_document_ends_the_last_ones_message()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		EndHeldRun(studio, await StartRunUntilItsMessageShowsAsync(studio));
		Choose(studio, "o");

		var hold = StartHeldRun(studio);

		studio.Instance.IsRunningMessageShown.Should().BeFalse();
		Status(studio).Should().Be("Ready");
		Choose(studio, "q");
		Numbers(studio).Should().Equal("2");
		Status(studio).Should().Be("Complete");

		await PassAsync(studio, 300);
		studio.WaitForAssertion(() => Status(studio).Should().Be("Other.sql: Starting execution..."));
		hold.SetResult();
	}

	/// <summary>With editing off while code runs, the editor is covered from the start, but nothing is seen of the cover
	/// until the message shows.</summary>
	[Fact]
	public async Task The_editors_cover_is_not_seen_until_the_message_shows()
	{
		const string cover = ".pd-studio-editor-overlay";
		var options = TimedOptions();
		options.IsEditingEnabledDuringExecution = false;
		var studio = await RenderAfterARunAsync(options);

		var hold = StartHeldRun(studio);
		studio.Find(cover).ClassList.Should().Contain("pd-studio-editor-overlay-clear");
		studio.Find(cover).Children.Should().BeEmpty();

		await PassAsync(studio, 300);
		studio.WaitForAssertion(() => studio.FindAll($"{cover} .spinner-border").Should().ContainSingle());
		studio.Find(cover).ClassList.Should().NotContain("pd-studio-editor-overlay-clear");

		EndHeldRun(studio, hold);
		studio.FindAll($"{cover} .spinner-border").Should().ContainSingle();

		await PassAsync(studio, 500);
		studio.WaitForAssertion(() => studio.FindAll(cover).Should().BeEmpty());
	}

	/// <summary>The Messages tab's count of problems stays the last run's until the message shows.</summary>
	[Fact]
	public async Task The_count_of_problems_stays_until_the_message_shows()
	{
		var options = TimedOptions();
		options.MessagesBadgeCountsProblemsOnly = true;
		var studio = await RenderAfterARunAsync(options);
		await LogAsync(studio, LogLevel.Warning, "No LIMIT given");

		var hold = StartHeldRun(studio);
		MessagesCountOf(studio)!.TextContent.Should().Be("1 warning");

		await PassAsync(studio, 300);
		studio.WaitForAssertion(() => MessagesCountOf(studio).Should().BeNull());
		hold.SetResult();
	}

	/// <summary>New within the delay clears the last results at once, rather than when the message shows.</summary>
	[Fact]
	public async Task New_within_the_delay_clears_the_last_results()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		var hold = StartHeldRun(studio);

		await studio.InvokeAsync(studio.Instance.NewAsync);
		studio.Render();

		Numbers(studio).Should().BeEmpty();
		studio.Instance.IsRunningMessageShown.Should().BeFalse();
		hold.SetResult();
	}

	/// <summary>The dot does not go out while the host handles a quick run's end, before the run is over.</summary>
	[Fact]
	public async Task A_quick_runs_dot_stays_while_the_host_handles_its_end()
	{
		var handled = Task.CompletedTask;
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p.Add(x => x.OnCodeExecuted, _ => handled));
		var handling = new TaskCompletionSource();
		handled = handling.Task;
		var hold = StartHeldRun(studio);

		hold.SetResult();
		studio.WaitForAssertion(() => studio.Instance.ResultSet.Should().BeSameAs(_secondRows));
		studio.Render();

		studio.Instance.ExecutingDocumentKey.Should().Be("q", "the host has yet to finish");
		Numbers(studio).Should().Equal("2");
		DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-success");
		handling.SetResult();
	}

	/// <summary>A run the service starts itself keeps the same times, ending on the service's event.</summary>
	[Fact]
	public async Task A_run_the_service_starts_keeps_the_same_times()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());

		await RaiseAsync(studio, StudioExecutionEventType.Started, "Nightly run");
		await PassAsync(studio, 299);
		Numbers(studio).Should().Equal("1");
		Status(studio).Should().Be("Complete");

		await PassAsync(studio, 1);
		studio.WaitForAssertion(() => Status(studio).Should().Be("Nightly run"));

		await RaiseAsync(studio, StudioExecutionEventType.Error, "boom");
		await PassAsync(studio, 499);
		Status(studio).Should().Be("Nightly run");

		await PassAsync(studio, 1);
		studio.WaitForAssertion(() => Status(studio).Should().Be("Error: boom"));
	}

	/// <summary>A service given while it runs shows its message at once, which stays for the minimum time though the studio
	/// is then given another.</summary>
	[Fact]
	public async Task A_service_given_while_it_runs_shows_its_message_at_once()
	{
		var studio = Render<PDStudio>(p => p.Add(x => x.Options, TimedOptions()));
		studio.Instance.Clock = _runClock;
		_service.IsExecuting = true;
		_service.CurrentStatus = StudioExecutionStatus.Processing;

		studio.Render(p => p.Add(x => x.StudioService, _service));

		studio.Instance.IsRunningMessageShown.Should().BeTrue();
		Status(studio).Should().Be("Processing...");

		studio.Render(p => p.Add(x => x.StudioService, new FakeStudioService()));
		await PassAsync(studio, 499);
		studio.Instance.IsRunningMessageShown.Should().BeTrue();

		await PassAsync(studio, 1);
		WaitForRunningMessage(studio, false);
		HasStatusSpinner(studio).Should().BeFalse();
	}

	/// <summary>ResultsRunningText says that the code is running, in the results' own space, only while the message shows.</summary>
	[Fact]
	public async Task The_running_text_shows_with_the_message()
	{
		new PDStudioOptions().ResultsRunningText.Should().BeNull();
		var options = TimedOptions();
		options.ResultsRunningText = "Running the query";
		_service.ResultSet = _firstRows;
		var studio = RenderDocuments(options, _ => { });
		studio.Instance.Clock = _runClock;
		string Placeholder() => studio.Find(".pd-studio-results-placeholder").TextContent.Trim();

		var hold = StartHeldRun(studio);
		Placeholder().Should().Be(options.ResultsPlaceholderText);

		await PassAsync(studio, 300);
		studio.WaitForAssertion(() => Placeholder().Should().Be("Running the query"));
		Choose(studio, "o");
		Placeholder().Should().Be(options.ResultsPlaceholderText, "this document is not the one running");
		hold.SetResult();
	}

	/// <summary>A studio disposed within the delay, or while its message stays, leaves no wait behind.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Disposing_the_studio_leaves_no_wait_behind(bool isMessageShown)
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		if (isMessageShown)
		{
			EndHeldRun(studio, await StartRunUntilItsMessageShowsAsync(studio));
		}
		else
		{
			StartHeldRun(studio);
		}

		_runClock.WaitingCount.Should().Be(1);

		await DisposeComponentsAsync();

		_runClock.WaitingCount.Should().Be(0);
	}
}

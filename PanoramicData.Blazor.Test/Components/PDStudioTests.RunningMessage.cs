using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// RunningMessageDelayMs and RunningMessageMinimumMs: a quick run goes straight from the last results to its own, and a
/// running message that does show stays long enough to read, however the run ends.
/// </summary>
public partial class PDStudioTests
{
	private const string RowsMarkup = "pd-studio-grid-number";

	private const string SpinnerMarkup = "spinner-border";

	private static readonly PDStudioResultSet _firstRows = OneRow(1);

	private static readonly PDStudioResultSet _secondRows = OneRow(2);

	private readonly RunClock _runClock = new();

	private static PDStudioResultSet OneRow(int value)
		=> new() { Columns = [new PDStudioResultColumn("n", "integer")], Rows = [[value]] };

	private static PDStudioOptions TimedOptions() => new() { RunningMessageDelayMs = 300, RunningMessageMinimumMs = 500 };

	private static List<string> Numbers(IRenderedComponent<PDStudio> studio)
		=> [.. studio.FindAll("td.pd-studio-grid-number").Select(cell => cell.TextContent)];

	private static bool HasStatusSpinner(IRenderedComponent<PDStudio> studio)
		=> studio.FindAll(".pd-studio-results-status .spinner-border").Count > 0;

	// Every state drawn from now on, so that one shown only for a moment is not missed
	private static List<string> RecordMarkup(IRenderedComponent<PDStudio> studio)
	{
		var drawn = new List<string>();
		studio.OnMarkupUpdated += (_, _) => drawn.Add(studio.Markup);
		return drawn;
	}

	// A studio with two documents and the test's clock, the first document having run once and returned 1; its next run
	// returns 2
	private async Task<IRenderedComponent<PDStudio>> RenderAfterARunAsync(
		PDStudioOptions options,
		Action<ComponentParameterCollectionBuilder<PDStudio>> more)
	{
		_service.ResultSet = _firstRows;
		var studio = RenderDocuments(options, more);
		studio.Instance.Clock = _runClock;
		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		// A minimum without a delay keeps this run's message too
		await PassAsync(studio, 500);
		studio.WaitForAssertion(() => Numbers(studio).Should().Equal("1"));
		_service.ResultSet = _secondRows;
		return studio;
	}

	private Task<IRenderedComponent<PDStudio>> RenderAfterARunAsync(PDStudioOptions options)
		=> RenderAfterARunAsync(options, _ => { });

	private Task PassAsync(IRenderedComponent<PDStudio> studio, int milliseconds)
		=> studio.InvokeAsync(() => _runClock.Advance(TimeSpan.FromMilliseconds(milliseconds)));

	// Lets the run end, and waits until the studio has seen it
	private static void EndHeldRun(IRenderedComponent<PDStudio> studio, TaskCompletionSource hold)
	{
		hold.SetResult();
		WaitForRunEnd(studio);
	}

	private static void WaitForRunEnd(IRenderedComponent<PDStudio> studio)
		=> studio.WaitForAssertion(() => PlayButton(studio).TextContent.Should().Contain("Execute"));

	private static void WaitForRunningMessage(IRenderedComponent<PDStudio> studio, bool isShown)
		=> studio.WaitForAssertion(() => studio.Instance.IsRunningMessageShown.Should().Be(isShown));

	private async Task<TaskCompletionSource> StartRunUntilItsMessageShowsAsync(IRenderedComponent<PDStudio> studio)
	{
		var hold = StartHeldRun(studio);
		await PassAsync(studio, 300);
		WaitForRunningMessage(studio, true);
		return hold;
	}

	/// <summary>By default, and with times below zero, the message shows as the run starts and goes as it ends.</summary>
	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public async Task Untimed_the_message_shows_exactly_while_the_code_runs(int milliseconds)
	{
		new PDStudioOptions().Should().BeEquivalentTo(new { RunningMessageDelayMs = 0, RunningMessageMinimumMs = 0 });
		var studio = await RenderAfterARunAsync(new() { RunningMessageDelayMs = milliseconds, RunningMessageMinimumMs = milliseconds });

		var hold = StartHeldRun(studio);

		studio.WaitForAssertion(() => Numbers(studio).Should().BeEmpty());
		studio.Instance.IsRunningMessageShown.Should().BeTrue();
		studio.Instance.ResultSet.Should().BeNull();
		HasStatusSpinner(studio).Should().BeTrue();

		EndHeldRun(studio, hold);

		Numbers(studio).Should().Equal("2");
		studio.Instance.IsRunningMessageShown.Should().BeFalse();
		HasStatusSpinner(studio).Should().BeFalse();
		_runClock.WaitingCount.Should().Be(0);
	}

	/// <summary>A run that ends within the delay replaces the last rows with its own, with nothing drawn between them.</summary>
	[Fact]
	public async Task A_quick_run_goes_straight_from_the_last_rows_to_its_own()
	{
		var reported = new List<bool>();
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p.Add(x => x.RunningMessageShownChanged, isShown => reported.Add(isShown)));
		var drawn = RecordMarkup(studio);

		var hold = StartHeldRun(studio);
		await PassAsync(studio, 299);

		PlayButton(studio).TextContent.Should().Contain("Cancel", "a run can be stopped from its start");
		Numbers(studio).Should().Equal("1");
		Status(studio).Should().Be("Complete");
		studio.Instance.IsRunningMessageShown.Should().BeFalse();
		studio.Instance.ResultSet.Should().BeSameAs(_firstRows, "a host's own tab goes on showing what the Results tab does");

		EndHeldRun(studio, hold);

		Numbers(studio).Should().Equal("2");
		studio.Instance.ResultSet.Should().BeSameAs(_secondRows);
		reported.Should().BeEmpty();
		drawn.Should().NotBeEmpty();
		drawn.Should().OnlyContain(markup => markup.Contains(RowsMarkup) && !markup.Contains(SpinnerMarkup));
		drawn.Should().OnlyContain(markup => markup.Contains("pd-studio-doc-tab-dot-success") && !markup.Contains("pd-studio-doc-tab-dot-running"));
	}

	/// <summary>A quick run that returns HTML keeps the last page until its own replaces it.</summary>
	[Fact]
	public async Task A_quick_HTML_run_keeps_the_last_page_until_its_own_arrives()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		_service.ResultSet = null;
		_service.Result = "<p>One</p>";
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => studio.Find("iframe").GetAttribute("srcdoc").Should().Contain("<p>One</p>"));
		_service.Result = "<p>Two</p>";
		var drawn = RecordMarkup(studio);

		var hold = StartHeldRun(studio);
		await RaiseAsync(studio, StudioExecutionEventType.UpdateOutput, output: "<p>Half of Two</p>");
		studio.Find("iframe").GetAttribute("srcdoc").Should().Contain("<p>One</p>");
		EndHeldRun(studio, hold);

		studio.Find("iframe").GetAttribute("srcdoc").Should().Contain("<p>Two</p>");
		drawn.Should().OnlyContain(markup => markup.Contains("<iframe") && !markup.Contains("Half of Two"));
	}

	/// <summary>An HTML run whose message shows keeps its page back for the minimum time, as rows are.</summary>
	[Fact]
	public async Task An_HTML_runs_page_waits_for_its_message_to_go()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		_service.ResultSet = null;
		var hold = await StartRunUntilItsMessageShowsAsync(studio);
		var drawn = RecordMarkup(studio);

		EndHeldRun(studio, hold);
		await PassAsync(studio, 499);

		ExpectRunningMessage(studio);
		drawn.Should().NotContain(markup => markup.Contains("<iframe"));

		await PassAsync(studio, 1);

		studio.WaitForAssertion(() => studio.Find("iframe").GetAttribute("srcdoc").Should().Contain("<p>Done</p>"));
		HasStatusSpinner(studio).Should().BeFalse();
	}

	/// <summary>Output a run sends as it goes shows once its message does.</summary>
	[Fact]
	public async Task Output_sent_while_the_code_runs_shows_with_the_message()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		var hold = StartHeldRun(studio);
		await RaiseAsync(studio, StudioExecutionEventType.UpdateOutput, "Halfway", "<p>Half</p>");
		Numbers(studio).Should().Equal("1");

		await PassAsync(studio, 300);

		studio.WaitForAssertion(() => studio.Find("iframe").GetAttribute("srcdoc").Should().Contain("<p>Half</p>"));
		Status(studio).Should().Be("Halfway");
		hold.SetResult();
	}

	/// <summary>A run still going after the delay shows its message, which then stays for its minimum time though the run
	/// ends sooner.</summary>
	[Fact]
	public async Task A_message_that_shows_stays_for_its_minimum_time()
	{
		var reported = new List<bool>();
		var studio = await RenderAfterARunAsync(TimedOptions(), p => p.Add(x => x.RunningMessageShownChanged, isShown => reported.Add(isShown)));

		var hold = await StartRunUntilItsMessageShowsAsync(studio);

		ExpectRunningMessage(studio);

		await PassAsync(studio, 100);
		EndHeldRun(studio, hold);
		await PassAsync(studio, 399);

		ExpectRunningMessage(studio);

		await PassAsync(studio, 1);

		studio.WaitForAssertion(() => Numbers(studio).Should().Equal("2"));
		Status(studio).Should().Be("Complete");
		HasStatusSpinner(studio).Should().BeFalse();
		DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-success");
		reported.Should().Equal(true, false);
	}

	private static void ExpectRunningMessage(IRenderedComponent<PDStudio> studio)
	{
		Numbers(studio).Should().BeEmpty();
		Status(studio).Should().Be("Starting execution...");
		HasStatusSpinner(studio).Should().BeTrue();
		DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-running");
	}

	/// <summary>A run that ends once its message has shown for the minimum time shows its results at once.</summary>
	[Fact]
	public async Task A_long_run_shows_its_results_as_soon_as_they_arrive()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		var hold = await StartRunUntilItsMessageShowsAsync(studio);
		await PassAsync(studio, 500);

		EndHeldRun(studio, hold);

		Numbers(studio).Should().Equal("2");
		studio.Instance.IsRunningMessageShown.Should().BeFalse();
	}

	/// <summary>A delay without a minimum lets the results replace the message as they arrive.</summary>
	[Fact]
	public async Task A_delay_alone_holds_no_results_back()
	{
		var studio = await RenderAfterARunAsync(new() { RunningMessageDelayMs = 300 });
		var hold = await StartRunUntilItsMessageShowsAsync(studio);

		EndHeldRun(studio, hold);

		Numbers(studio).Should().Equal("2");
		studio.Instance.IsRunningMessageShown.Should().BeFalse();
	}

	/// <summary>A minimum without a delay shows the message as the run starts, and keeps it.</summary>
	[Fact]
	public async Task A_minimum_alone_shows_the_message_at_once_and_keeps_it()
	{
		var studio = await RenderAfterARunAsync(new() { RunningMessageMinimumMs = 500 });

		var hold = StartHeldRun(studio);
		WaitForRunningMessage(studio, true);
		EndHeldRun(studio, hold);
		await PassAsync(studio, 499);

		Numbers(studio).Should().BeEmpty();
		studio.Instance.IsRunningMessageShown.Should().BeTrue();

		await PassAsync(studio, 1);

		studio.WaitForAssertion(() => Numbers(studio).Should().Equal("2"));
		studio.Instance.IsRunningMessageShown.Should().BeFalse();
	}

	/// <summary>Cancel works within the delay, and shows no running message.</summary>
	[Fact]
	public async Task Cancelling_within_the_delay_shows_no_message()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		var drawn = RecordMarkup(studio);
		StartHeldRun(studio);
		await PassAsync(studio, 100);

		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		WaitForRunEnd(studio);
		Status(studio).Should().Be("Cancelled");
		Numbers(studio).Should().BeEmpty();
		drawn.Should().NotContain(markup => markup.Contains(SpinnerMarkup));
	}

	/// <summary>Cancelling once the message shows says so, and that stays for the minimum time too.</summary>
	[Fact]
	public async Task Cancelling_once_the_message_shows_keeps_it_for_its_minimum_time()
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		await StartRunUntilItsMessageShowsAsync(studio);

		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		WaitForRunEnd(studio);
		Status(studio).Should().Be("Cancelling...");
		HasStatusSpinner(studio).Should().BeTrue();

		await PassAsync(studio, 500);

		studio.WaitForAssertion(() => Status(studio).Should().Be("Cancelled"));
		HasStatusSpinner(studio).Should().BeFalse();
	}

	/// <summary>A run that fails says so at once within the delay, and after the minimum time once its message shows.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task A_failing_run_keeps_the_same_times(bool isMessageShown)
	{
		var studio = await RenderAfterARunAsync(TimedOptions());
		_service.Failure = new InvalidOperationException("boom");
		var hold = isMessageShown ? await StartRunUntilItsMessageShowsAsync(studio) : StartHeldRun(studio);

		EndHeldRun(studio, hold);

		if (isMessageShown)
		{
			ExpectRunningMessage(studio);
			await PassAsync(studio, 500);
		}

		studio.WaitForAssertion(() => Status(studio).Should().Be("Error: boom"));
		HasStatusSpinner(studio).Should().BeFalse();
		DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-error");
	}

	/// <summary>A clock whose time moves, and whose waits end, only when the test says so.</summary>
	private sealed class RunClock : TimeProvider
	{
		private readonly List<Wait> _waits = [];
		private TimeSpan _now;

		/// <summary>Gets how many waits have yet to end.</summary>
		public int WaitingCount => _waits.Count;

		public override long TimestampFrequency => TimeSpan.TicksPerSecond;

		public override long GetTimestamp() => _now.Ticks;

		public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
		{
			if (period != Timeout.InfiniteTimeSpan)
			{
				throw new NotSupportedException("This clock only ends waits; it does not repeat them.");
			}

			var wait = new Wait(this, () => callback(state));
			wait.Start(dueTime);
			return wait;
		}

		public void Advance(TimeSpan by)
		{
			_now += by;
			foreach (var wait in _waits.Where(w => w.DueAt <= _now).ToList())
			{
				_waits.Remove(wait);
				wait.End();
			}
		}

		private sealed class Wait(RunClock clock, Action end) : ITimer
		{
			public TimeSpan DueAt { get; private set; }

			public void End() => end();

			public void Start(TimeSpan dueTime)
			{
				clock._waits.Remove(this);
				if (dueTime != Timeout.InfiniteTimeSpan)
				{
					DueAt = clock._now + dueTime;
					clock._waits.Add(this);
				}
			}

			public bool Change(TimeSpan dueTime, TimeSpan period)
			{
				Start(dueTime);
				return period == Timeout.InfiniteTimeSpan;
			}

			public void Dispose() => clock._waits.Remove(this);

			public ValueTask DisposeAsync()
			{
				Dispose();
				return ValueTask.CompletedTask;
			}
		}
	}
}

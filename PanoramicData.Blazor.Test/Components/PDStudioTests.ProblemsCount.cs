using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.Logging;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// MessagesBadgeCountsProblemsOnly: the Messages tab's count shows only the latest run's problems, nothing while there are no
/// warnings or errors, the warnings while there are no errors, and the errors once there are any, with a tooltip saying
/// what it counts.
/// </summary>
public partial class PDStudioTests
{
	private const string ProblemsToolTip = "Warnings and errors since the last run started: ";

	private static AngleSharp.Dom.IElement? MessagesCountOf(IRenderedComponent<PDStudio> studio)
		=> studio.FindAll(".pd-studio-tab")[1].QuerySelector(".pd-studio-tab-badge");

	private IRenderedComponent<PDStudio> RenderCountingProblems() => RenderStudio(new PDStudioOptions { MessagesBadgeCountsProblemsOnly = true });

	/// <summary>By default the count is every message, in the neutral pill with no tooltip, as it always was.</summary>
	[Fact]
	public async Task TheMessagesCount_CountsEveryMessage_ByDefault()
	{
		new PDStudioOptions().MessagesBadgeCountsProblemsOnly.Should().BeFalse();
		var studio = RenderStudio();

		await LogAsync(studio, LogLevel.Information, "Connected");
		await LogAsync(studio, LogLevel.Warning, "No LIMIT given");

		var count = MessagesCountOf(studio)!;
		count.TextContent.Should().Be("2");
		count.GetAttribute("class").Should().Be("pd-studio-tab-badge");
		count.HasAttribute("title").Should().BeFalse();
	}

	/// <summary>Counting problems, there is no count while no message is a warning or an error, a clean run's line included.</summary>
	[Fact]
	public async Task CountingProblems_ShowsNoCount_WithoutWarningsOrErrors()
	{
		var studio = RenderCountingProblems();

		await LogAsync(studio, LogLevel.Information, "Connected");
		await LogAsync(studio, LogLevel.Debug, "Details");
		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => studio.Instance.Messages.Should().HaveCount(3));
		MessagesCountOf(studio).Should().BeNull();
	}

	/// <summary>Warnings with no error show "1 warning" or "N warnings" in the warning colour, the tooltip saying so.</summary>
	[Fact]
	public async Task CountingProblems_CountsWarnings_InTheWarningColour()
	{
		var studio = RenderCountingProblems();

		await LogAsync(studio, LogLevel.Information, "Connected");
		await LogAsync(studio, LogLevel.Warning, "No LIMIT given");

		var count = MessagesCountOf(studio)!;
		count.TextContent.Should().Be("1 warning");
		count.GetAttribute("class").Should().Be("pd-studio-tab-badge pd-studio-tab-badge-warning");
		count.GetAttribute("title").Should().Be(ProblemsToolTip + "1 warning");

		await LogAsync(studio, LogLevel.Warning, "Slow");
		await LogAsync(studio, LogLevel.Warning, "Slower");

		MessagesCountOf(studio)!.TextContent.Should().Be("3 warnings");
		MessagesCountOf(studio)!.GetAttribute("title").Should().Be(ProblemsToolTip + "3 warnings");
	}

	/// <summary>Once there is an error the count is the errors, critical ones included, in red; the tooltip still
	/// counts the warnings.</summary>
	[Fact]
	public async Task CountingProblems_CountsErrors_OnceThereAreAny()
	{
		var studio = RenderCountingProblems();

		await LogAsync(studio, LogLevel.Warning, "No LIMIT given");
		await LogAsync(studio, LogLevel.Warning, "Slow");
		await LogAsync(studio, LogLevel.Error, "Relation missing");

		var count = MessagesCountOf(studio)!;
		count.TextContent.Should().Be("1 error");
		count.GetAttribute("class").Should().Be("pd-studio-tab-badge pd-studio-tab-badge-error");
		count.GetAttribute("title").Should().Be(ProblemsToolTip + "1 error and 2 warnings");

		await LogAsync(studio, LogLevel.Critical, "Connection lost");

		MessagesCountOf(studio)!.TextContent.Should().Be("2 errors");
		MessagesCountOf(studio)!.GetAttribute("title").Should().Be(ProblemsToolTip + "2 errors and 2 warnings");
	}

	/// <summary>The tooltip follows the host's format, given what it counts.</summary>
	[Fact]
	public async Task CountingProblems_TheToolTip_TakesTheOptionsFormat()
	{
		new PDStudioOptions().MessagesProblemsToolTip.Should().Be(ProblemsToolTip + "{0}");
		var studio = RenderStudio(new PDStudioOptions { MessagesBadgeCountsProblemsOnly = true, MessagesProblemsToolTip = "Problems in the log: {0}" });

		await LogAsync(studio, LogLevel.Error, "Relation missing");

		MessagesCountOf(studio)!.GetAttribute("title").Should().Be("Problems in the log: 1 error");
	}

	/// <summary>Clear takes the count away with the messages.</summary>
	[Fact]
	public async Task CountingProblems_Clear_TakesTheCountAway()
	{
		var studio = RenderCountingProblems();
		await LogAsync(studio, LogLevel.Error, "Relation missing");
		MessagesCountOf(studio).Should().NotBeNull();

		studio.Find(".pd-studio-messages-clear").Click();

		MessagesCountOf(studio).Should().BeNull();
	}

	/// <summary>A run the host says ended with errors counts as one, so it never ends on a clean tab.</summary>
	[Fact]
	public async Task CountingProblems_ARunEndingOnAnErrorOutcome_CountsOneError()
	{
		var studio = RenderStudio(
			new PDStudioOptions { MessagesBadgeCountsProblemsOnly = true },
			p => p.Add(x => x.RunOutcome, () => new PDStudioRunOutcome(PDStudioTabBadgeKind.Error, "Finished with macro errors")));

		await RunAsync(studio, "RUN");

		studio.WaitForAssertion(() => MessagesCountOf(studio)!.TextContent.Should().Be("1 error"));
	}

	/// <summary>The count is the latest run's: a clean run after a failed one takes it away, as the result dot turns green,
	/// while the failed run's lines stay until Clear.</summary>
	[Fact]
	public async Task CountingProblems_ACleanRunAfterAFailedOne_TakesTheCountAway()
	{
		var studio = RenderCountingProblems();
		_service.Failure = new InvalidOperationException("boom");
		await RunAsync(studio, "1 +");
		studio.WaitForAssertion(() => MessagesCountOf(studio)!.TextContent.Should().Be("1 error"));

		_service.Failure = null;
		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal("Error executing code: boom", CompletedLine));
		MessagesCountOf(studio).Should().BeNull();
	}

	/// <summary>A run's count starts where the run starts: problems written before it are not its.</summary>
	[Fact]
	public async Task CountingProblems_ProblemsBeforeARun_AreNotCountedWithIt()
	{
		var studio = RenderCountingProblems();
		await LogAsync(studio, LogLevel.Warning, "No LIMIT given");
		MessagesCountOf(studio)!.TextContent.Should().Be("1 warning");

		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => studio.Instance.Messages.Should().HaveCount(2));
		MessagesCountOf(studio).Should().BeNull();
	}

	/// <summary>Problems written outside a run, after one has ended, count with it until the next run starts.</summary>
	[Fact]
	public async Task CountingProblems_ProblemsAfterARun_CountWithIt()
	{
		var studio = RenderCountingProblems();
		await RunAsync(studio, "1 + 1");
		studio.WaitForAssertion(() => studio.Instance.Messages.Should().ContainSingle());

		await LogAsync(studio, LogLevel.Error, "Connection lost");

		MessagesCountOf(studio)!.TextContent.Should().Be("1 error");
		MessagesCountOf(studio)!.GetAttribute("title").Should().Be(ProblemsToolTip + "1 error");
	}

	/// <summary>After Clear, problems written since are counted afresh, before any other run.</summary>
	[Fact]
	public async Task CountingProblems_AfterClear_CountsTheProblemsWrittenSince()
	{
		var studio = RenderCountingProblems();
		await LogAsync(studio, LogLevel.Information, "Connected");
		await LogAsync(studio, LogLevel.Information, "Ready");
		await RunAsync(studio, "1 + 1");
		studio.WaitForAssertion(() => studio.Instance.Messages.Should().HaveCount(3));

		studio.Find(".pd-studio-messages-clear").Click();
		await LogAsync(studio, LogLevel.Error, "Connection lost");

		MessagesCountOf(studio)!.TextContent.Should().Be("1 error");
	}

	/// <summary>Dropping the oldest messages past MaxMessages leaves the count on the latest run's own lines.</summary>
	[Fact]
	public async Task CountingProblems_DroppingTheOldestMessages_KeepsTheRunsCount()
	{
		var studio = RenderStudio(new PDStudioOptions { MessagesBadgeCountsProblemsOnly = true, MaxMessages = 2 });
		await LogAsync(studio, LogLevel.Information, "Connected");
		_service.Failure = new InvalidOperationException("boom");
		await RunAsync(studio, "1 +");
		studio.WaitForAssertion(() => MessagesCountOf(studio)!.TextContent.Should().Be("1 error"));

		await LogAsync(studio, LogLevel.Information, "Retrying");

		LogMessages(studio).Should().Equal("Error executing code: boom", "Retrying");
		MessagesCountOf(studio)!.TextContent.Should().Be("1 error");
	}

	/// <summary>With the option off the count is every message, red once any is an error, whichever run wrote it.</summary>
	[Fact]
	public async Task WithTheOptionOff_TheCount_KeepsEveryRunsMessages()
	{
		var studio = RenderStudio();
		_service.Failure = new InvalidOperationException("boom");
		await RunAsync(studio, "1 +");
		studio.WaitForAssertion(() => studio.Instance.Messages.Should().ContainSingle());

		_service.Failure = null;
		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => studio.Instance.Messages.Should().HaveCount(2));
		var count = MessagesCountOf(studio)!;
		count.TextContent.Should().Be("1 error");
		count.GetAttribute("class").Should().Be("pd-studio-tab-badge pd-studio-tab-badge-error");
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// MessagesServerLogMaxLevel: each Messages line is written to the server log as well, at its own level unless the host
/// caps that level; the Messages tab keeps each line's own level either way, and the studio's own failures keep theirs.
/// </summary>
public partial class PDStudioTests
{
	private const string MacroErrorsLine = "Finished with macro errors";

	private ListLogger<PDStudio> UseRecordingStudioLogger()
	{
		var logger = new ListLogger<PDStudio>();
		Services.AddSingleton<ILogger<PDStudio>>(logger);
		return logger;
	}

	private static List<(LogLevel Level, string Message)> Logged(ListLogger<PDStudio> logger)
		=> [.. logger.Entries.Select(entry => (entry.Level, entry.Message))];

	/// <summary>Without a cap, the default, a run's error line is written to the server log as an error, as it always was.</summary>
	[Fact]
	public async Task WithoutACap_AMessagesLine_IsLoggedAtItsOwnLevel()
	{
		new PDStudioOptions().MessagesServerLogMaxLevel.Should().BeNull();
		var logger = UseRecordingStudioLogger();
		var studio = RenderWithOutcome(() => new PDStudioRunOutcome(PDStudioTabBadgeKind.Error, MacroErrorsLine));

		await RunAsync(studio, "RUN");

		studio.WaitForAssertion(() => Logged(logger).Should().Contain((LogLevel.Error, MacroErrorsLine)));
	}

	/// <summary>Capped, a line above the cap is written at the cap, while the Messages tab, its level filter and the problems
	/// count still take the line's own level.</summary>
	[Fact]
	public async Task Capped_ALineAboveTheCap_IsLoggedAtTheCap_AndShownAtItsOwnLevel()
	{
		var logger = UseRecordingStudioLogger();
		var studio = RenderStudio(
			new PDStudioOptions { MessagesServerLogMaxLevel = LogLevel.Information, MessagesBadgeCountsProblemsOnly = true },
			p => p.Add(x => x.RunOutcome, () => new PDStudioRunOutcome(PDStudioTabBadgeKind.Error, MacroErrorsLine)));

		await RunAsync(studio, "RUN");

		studio.WaitForAssertion(() => Logged(logger).Should().Contain((LogLevel.Information, MacroErrorsLine)));
		logger.Entries.Should().NotContain(entry => entry.Level > LogLevel.Information);
		studio.Instance.Messages.Single().Level.Should().Be(LogLevel.Error);
		studio.Find(".pd-studio-message").ClassList.Should().Contain("level-error");
		MessagesCountOf(studio)!.TextContent.Should().Be("1 error");
		studio.Find(".pd-studio-messages-level").Change(LogLevel.Error.ToString());
		LogMessages(studio).Should().Equal(MacroErrorsLine);
	}

	/// <summary>Capped, a line at or below the cap keeps its own level in the server log; one above it, a warning included,
	/// takes the cap.</summary>
	[Fact]
	public async Task Capped_LinesAtOrBelowTheCap_KeepTheirOwnLevel()
	{
		var logger = UseRecordingStudioLogger();
		var studio = RenderStudio(new PDStudioOptions { MessagesServerLogMaxLevel = LogLevel.Information });

		await LogAsync(studio, LogLevel.Debug, "Details");
		await LogAsync(studio, LogLevel.Information, "Connected");
		await LogAsync(studio, LogLevel.Warning, "No LIMIT given");
		await LogAsync(studio, LogLevel.Critical, "Connection lost");

		Logged(logger).Should().Equal(
			(LogLevel.Debug, "Details"),
			(LogLevel.Information, "Connected"),
			(LogLevel.Information, "No LIMIT given"),
			(LogLevel.Information, "Connection lost"));
		studio.Instance.Messages.Select(message => message.Level).Should().Equal(LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Critical);
	}

	/// <summary>A cap leaves the studio's own failures at their levels, as they are not Messages lines.</summary>
	[Fact]
	public async Task Capped_TheStudiosOwnFailures_KeepTheirLevels()
	{
		var logger = UseRecordingStudioLogger();
		var studio = RenderStudio(
			new PDStudioOptions { MessagesServerLogMaxLevel = LogLevel.Trace },
			p => p.Add(x => x.RunOutcome, () => throw new InvalidOperationException("The host's outcome failed.")));

		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => Logged(logger).Should().Contain((LogLevel.Trace, CompletedLine)));
		Logged(logger).Should().Contain((LogLevel.Error, "PDStudio could not ask the host how its run ended"));
	}

	/// <summary>A line at None stays out of the server log, capped or not, as it always has.</summary>
	[Fact]
	public async Task Capped_ALineAtNone_StaysOutOfTheServerLog()
	{
		var logger = UseRecordingStudioLogger();
		var studio = RenderStudio(new PDStudioOptions { MessagesServerLogMaxLevel = LogLevel.Information });

		await LogAsync(studio, LogLevel.None, "Not for the log");

		studio.Instance.Messages.Should().ContainSingle();
		logger.Entries.Should().BeEmpty();
	}
}

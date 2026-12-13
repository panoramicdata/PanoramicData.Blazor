using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// RunOutcome: once a run returns, the host says what line its messages end on, in place of the studio's green
/// "completed successfully", or that they end on none; without it nothing changes.
/// </summary>
public partial class PDStudioTests
{
	private const string CompletedLine = "Code execution completed successfully";

	private IRenderedComponent<PDStudio> RenderWithOutcome(Func<PDStudioRunOutcome?>? outcome)
		=> RenderStudio(more: p => p.Add(x => x.RunOutcome, outcome));

	private static async Task RunAsync(IRenderedComponent<PDStudio> studio, string code)
	{
		await TypeAsync(studio, code);
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
	}

	/// <summary>Without a RunOutcome, a run that returns ends on the studio's own green line, as it always has.</summary>
	[Fact]
	public async Task WithoutARunOutcome_ARunEndsOnTheStudiosOwnLine()
	{
		var studio = RenderStudio();
		studio.Instance.RunOutcome.Should().BeNull();

		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal(CompletedLine));
		studio.Instance.Messages.Single().IsSuccess.Should().BeTrue();
	}

	/// <summary>A RunOutcome's text is the line the run ends on, asked once, at its kind's level and style.</summary>
	/// <param name="kind">How the host says the run went.</param>
	/// <param name="level">The line's level.</param>
	/// <param name="isSuccess">Whether the line is styled as a success.</param>
	/// <param name="cssClass">The line's level class.</param>
	[Theory]
	[InlineData(PDStudioTabBadgeKind.Success, LogLevel.Information, true, "level-success")]
	[InlineData(PDStudioTabBadgeKind.Warning, LogLevel.Warning, false, "level-warning")]
	[InlineData(PDStudioTabBadgeKind.Error, LogLevel.Error, false, "level-error")]
	[InlineData(PDStudioTabBadgeKind.Info, LogLevel.Information, false, "level-information")]
	[InlineData(PDStudioTabBadgeKind.Neutral, LogLevel.Information, false, "level-information")]
	public async Task ARunOutcome_IsTheLineTheRunEndsOn_AtItsKindsLevel(PDStudioTabBadgeKind kind, LogLevel level, bool isSuccess, string cssClass)
	{
		var asked = 0;
		var studio = RenderWithOutcome(() =>
		{
			asked++;
			return new PDStudioRunOutcome(kind, "Finished with macro errors, 12 macros");
		});

		await RunAsync(studio, "RUN");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal("Finished with macro errors, 12 macros"));
		var line = studio.Instance.Messages.Single();
		line.Level.Should().Be(level);
		line.IsSuccess.Should().Be(isSuccess);
		studio.Find(".pd-studio-message").ClassList.Should().Contain(cssClass);
		asked.Should().Be(1);
	}

	/// <summary>A RunOutcome with no text ends the run on no line at all, so the host can write its own.</summary>
	/// <param name="text">The outcome's empty text.</param>
	[Theory]
	[InlineData(null)]
	[InlineData("  ")]
	public async Task ARunOutcomeWithNoText_WritesNoLine(string? text)
	{
		var studio = RenderWithOutcome(() => new PDStudioRunOutcome(PDStudioTabBadgeKind.Error, text));

		await RunAsync(studio, "RUN");

		studio.WaitForAssertion(() => _service.Calls.Should().ContainSingle());
		studio.WaitForAssertion(() => PlayButton(studio).TextContent.Should().Contain("Execute"));
		studio.Instance.Messages.Should().BeEmpty();
	}

	/// <summary>A RunOutcome that gives no outcome leaves the run its usual line.</summary>
	[Fact]
	public async Task ANullRunOutcome_KeepsTheStudiosOwnLine()
	{
		var studio = RenderWithOutcome(() => null);

		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal(CompletedLine));
		studio.Instance.Messages.Single().IsSuccess.Should().BeTrue();
	}

	/// <summary>A run that returns a result set ends on the outcome's line too, in place of its row count.</summary>
	[Fact]
	public async Task ARunOutcome_EndsAResultSetRunToo()
	{
		_service.ResultSet = Devices();
		var studio = RenderWithOutcome(() => new PDStudioRunOutcome(PDStudioTabBadgeKind.Warning, "2 rows, with a warning"));

		await RunAsync(studio, "SELECT * FROM devices");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal("2 rows, with a warning"));
		studio.Instance.Messages.Single().Level.Should().Be(LogLevel.Warning);
	}

	/// <summary>A RunOutcome that throws is logged, and the run keeps the studio's own line and succeeds.</summary>
	[Fact]
	public async Task ARunOutcomeThatThrows_KeepsTheStudiosOwnLine()
	{
		var studio = RenderWithOutcome(() => throw new InvalidOperationException("The host's outcome failed."));

		await RunAsync(studio, "1 + 1");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal(CompletedLine));
		Status(studio).Should().NotStartWith("Error");
		Renderer.UnhandledException.IsCompleted.Should().BeFalse();
	}

	/// <summary>A run that fails or is cancelled never returns, so its outcome is never asked for and it keeps its own line.</summary>
	[Fact]
	public async Task ARunThatFailsOrIsCancelled_IsNeverAskedForItsOutcome()
	{
		var asked = 0;
		var studio = RenderWithOutcome(() =>
		{
			asked++;
			return new PDStudioRunOutcome(PDStudioTabBadgeKind.Success, "Fine");
		});
		_service.Failure = new InvalidOperationException("boom");

		await RunAsync(studio, "1 +");

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal("Error executing code: boom"));

		_service.Failure = null;
		_service.Block = true;
		var running = PlayButton(studio).ClickAsync(new MouseEventArgs());
		studio.WaitForAssertion(() => PlayButton(studio).TextContent.Should().Contain("Cancel"));
		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		await running;

		studio.WaitForAssertion(() => LogMessages(studio).Should().Equal("Error executing code: boom", "Code execution was cancelled"));
		asked.Should().Be(0);
	}

	/// <summary>An outcome sets only the line: the document's result dot keeps its own rule, green once the run returns.</summary>
	[Fact]
	public async Task ARunOutcome_SetsTheLineOnly_NotTheResultDot()
	{
		var studio = RenderDocuments(new PDStudioOptions(), p => p.Add(x => x.RunOutcome, () => new PDStudioRunOutcome(PDStudioTabBadgeKind.Error, "Finished with errors")));

		await PlayButton(studio).ClickAsync(new MouseEventArgs());

		studio.WaitForAssertion(() => DotOf(studio, "q").Should().NotBeNull());
		DotOf(studio, "q")!.ClassList.Should().Contain("pd-studio-doc-tab-dot-success");
		DotOf(studio, "q")!.GetAttribute("title").Should().Be("Last run succeeded");
		LogMessages(studio).Should().Equal("Finished with errors");
	}

	/// <summary>The outcome's line goes to the run's own document, whichever document shows as it ends.</summary>
	[Fact]
	public void TheOutcomesLine_GoesToTheRunsDocument()
	{
		var studio = RenderDocuments(new PDStudioOptions(), p => p.Add(x => x.RunOutcome, () => new PDStudioRunOutcome(PDStudioTabBadgeKind.Error, "Query.sql finished with errors")));
		var hold = StartHeldRun(studio);
		Choose(studio, "o");

		hold.SetResult();

		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
		LogMessages(studio).Should().BeEmpty();
		Choose(studio, "q");
		LogMessages(studio).Should().Equal("Query.sql finished with errors");
	}
}

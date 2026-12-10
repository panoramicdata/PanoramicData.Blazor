using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// One run at a time, and every document can stop it: Cancel is enabled on each while code runs, naming the run on a
/// document other than the one running, and stops it there as on its own; Execute stays greyed on the others.
/// </summary>
public partial class PDStudioTests
{
	private static readonly string CancelWithShortcut = "Cancel".AppendShortcut(ShortcutKey.Create("ctrl-enter"));

	private static readonly string ExecuteWithShortcut = "Execute".AppendShortcut(ShortcutKey.Create("ctrl-enter"));

	private static PDToolbarButton CancelButtonComponent(IRenderedComponent<PDStudio> studio)
		=> studio.FindComponents<PDToolbarButton>().Single(b => b.Instance.Key == "cancel").Instance;

	/// <summary>Execute, which is Cancel while code runs, stops the run from another document as from its own.</summary>
	[Fact]
	public async Task Execute_as_Cancel_on_another_document_stops_the_run()
	{
		var studio = RenderDocuments();
		var hold = StartHeldRun(studio);
		Choose(studio, "o");
		PlayButtonComponent(studio).IsEnabled.Should().BeTrue();
		PlayButton(studio).TextContent.Should().Contain("Cancel");

		await PlayButton(studio).ClickAsync(new MouseEventArgs());
		hold.TrySetResult();

		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
		DotOf(studio, "q")!.GetAttribute("title").Should().Be("Last run stopped");
		_service.Calls.Should().ContainSingle("stopping the run must not start the shown document's");
		PlayButton(studio).TextContent.Should().Contain("Execute");
		PlayButtonComponent(studio).ToolTip.Should().Be(ExecuteWithShortcut);
		Choose(studio, "q");
		Status(studio).Should().Be("Cancelled");
	}

	/// <summary>With a Cancel button of its own, Cancel is enabled on every document while code runs, naming the run on
	/// another, and stops it there; Execute stays greyed there, naming the document running.</summary>
	[Fact]
	public async Task With_its_own_button_Cancel_on_another_document_names_and_stops_the_run()
	{
		var studio = RenderDocuments(new PDStudioOptions { ShowCancelButton = true }, _ => { });
		var hold = StartHeldRun(studio);

		CancelButtonComponent(studio).IsEnabled.Should().BeTrue();
		CancelButtonComponent(studio).ToolTip.Should().Be("Cancel");

		Choose(studio, "o");

		var cancel = CancelButtonComponent(studio);
		cancel.IsEnabled.Should().BeTrue();
		cancel.ToolTip.Should().Be("Stop Query.sql");
		var play = PlayButtonComponent(studio);
		play.IsEnabled.Should().BeFalse();
		play.ToolTip.Should().Be("Query.sql is running");
		PlayButton(studio).TextContent.Should().Contain("Execute");

		await ToolbarButton(studio, "cancel").ClickAsync(new MouseEventArgs());
		hold.TrySetResult();

		studio.WaitForAssertion(() => studio.Instance.ExecutingDocumentKey.Should().BeNull());
		DotOf(studio, "q")!.GetAttribute("title").Should().Be("Last run stopped");
		_service.Calls.Should().ContainSingle();
		CancelButtonComponent(studio).IsEnabled.Should().BeFalse();
		CancelButtonComponent(studio).ToolTip.Should().Be("Cancel");
		PlayButtonComponent(studio).IsEnabled.Should().BeTrue();
	}

	/// <summary>With no run going, every document offers Execute, and its own Cancel button is greyed.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void With_no_run_going_every_document_offers_Execute(bool showCancelButton)
	{
		var studio = RenderDocuments(new PDStudioOptions { ShowCancelButton = showCancelButton }, _ => { });

		foreach (var key in new[] { "q", "o" })
		{
			Choose(studio, key);

			var play = PlayButtonComponent(studio);
			play.IsEnabled.Should().BeTrue();
			play.ToolTip.Should().Be(ExecuteWithShortcut);
			PlayButton(studio).TextContent.Should().Contain("Execute");
			if (showCancelButton)
			{
				CancelButtonComponent(studio).IsEnabled.Should().BeFalse();
				CancelButtonComponent(studio).ToolTip.Should().Be("Cancel");
			}
		}
	}

	/// <summary>Without documents, Cancel is the plain one while code runs and stops it, as it always was.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Without_documents_Cancel_is_the_plain_one(bool showCancelButton)
	{
		var studio = RenderStudio(new PDStudioOptions { ShowCancelButton = showCancelButton });
		var hold = new TaskCompletionSource();
		_service.Hold = hold;
		await TypeAsync(studio, "SELECT 1");

		_ = PlayButton(studio).ClickAsync(new MouseEventArgs());

		if (showCancelButton)
		{
			studio.WaitForAssertion(() => CancelButtonComponent(studio).IsEnabled.Should().BeTrue());
			CancelButtonComponent(studio).ToolTip.Should().Be("Cancel");
			PlayButtonComponent(studio).IsEnabled.Should().BeFalse();
			await ToolbarButton(studio, "cancel").ClickAsync(new MouseEventArgs());
		}
		else
		{
			studio.WaitForAssertion(() => PlayButton(studio).TextContent.Should().Contain("Cancel"));
			PlayButtonComponent(studio).ToolTip.Should().Be(CancelWithShortcut);
			await PlayButton(studio).ClickAsync(new MouseEventArgs());
		}

		hold.TrySetResult();
		studio.WaitForAssertion(() => Status(studio).Should().Be("Cancelled"));
		PlayButton(studio).TextContent.Should().Contain("Execute");
	}
}

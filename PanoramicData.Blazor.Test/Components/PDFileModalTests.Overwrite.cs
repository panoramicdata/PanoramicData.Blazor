using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Test.Components;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Only Yes to the overwrite question overwrites: closing it any other way, as Escape does, is a No.
/// </summary>
public partial class PDFileModalTests
{
	// Closes the overwrite question as Escape does: Bootstrap hides it, and no button is chosen
	private static Task EscapeTheOverwriteQuestionAsync(IRenderedComponent<PDFileModal> component)
	{
		var question = component.FindComponents<PDModal>().Single(m => m.Instance.Title == "Confirm Overwrite").Instance;
		return component.InvokeAsync(question.OnModalHidden);
	}

	/// <summary>Verifies that escaping the overwrite question overwrites nothing and returns to the dialog, which can
	/// then save another name.</summary>
	[Fact]
	public async Task Escaping_the_overwrite_question_overwrites_nothing_and_returns_to_the_dialog()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => false);
		await AskAsync(component, "/readme.txt");

		var save = OkButton(component).ClickAsync(new());
		await EscapeTheOverwriteQuestionAsync(component);
		await save;

		_results.Should().BeEmpty();
		dialog.Calls.Should().Equal("show", "hide", "show");
		await TypeFilenameAsync(component, "other.md");
		await OkButton(component).ClickAsync(new());
		_results.Should().Equal("/other.md");
	}

	/// <summary>Verifies that, while waiting for a save, escaping the overwrite question overwrites nothing and asks
	/// again in the dialog, returning the next name chosen.</summary>
	[Fact]
	public async Task Escaping_the_overwrite_question_while_waiting_overwrites_nothing()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => false);
		var result = component.InvokeAsync(() => component.Instance.ShowSaveAsAndWaitResultAsync("/readme.txt"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);

		await OkButton(component).ClickAsync(new());
		await EscapeTheOverwriteQuestionAsync(component);

		await Eventually.HoldsAsync(() => dialog.Calls.Should().Equal("show", "hide", "show"));
		result.IsCompleted.Should().BeFalse();
		await TypeFilenameAsync(component, "other.txt");
		await OkButton(component).ClickAsync(new());
		(await result.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken)).Should().Be("/other.txt");
		_results.Should().BeEmpty();
	}
}

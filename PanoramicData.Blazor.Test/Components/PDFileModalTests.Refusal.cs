using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// The Cancel button's text, and a host's refusal of a Save As name, which keeps the dialog open with the reason and
/// never asks whether to overwrite.
/// </summary>
public partial class PDFileModalTests
{
	private const string OpenElsewhere = "That file is open in another tab.";

	private readonly List<string> _checkedPaths = [];

	// Refuses readme.txt, which exists, so a refusal is seen before the overwrite question would be
	private string? RefuseReadme(string path)
	{
		_checkedPaths.Add(path);
		return path == "/readme.txt" ? OpenElsewhere : null;
	}

	private static IElement? Refusal(IRenderedComponent<PDFileModal> component)
		=> component.FindAll(".pdfilemodal-refusal").SingleOrDefault();

	// As a host sets it, on the instance rather than as a parameter; through reflection, as BL0005 refuses it in code
	private static void SetOnInstance(PDFileModal modal, string property, object value)
		=> typeof(PDFileModal).GetProperty(property)!.SetValue(modal, value);

	/// <summary>Verifies that Cancel's text can be replaced, and the overwrite question's No keeps its own.</summary>
	[Fact]
	public async Task The_cancel_text_can_be_replaced_and_No_keeps_its_own()
	{
		var component = RenderModal(p => p.Add(x => x.CancelButtonText, "Skip"));

		await ShowOpenAsync(component);

		FooterButton(component, "Cancel").TextContent.Trim().Should().Be("Skip");
		ConfirmButton(component, "No").TextContent.Trim().Should().Be("No");
	}

	/// <summary>Verifies that Cancel's text and icon and the refusal take effect when set on the instance, not as
	/// parameters, just before the dialog is shown.</summary>
	[Fact]
	public async Task Settings_made_on_the_instance_take_effect_when_shown()
	{
		var component = RenderModal();
		FooterButton(component, "Cancel").TextContent.Trim().Should().Be("Cancel");

		await component.InvokeAsync(() =>
		{
			var modal = component.Instance;
			SetOnInstance(modal, nameof(PDFileModal.CancelButtonText), "Skip");
			SetOnInstance(modal, nameof(PDFileModal.CancelButtonIconCssClass), "fas fa-fw fa-forward");
			SetOnInstance(modal, nameof(PDFileModal.SaveAsRefusal), (Func<string, string?>)RefuseReadme);
			return modal.ShowSaveAsAsync("/readme.txt");
		});
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);

		FooterButton(component, "Cancel").TextContent.Trim().Should().Be("Skip");
		FooterButton(component, "Cancel").QuerySelector(".fa-forward").Should().NotBeNull();
		await OkButton(component).ClickAsync(new());
		Refusal(component)!.TextContent.Should().Be(OpenElsewhere);
	}

	/// <summary>Verifies that a refused name keeps the dialog open with the reason, given the full path, and never asks
	/// whether to overwrite; another name then clears the reason and saves.</summary>
	[Fact]
	public async Task A_refused_name_shows_why_without_asking_to_overwrite()
	{
		var component = RenderModal(p => p.Add(x => x.SaveAsRefusal, RefuseReadme));
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync());
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
		await TypeFilenameAsync(component, "readme.txt");
		Refusal(component).Should().BeNull();

		// Asking to overwrite would wait for an answer, so the click returning shows it was not asked
		await OkButton(component).ClickAsync(new());

		_checkedPaths.Should().Equal("/readme.txt");
		var refusal = Refusal(component)!;
		refusal.TextContent.Should().Be(OpenElsewhere);
		refusal.GetAttribute("role").Should().Be("alert");
		_results.Should().BeEmpty();

		await TypeFilenameAsync(component, "new.md");

		Refusal(component).Should().BeNull();
		await OkButton(component).ClickAsync(new());
		_results.Should().Equal("/new.md");
	}

	/// <summary>Verifies that a name the host accepts is saved as before, asking first when it exists.</summary>
	[Fact]
	public async Task An_accepted_name_still_asks_to_overwrite()
	{
		var component = RenderModal(p => p.Add(x => x.SaveAsRefusal, _ => null));
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/readme.txt"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);

		var save = OkButton(component).ClickAsync(new());
		component.WaitForAssertion(() => _results.Should().BeEmpty(), Patience);
		await ConfirmButton(component, "Yes").ClickAsync(new());
		await save;

		_results.Should().Equal("/readme.txt");
		Refusal(component).Should().BeNull();
	}

	/// <summary>Verifies that moving to another folder clears the reason.</summary>
	[Fact]
	public async Task Another_folder_clears_the_refusal()
	{
		var component = RenderModal(p => p.Add(x => x.SaveAsRefusal, RefuseReadme));
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/readme.txt"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
		await OkButton(component).ClickAsync(new());
		Refusal(component).Should().NotBeNull();

		var explorer = component.FindComponent<PDFileExplorer>().Instance;
		await component.InvokeAsync(() => explorer.NavigateToAsync("/Docs"));

		component.WaitForAssertion(() => Refusal(component).Should().BeNull(), Patience);
	}

	/// <summary>Verifies that waiting for a save shows why a name is refused and waits on, never asking to overwrite, and
	/// returns the next name the host accepts.</summary>
	[Fact]
	public async Task Waiting_for_a_save_shows_a_refusal_and_waits_on()
	{
		var component = RenderModal(p => p.Add(x => x.SaveAsRefusal, RefuseReadme));

		var result = component.InvokeAsync(() => component.Instance.ShowSaveAsAndWaitResultAsync("/readme.txt"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
		await OkButton(component).ClickAsync(new());

		component.WaitForAssertion(() => Refusal(component)!.TextContent.Should().Be(OpenElsewhere), Patience);
		result.IsCompleted.Should().BeFalse();

		await TypeFilenameAsync(component, "other.txt");
		Refusal(component).Should().BeNull();
		await OkButton(component).ClickAsync(new());

		(await result.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken)).Should().Be("/other.txt");
		_checkedPaths.Should().Equal("/readme.txt", "/other.txt");
	}

	/// <summary>Verifies that a refused name can still be skipped while waiting for a save.</summary>
	[Fact]
	public async Task Waiting_for_a_save_can_be_skipped_after_a_refusal()
	{
		var component = RenderModal(p => p
			.Add(x => x.SaveAsRefusal, RefuseReadme)
			.Add(x => x.CancelButtonText, "Skip"));

		var result = component.InvokeAsync(() => component.Instance.ShowSaveAsAndWaitResultAsync("/readme.txt"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
		await OkButton(component).ClickAsync(new());
		component.WaitForAssertion(() => Refusal(component).Should().NotBeNull(), Patience);

		await FooterButton(component, "Cancel").ClickAsync(new MouseEventArgs());

		(await result.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken)).Should().BeEmpty();
	}
}

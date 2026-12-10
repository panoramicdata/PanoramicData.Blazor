using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// A second dismissing button, after Cancel, whose choice a host can tell apart from Cancel's, such as Skip All.
/// </summary>
public partial class PDFileModalTests
{
	private static IElement CancelAllItem(IRenderedComponent<PDFileModal> component)
		=> FooterButton(component, "CancelAll").Closest(".pdtoolbaritem")!;

	private static List<string> FooterButtonKeys(IRenderedComponent<PDFileModal> component)
		=> [.. Footer(component).QuerySelectorAll(".pdtoolbaritem:not(.pd-hidden) button[id^='pd-tbr-btn-']").Select(b => b.Id!.Replace("pd-tbr-btn-", string.Empty, StringComparison.Ordinal))];

	/// <summary>Verifies that the result of the second dismissing button can never be taken for a path, or for Cancel.</summary>
	[Fact]
	public void The_cancel_all_result_is_neither_a_path_nor_Cancels()
	{
		PDFileModal.CancelAllResult.Should().NotBeNullOrEmpty();
		PDFileModal.CancelAllResult.Should().NotStartWith("/");
	}

	/// <summary>Verifies that there is no second dismissing button unless its text is given.</summary>
	[Fact]
	public async Task There_is_no_cancel_all_button_by_default()
	{
		var component = RenderModal();

		await ShowOpenAsync(component);

		CancelAllItem(component).ClassList.Should().Contain("pd-hidden");
		FooterButtonKeys(component).Should().Equal("OK", "Cancel");
	}

	/// <summary>Verifies that the second dismissing button follows Cancel with its own text and icon, and gives its own
	/// result to ModalHidden, where Cancel gives an empty string.</summary>
	[Fact]
	public async Task Cancel_all_follows_Cancel_and_gives_its_own_result()
	{
		var component = RenderModal(p => p
			.Add(x => x.CancelAllButtonText, "Skip All")
			.Add(x => x.CancelAllButtonIconCssClass, "fas fa-fw fa-forward-fast"));
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/new.md"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);

		FooterButtonKeys(component).Should().Equal("OK", "Cancel", "CancelAll");
		FooterButton(component, "CancelAll").TextContent.Trim().Should().Be("Skip All");
		FooterButton(component, "CancelAll").QuerySelector(".fa-forward-fast").Should().NotBeNull();

		await FooterButton(component, "Cancel").ClickAsync(new MouseEventArgs());
		await FooterButton(component, "CancelAll").ClickAsync(new MouseEventArgs());

		_results.Should().Equal(string.Empty, PDFileModal.CancelAllResult);
	}

	/// <summary>Verifies that the methods that wait for the user return the second dismissing button's result, in Save
	/// and in Open mode.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Waiting_returns_the_cancel_all_result(bool open)
	{
		var component = RenderModal(p => p.Add(x => x.CancelAllButtonText, "Skip All"));
		if (open)
		{
			await ShowOpenAsync(component);
		}

		var result = component.InvokeAsync(() => open
			? component.Instance.ShowOpenAndWaitResultAsync()
			: component.Instance.ShowSaveAsAndWaitResultAsync("/new.md"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
		await FooterButton(component, "CancelAll").ClickAsync(new MouseEventArgs());

		(await result.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken)).Should().Be(PDFileModal.CancelAllResult);
		_results.Should().BeEmpty();
	}

	/// <summary>Verifies that the second dismissing button's text and icon take effect when set on the instance, not as
	/// parameters, just before the dialog is shown.</summary>
	[Fact]
	public async Task Cancel_all_set_on_the_instance_takes_effect_when_shown()
	{
		var component = RenderModal();

		await component.InvokeAsync(() =>
		{
			var modal = component.Instance;
			SetOnInstance(modal, nameof(PDFileModal.CancelAllButtonText), "Skip All");
			SetOnInstance(modal, nameof(PDFileModal.CancelAllButtonIconCssClass), "fas fa-fw fa-forward-fast");
			return modal.ShowSaveAsAsync("/new.md");
		});
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);

		CancelAllItem(component).ClassList.Should().NotContain("pd-hidden");
		FooterButton(component, "CancelAll").TextContent.Trim().Should().Be("Skip All");
		FooterButton(component, "CancelAll").QuerySelector(".fa-forward-fast").Should().NotBeNull();
	}
}

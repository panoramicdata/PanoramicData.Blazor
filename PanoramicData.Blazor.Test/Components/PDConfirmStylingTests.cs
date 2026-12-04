using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for <see cref="PDConfirm"/>'s button styles, icons, close button and Escape: app-wide through
/// <see cref="PDConfirmOptions"/>, per dialog through its parameters, and today's look when neither is set.
/// </summary>
public class PDConfirmStylingTests : BunitContext
{
	/// <summary>Sets up the rendering context.</summary>
	public PDConfirmStylingTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		Services.AddPanoramicDataBlazor();
	}

	private static AngleSharp.Dom.IElement ButtonFor(IRenderedComponent<PDConfirm> confirm, string key)
		=> confirm.Find($"#pd-tbr-btn-{key}");

	private static void ShouldBeStyled(AngleSharp.Dom.IElement button, string cssClass, string? iconCssClass)
	{
		button.ClassList.Should().Contain(cssClass);
		if (iconCssClass is null)
		{
			button.QuerySelector("span.icon").Should().BeNull();
		}
		else
		{
			button.QuerySelector($"span.icon.{iconCssClass}").Should().NotBeNull();
		}
	}

	private static void ShouldClose(IRenderedComponent<PDConfirm> confirm, bool withTheX, bool onEscape)
	{
		confirm.FindAll(".btn-close").Should().HaveCount(withTheX ? 1 : 0);
		confirm.FindComponent<PDModal>().Instance.CloseOnEscape.Should().Be(onEscape);
	}

	private static ModalSizes SizeOf(IRenderedComponent<PDConfirm> confirm)
		=> confirm.FindComponent<PDModal>().Instance.Size;

	private static void SetHouseStyle(PDConfirmOptions options)
	{
		options.YesCssClass = "btn-success";
		options.YesIconCssClass = "fa-check";
		options.NoCssClass = "btn-secondary";
		options.NoIconCssClass = "fa-xmark";
		options.CancelCssClass = "btn-dark";
		options.CancelIconCssClass = "fa-ban";
		options.ShowClose = true;
		options.CloseOnEscape = true;
		options.Size = ModalSizes.Medium;
	}

	/// <summary>Verifies that with no options and no parameters the buttons, close button and Escape are as before.</summary>
	[Fact]
	public void WithNoOptions_TheDialogKeepsItsOwnLook()
	{
		var confirm = Render<PDConfirm>(parameters => parameters.Add(p => p.ShowCancel, true));

		ShouldBeStyled(ButtonFor(confirm, "Yes"), "btn-primary", null);
		ShouldBeStyled(ButtonFor(confirm, "No"), "btn-light", null);
		ShouldBeStyled(ButtonFor(confirm, "Cancel"), "btn-light", null);
		ShouldClose(confirm, withTheX: false, onEscape: false);
		SizeOf(confirm).Should().Be(ModalSizes.Large);
	}

	/// <summary>
	/// Verifies that an app registering services one by one, rather than through AddPanoramicDataBlazor, sees the same
	/// look. The footer buttons need the global event service, so that one is registered.
	/// </summary>
	[Fact]
	public async Task WithServicesRegisteredOneByOne_TheDialogKeepsItsOwnLook()
	{
		await using var context = new BunitContext();
		context.JSInterop.Mode = JSRuntimeMode.Loose;
		context.Services.AddGlobalEventService();

		var confirm = context.Render<PDConfirm>();

		ShouldBeStyled(ButtonFor(confirm, "No"), "btn-light", null);
		ShouldClose(confirm, withTheX: false, onEscape: false);
	}

	/// <summary>Verifies that app-wide options style every button and turn on the close button and Escape.</summary>
	[Fact]
	public void AppWideOptions_StyleTheDialog()
	{
		Services.AddPanoramicDataBlazor(options => SetHouseStyle(options.Confirm));

		var confirm = Render<PDConfirm>(parameters => parameters.Add(p => p.ShowCancel, true));

		ShouldBeStyled(ButtonFor(confirm, "Yes"), "btn-success", "fa-check");
		ShouldBeStyled(ButtonFor(confirm, "No"), "btn-secondary", "fa-xmark");
		ShouldBeStyled(ButtonFor(confirm, "Cancel"), "btn-dark", "fa-ban");
		ButtonFor(confirm, "No").ClassList.Should().NotContain("btn-light");
		ShouldClose(confirm, withTheX: true, onEscape: true);
		SizeOf(confirm).Should().Be(ModalSizes.Medium);
	}

	/// <summary>Verifies that styles, the close button, Escape and the size set on a dialog beat the app-wide options.</summary>
	[Fact]
	public void ADialogsParameters_BeatTheAppWideOptions()
	{
		Services.AddPanoramicDataBlazor(options => SetHouseStyle(options.Confirm));

		var confirm = Render<PDConfirm>(parameters => parameters
			.Add(p => p.YesCssClass, "btn-danger")
			.Add(p => p.YesIconCssClass, "fa-trash")
			.Add(p => p.NoCssClass, "btn-info")
			.Add(p => p.NoIconCssClass, "fa-arrow-left")
			.Add(p => p.CancelCssClass, "btn-warning")
			.Add(p => p.CancelIconCssClass, "fa-circle")
			.Add(p => p.ShowCancel, true)
			.Add(p => p.ShowClose, false)
			.Add(p => p.CloseOnEscape, false)
			.Add(p => p.Size, ModalSizes.Small));

		ShouldBeStyled(ButtonFor(confirm, "Yes"), "btn-danger", "fa-trash");
		ShouldBeStyled(ButtonFor(confirm, "No"), "btn-info", "fa-arrow-left");
		ShouldBeStyled(ButtonFor(confirm, "Cancel"), "btn-warning", "fa-circle");
		ShouldClose(confirm, withTheX: false, onEscape: false);
		SizeOf(confirm).Should().Be(ModalSizes.Small);
	}

	/// <summary>Verifies that a dialog's parameters work with no app-wide options registered.</summary>
	[Fact]
	public void ADialogsParameters_WorkWithoutOptions()
	{
		var confirm = Render<PDConfirm>(parameters => parameters
			.Add(p => p.NoCssClass, "btn-secondary")
			.Add(p => p.NoIconCssClass, "fa-xmark")
			.Add(p => p.ShowClose, true)
			.Add(p => p.CloseOnEscape, true));

		ShouldBeStyled(ButtonFor(confirm, "No"), "btn-secondary", "fa-xmark");
		ShouldBeStyled(ButtonFor(confirm, "Yes"), "btn-primary", null);
		ShouldClose(confirm, withTheX: true, onEscape: true);
	}

	/// <summary>
	/// Verifies that a later render restyles a button whose parameter changed, and does not put back the app-wide close
	/// button the dialog turned off.
	/// </summary>
	[Fact]
	public void ALaterRender_RestylesButKeepsTheDialogsOwnCloseSetting()
	{
		Services.AddPanoramicDataBlazor(options => SetHouseStyle(options.Confirm));
		var confirm = Render<PDConfirm>(parameters => parameters
			.Add(p => p.NoCssClass, "btn-info")
			.Add(p => p.ShowClose, false));

		confirm.Render(parameters => parameters.Add(p => p.NoCssClass, "btn-warning"));

		ShouldBeStyled(ButtonFor(confirm, "No"), "btn-warning", "fa-xmark");
		confirm.FindAll(".btn-close").Should().BeEmpty();
	}
}

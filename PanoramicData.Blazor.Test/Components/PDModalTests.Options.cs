using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// The look of the Yes and No buttons <see cref="PDModal"/> shows by default, app-wide through <see cref="PDModalOptions"/> (#501).
/// </summary>
public partial class PDModalTests
{
	private static void SetHouseStyle(PDModalOptions options)
	{
		options.YesCssClass = "btn-success";
		options.YesIconCssClass = "fa-check";
		options.NoCssClass = "btn-secondary";
		options.NoIconCssClass = "fa-xmark";
	}

	/// <summary>Verifies that the default buttons look as they always have, whether or not the app sets other options.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void With_no_modal_options_the_default_buttons_keep_their_look(bool withOtherOptions)
	{
		if (withOtherOptions)
		{
			Services.AddPanoramicDataBlazor(options => options.Confirm.NoCssClass = "btn-secondary");
		}

		var component = Render<PDModal>();

		FooterButton(component, "Yes").ClassList.Should().Contain("btn-primary");
		FooterButton(component, "No").ClassList.Should().Contain("btn-light").And.NotContain("btn-secondary");
		component.FindAll(".modal-footer span.icon").Should().BeEmpty();
	}

	/// <summary>Verifies that app-wide options style the default buttons.</summary>
	[Fact]
	public void App_wide_options_style_the_default_buttons()
	{
		Services.AddPanoramicDataBlazor(options => SetHouseStyle(options.Modal));

		var component = Render<PDModal>();

		FooterButton(component, "Yes").ClassList.Should().Contain("btn-success").And.NotContain("btn-primary");
		FooterButton(component, "Yes").QuerySelector("span.icon.fa-check").Should().NotBeNull();
		FooterButton(component, "No").ClassList.Should().Contain("btn-secondary").And.NotContain("btn-light");
		FooterButton(component, "No").QuerySelector("span.icon.fa-xmark").Should().NotBeNull();
	}

	/// <summary>Verifies that buttons given to a dialog are left exactly as given.</summary>
	[Fact]
	public void A_dialogs_own_buttons_ignore_the_app_wide_options()
	{
		Services.AddPanoramicDataBlazor(options => SetHouseStyle(options.Modal));

		var component = Render<PDModal>(parameters => parameters
			.Add(p => p.Buttons, [new ToolbarButton { Key = ModalResults.NO, Text = "No", CssClass = "btn-danger" }]));

		FooterButton(component, "No").ClassList.Should().Contain("btn-danger").And.NotContain("btn-secondary");
		component.FindAll(".modal-footer span.icon").Should().BeEmpty();
	}
}

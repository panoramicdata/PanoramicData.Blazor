using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// The look of <see cref="PDWidget"/>'s own buttons, set through <see cref="PDWidgetOptions"/>.
/// </summary>
public partial class PDWidgetTests
{
	private static string Look(AngleSharp.Dom.IElement button)
		=> $"{string.Join(' ', button.ClassList.Where(c => !c.StartsWith("ms-", StringComparison.Ordinal)))} | {button.QuerySelector("span")?.ClassName}";

	/// <summary>Verifies that with no options every button keeps the look it has always had.</summary>
	[Fact]
	public async Task NoOptions_KeepTheBuiltInLook()
	{
		var widget = RenderWidget(p => p.Add(x => x.ShowEditButton, true));
		Look(widget.Find(".pd-widget-edit-toggle")).Should().Be("btn pd-widget-edit-toggle btn-sm btn-link p-0 | fas fa-edit");

		await widget.Find(".pd-widget-edit-toggle").ClickAsync(new MouseEventArgs());
		await widget.Find(".pd-widget-configure").ClickAsync(new MouseEventArgs());

		Look(widget.Find(".pd-widget-edit-toggle")).Should().Be("btn pd-widget-edit-toggle btn-sm btn-link p-0 | fas fa-check");
		Look(widget.Find(".pd-widget-configure")).Should().Be("btn pd-widget-configure btn-sm btn-link p-0 pd-widget-header-btn | fas fa-cog");
		Look(ConfigButton(widget, "Preview")).Should().Be("btn btn-sm btn-outline-secondary | fas fa-eye");
		Look(ConfigButton(widget, "Cancel")).Should().Be("btn btn-sm btn-outline-danger | fas fa-times");
		Look(ConfigButton(widget, "Save")).Should().Be("btn btn-sm btn-primary | ");
	}

	/// <summary>Verifies that every button takes its class and icon from the app-wide options, and that an empty icon draws none.</summary>
	[Fact]
	public async Task AppWideOptions_StyleEveryButton()
	{
		Services.AddPanoramicDataBlazor(options =>
		{
			var widgetOptions = options.Widget;
			widgetOptions.EditCssClass = "my-edit";
			widgetOptions.EditIconCssClass = "fa-pencil";
			widgetOptions.EditDoneIconCssClass = "fa-lock";
			widgetOptions.ConfigureCssClass = "my-configure";
			widgetOptions.ConfigureIconCssClass = "fa-wrench";
			widgetOptions.PreviewCssClass = "btn-secondary";
			widgetOptions.PreviewIconCssClass = "";
			widgetOptions.CancelCssClass = "btn-secondary";
			widgetOptions.CancelIconCssClass = "fa-circle-xmark";
			widgetOptions.SaveCssClass = "btn-success";
			widgetOptions.SaveIconCssClass = "fa-disk";
		});
		var widget = RenderWidget(p => p.Add(x => x.ShowEditButton, true));
		Look(widget.Find(".pd-widget-edit-toggle")).Should().Be("btn pd-widget-edit-toggle my-edit | fa-pencil");

		await widget.Find(".pd-widget-edit-toggle").ClickAsync(new MouseEventArgs());
		await widget.Find(".pd-widget-configure").ClickAsync(new MouseEventArgs());

		Look(widget.Find(".pd-widget-edit-toggle")).Should().Be("btn pd-widget-edit-toggle my-edit | fa-lock");
		Look(widget.Find(".pd-widget-configure")).Should().Be("btn pd-widget-configure my-configure | fa-wrench");
		Look(ConfigButton(widget, "Preview")).Should().Be("btn btn-secondary | ");
		Look(ConfigButton(widget, "Cancel")).Should().Be("btn btn-secondary | fa-circle-xmark");
		Look(ConfigButton(widget, "Save")).Should().Be("btn btn-success | fa-disk");
	}
}

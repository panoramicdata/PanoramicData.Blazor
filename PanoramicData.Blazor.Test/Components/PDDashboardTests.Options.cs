using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// The look of <see cref="PDDashboard"/>'s own buttons and dialogs, set through <see cref="PDDashboardOptions"/>.
/// </summary>
public partial class PDDashboardTests
{
	private static void ShouldLookLike(AngleSharp.Dom.IElement button, string cssClass, string icon)
	{
		button.ClassList.Should().Contain(cssClass.Split(' '));
		button.QuerySelector("span")!.ClassList.Should().Contain(icon.Split(' '));
	}

	private static AngleSharp.Dom.IElement Titled(IRenderedComponent<PDDashboard> dashboard, string title)
		=> dashboard.FindAll($"button[title='{title}']")[0];

	private static PDDashboardOptions HouseStyle() => new()
	{
		DialogSize = ModalSizes.Small,
		DialogButtonSize = ButtonSizes.Small,
		ApplyCssClass = "btn-success",
		ApplyIconCssClass = "fa-circle-check",
		CancelCssClass = "btn-dark",
		CancelIconCssClass = "fa-circle-xmark",
		DoneCssClass = "btn-success",
		DoneIconCssClass = "fa-flag",
		ResetCssClass = "btn-dark",
		ResetIconCssClass = "fa-undo",
		AddPropertyCssClass = "btn my-add",
		AddPropertyIconCssClass = "fa-circle-plus",
		RemovePropertyCssClass = "btn my-remove",
		RemovePropertyIconCssClass = "fa-bin",
		AddTabCssClass = "my-tab",
		AddTabIconCssClass = "fa-folder-plus",
		SettingsCssClass = "my-settings",
		SettingsIconCssClass = "fa-wrench",
		OverridesCssClass = "my-overrides",
		OverridesIconCssClass = "fa-tags",
		EditCssClass = "my-edit",
		EditIconCssClass = "fa-pencil",
		EditDoneIconCssClass = "fa-lock",
		DeleteTileCssClass = "my-delete",
		DeleteTileIconCssClass = "fa-bin",
		MaximizeTileCssClass = "my-maximize",
		MaximizeTileIconCssClass = "fa-up",
		RestoreTileCssClass = "my-restore",
		RestoreTileIconCssClass = "fa-down",
		AddTileIconCssClass = "fa-puzzle",
		DisplayButtonCssClass = "my-display",
		PreviousTabIconCssClass = "fa-back",
		NextTabIconCssClass = "fa-forward",
		PauseRotationIconCssClass = "fa-stop",
		ResumeRotationIconCssClass = "fa-go"
	};

	/// <summary>With no options, every button keeps the look it has always had.</summary>
	[Fact]
	public async Task NoOptions_KeepTheBuiltInLook()
	{
		var dashboard = RenderDashboard(TwoTabs(), p => p
			.Add(x => x.AllowViewModePropertyEdit, true)
			.Add(x => x.Properties, new Dictionary<string, string> { ["region"] = "eu" }));
		ShouldLookLike(dashboard.Find(".pd-dashboard-props-btn"), "nav-link", "fas fa-sliders-h");
		ShouldLookLike(dashboard.Find(".pd-dashboard-edit-btn"), "nav-link", "fas fa-edit");

		await ToggleEditAsync(dashboard);
		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());

		ShouldLookLike(dashboard.Find(".pd-dashboard-edit-btn"), "nav-link active", "fas fa-check");
		ShouldLookLike(dashboard.Find(".pd-dashboard-tab-add"), "nav-link", "fas fa-plus");
		ShouldLookLike(dashboard.Find(".pd-dashboard-settings-btn"), "nav-link", "fas fa-cog");
		ShouldLookLike(Titled(dashboard, "Delete"), "pd-dashboard-tile-btn pd-dashboard-tile-btn-danger", "fas fa-trash-alt");
		ShouldLookLike(Titled(dashboard, "Maximize"), "pd-dashboard-tile-btn", "fas fa-expand");
		ShouldLookLike(Titled(dashboard, "Remove property"), "pd-dashboard-tile-btn pd-dashboard-tile-btn-danger", "fas fa-times");
		ShouldLookLike(Titled(dashboard, "Add property"), "pd-dashboard-tile-btn", "fas fa-plus");
		DialogButton(dashboard, "settings-cancel").ClassList.Should().Contain("btn-secondary");
		DialogButton(dashboard, "settings-apply").QuerySelector("span.icon").Should().BeNull();
	}

	/// <summary>Every button takes its class and icon from the app-wide options, and the dialogs their sizes.</summary>
	[Fact]
	public async Task AppWideOptions_StyleEveryButton()
	{
		Services.AddPanoramicDataBlazor(options => CopyHouseStyle(options.Dashboard));
		var dashboard = RenderDashboard(TwoTabs(), p => p
			.Add(x => x.AllowViewModePropertyEdit, true)
			.Add(x => x.Properties, new Dictionary<string, string> { ["region"] = "eu" }));

		ShouldLookLike(dashboard.Find(".pd-dashboard-props-btn"), "my-overrides", "fa-tags");
		ShouldLookLike(dashboard.Find(".pd-dashboard-edit-btn"), "my-edit", "fa-pencil");
		ShouldLookLike(DialogButton(dashboard, "overrides-done"), "btn-success btn-sm", "fa-flag");
		ShouldLookLike(DialogButton(dashboard, "overrides-reset"), "btn-dark btn-sm", "fa-undo");

		await ToggleEditAsync(dashboard);
		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());

		ShouldLookLike(dashboard.Find(".pd-dashboard-edit-btn"), "my-edit active", "fa-lock");
		ShouldLookLike(dashboard.Find(".pd-dashboard-tab-add"), "my-tab", "fa-folder-plus");
		ShouldLookLike(dashboard.Find(".pd-dashboard-settings-btn"), "my-settings", "fa-wrench");
		ShouldLookLike(Titled(dashboard, "Delete"), "my-delete", "fa-bin");
		Titled(dashboard, "Delete").ClassList.Should().NotContain("pd-dashboard-tile-btn-danger");
		ShouldLookLike(Titled(dashboard, "Maximize"), "my-maximize", "fa-up");
		ShouldLookLike(Titled(dashboard, "Remove property"), "my-remove", "fa-bin");
		ShouldLookLike(Titled(dashboard, "Add property"), "my-add", "fa-circle-plus");
		ShouldLookLike(dashboard.Find(".pd-dashboard-tile-add"), "pd-dashboard-tile-add", "fa-puzzle");
		ShouldLookLike(DialogButton(dashboard, "settings-apply"), "btn-success btn-sm", "fa-circle-check");
		ShouldLookLike(DialogButton(dashboard, "settings-cancel"), "btn-dark btn-sm", "fa-circle-xmark");
		Dialog(dashboard, "Dashboard Settings").Instance.Size.Should().Be(ModalSizes.Small);

		await Titled(dashboard, "Maximize").ClickAsync(new MouseEventArgs());

		ShouldLookLike(Titled(dashboard, "Restore"), "my-restore", "fa-down");
	}

	/// <summary>The display mode header's buttons follow the options too.</summary>
	[Fact]
	public async Task Options_StyleTheDisplayModeHeader()
	{
		var dashboard = RenderDashboard(TwoTabs(), p => p
			.Add(x => x.Options, HouseStyle())
			.Add(x => x.DisplayMode, true)
			.Add(x => x.DisplayModeHeader, Enums.DisplayModeHeaderContent.TabName)
			.Add(x => x.IsRotationEnabled, true)
			.Add(x => x.RotationIntervalSeconds, 0));

		ShouldLookLike(Titled(dashboard, "Previous tab"), "my-display", "fa-back");
		ShouldLookLike(Titled(dashboard, "Next tab"), "my-display", "fa-forward");
		ShouldLookLike(Titled(dashboard, "Pause rotation"), "my-display", "fa-stop");

		await Titled(dashboard, "Pause rotation").ClickAsync(new MouseEventArgs());

		ShouldLookLike(Titled(dashboard, "Resume rotation"), "my-display", "fa-go");
	}

	/// <summary>A dashboard's own options replace the app's altogether, and a later change of them is drawn.</summary>
	[Fact]
	public void Options_ReplaceTheAppWideOnes_AndCanChange()
	{
		Services.AddPanoramicDataBlazor(options => CopyHouseStyle(options.Dashboard));
		var own = new PDDashboardOptions { DeleteTileIconCssClass = "fa-own", CancelIconCssClass = "fa-own-cancel" };
		var dashboard = RenderDashboard(TwoTabs(), p => p.Add(x => x.IsEditable, true).Add(x => x.Options, own));

		ShouldLookLike(Titled(dashboard, "Delete"), "pd-dashboard-tile-btn", "fa-own");
		ShouldLookLike(Titled(dashboard, "Maximize"), "pd-dashboard-tile-btn", "fas fa-expand");
		ShouldLookLike(DialogButton(dashboard, "settings-cancel"), "btn-secondary", "fa-own-cancel");

		dashboard.Render(p => p.Add(x => x.Options, own with { CancelIconCssClass = "fa-later" }));

		ShouldLookLike(DialogButton(dashboard, "settings-cancel"), "btn-secondary", "fa-later");
	}

	/// <summary>A dashboard's WidgetOptions reach its widgets, and a widget's own win.</summary>
	[Fact]
	public void WidgetOptions_ReachTheWidgets()
	{
		static PDDashboardTile WidgetTile(int column, PDWidgetOptions? options) => new()
		{
			ColumnIndex = column,
			ChildContent = b =>
			{
				b.OpenComponent<PDWidget>(0);
				b.AddAttribute(1, nameof(PDWidget.Title), "Widget");
				b.AddAttribute(2, nameof(PDWidget.Options), options);
				b.CloseComponent();
			}
		};
		List<PDDashboardTab> tabs = [new() { Tiles = [WidgetTile(0, null), WidgetTile(1, new PDWidgetOptions { ConfigureIconCssClass = "fa-own" })] }];

		var dashboard = RenderDashboard(tabs, p => p
			.Add(x => x.IsEditable, true)
			.Add(x => x.WidgetOptions, new PDWidgetOptions { ConfigureIconCssClass = "fa-dashboard" }));

		dashboard.FindAll(".pd-widget-configure span").Select(icon => icon.ClassName).Should().Equal("fa-dashboard", "fa-own");
	}

	// The app-wide options are fixed objects, so a test sets their properties one by one
	private static void CopyHouseStyle(PDDashboardOptions target)
	{
		var source = HouseStyle();
		foreach (var property in typeof(PDDashboardOptions).GetProperties().Where(p => p.CanWrite))
		{
			property.SetValue(target, property.GetValue(source));
		}
	}
}

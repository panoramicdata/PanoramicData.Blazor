using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// What the settings dialog of <see cref="PDDashboard"/> says while it is typed in, and the host's own dialog header.
/// </summary>
public partial class PDDashboardTests
{
	private const int NameSetting = 0;
	private const int TabNameSetting = 1;
	private const int ColumnsSetting = 2;
	private const int RowHeightSetting = 3;

	private static Task TypeAsync(IRenderedComponent<PDDashboard> dashboard, int setting, string text)
		=> dashboard.FindAll(".pd-dashboard-config-field input")[setting].InputAsync(new ChangeEventArgs { Value = text });

	private static IEnumerable<string> Errors(IRenderedComponent<PDDashboard> dashboard)
		=> dashboard.FindAll(".pd-dashboard-config-error").Select(error => error.TextContent);

	private async Task<IRenderedComponent<PDDashboard>> OpenSettingsAsync(List<PDDashboardTab> tabs, Action<ComponentParameterCollectionBuilder<PDDashboard>>? configure = null)
	{
		var dashboard = RenderDashboard(tabs, p =>
		{
			p.Add(x => x.IsEditable, true).Add(x => x.Name, "Ops");
			configure?.Invoke(p);
		});
		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());
		return dashboard;
	}

	/// <summary>A number that cannot be used is reported under its box as it is typed, and cannot be applied.</summary>
	[Theory]
	[InlineData(ColumnsSetting, "0", "Columns must be a whole number from 1 to 24.")]
	[InlineData(ColumnsSetting, "25", "Columns must be a whole number from 1 to 24.")]
	[InlineData(ColumnsSetting, "", "Columns must be a whole number from 1 to 24.")]
	[InlineData(ColumnsSetting, "2.5", "Columns must be a whole number from 1 to 24.")]
	[InlineData(RowHeightSetting, "39", "Row Height must be a whole number from 40 to 500.")]
	[InlineData(RowHeightSetting, "501", "Row Height must be a whole number from 40 to 500.")]
	[InlineData(RowHeightSetting, "-1", "Row Height must be a whole number from 40 to 500.")]
	public async Task SettingsDialog_ANumberOutOfRange_IsReportedAsItIsTyped_AndCannotBeApplied(int setting, string text, string message)
	{
		var tabs = TwoTabs();
		var dashboard = await OpenSettingsAsync(tabs);
		Errors(dashboard).Should().BeEmpty();
		DialogButton(dashboard, "settings-apply").HasAttribute("disabled").Should().BeFalse();

		await TypeAsync(dashboard, setting, text);

		Errors(dashboard).Should().Equal(message);
		var input = dashboard.FindAll(".pd-dashboard-config-field input")[setting];
		input.GetAttribute("aria-invalid").Should().Be("true");
		dashboard.Find($"#{input.GetAttribute("aria-describedby")}").TextContent.Should().Be(message);
		DialogButton(dashboard, "settings-apply").HasAttribute("disabled").Should().BeTrue();
		DialogButton(dashboard, "settings-cancel").HasAttribute("disabled").Should().BeFalse();

		await Dialog(dashboard, "Dashboard Settings").InvokeAsync(() => Dialog(dashboard, "Dashboard Settings").Instance.ButtonClick.InvokeAsync("settings-apply"));
		_events.Should().BeEmpty();
		(tabs[0].ColumnCount, tabs[0].TileRowHeightPx).Should().Be(((int?)null, (int?)null));
		dashboard.FindAll(".pd-dashboard-config-field").Should().NotBeEmpty("the dialog stays open, with what was typed");

		await TypeAsync(dashboard, setting, setting == ColumnsSetting ? "24" : "40");

		Errors(dashboard).Should().BeEmpty();
		dashboard.FindAll(".pd-dashboard-config-field input")[setting].HasAttribute("aria-invalid").Should().BeFalse();
		await DialogButton(dashboard, "settings-apply").ClickAsync(new MouseEventArgs());
		_events.Should().Equal("settings");
	}

	/// <summary>A dashboard set up in code outside the dialog's range can still have its other settings changed.</summary>
	[Fact]
	public async Task SettingsDialog_AcceptsANumberTheDashboardAlreadyHad()
	{
		var tabs = TwoTabs();
		tabs[0].ColumnCount = 48;
		tabs[0].TileRowHeightPx = 20;
		var dashboard = await OpenSettingsAsync(tabs);

		await TypeAsync(dashboard, TabNameSetting, "Wide");

		Errors(dashboard).Should().BeEmpty();
		await DialogButton(dashboard, "settings-apply").ClickAsync(new MouseEventArgs());
		(tabs[0].Name, tabs[0].ColumnCount, tabs[0].TileRowHeightPx).Should().Be(("Wide", 48, 20));
	}

	/// <summary>Names can be blank unless the host requires them.</summary>
	[Theory]
	[InlineData(NameSetting, "The dashboard needs a name.")]
	[InlineData(TabNameSetting, "The tab needs a name.")]
	public async Task SettingsDialog_ABlankName_IsReportedOnlyWhenNamesAreRequired(int setting, string message)
	{
		var dashboard = await OpenSettingsAsync(TwoTabs());
		await TypeAsync(dashboard, setting, "  ");
		Errors(dashboard).Should().BeEmpty();

		dashboard.Render(p => p.Add(x => x.RequireNames, true));

		Errors(dashboard).Should().Equal(message);
		DialogButton(dashboard, "settings-apply").HasAttribute("disabled").Should().BeTrue();

		await TypeAsync(dashboard, setting, "x");

		Errors(dashboard).Should().BeEmpty();
		DialogButton(dashboard, "settings-apply").HasAttribute("disabled").Should().BeFalse();
	}

	/// <summary>A dialog closed with an error in it opens again without one.</summary>
	[Fact]
	public async Task SettingsDialog_OpenedAgain_HasForgottenTheError()
	{
		var dashboard = await OpenSettingsAsync(TwoTabs());
		await TypeAsync(dashboard, ColumnsSetting, "99");
		var dialog = Dialog(dashboard, "Dashboard Settings");
		await dialog.InvokeAsync(dialog.Instance.OnModalHidden);

		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());

		Errors(dashboard).Should().BeEmpty();
		dashboard.FindAll(".pd-dashboard-config-field input")[ColumnsSetting].GetAttribute("value").Should().Be("12");
		DialogButton(dashboard, "settings-apply").HasAttribute("disabled").Should().BeFalse();
	}

	/// <summary>Each label belongs to its box, so a click on it, or a screen reader, finds the box.</summary>
	[Fact]
	public async Task SettingsDialog_EachLabelNamesItsBox()
	{
		var dashboard = await OpenSettingsAsync(TwoTabs());

		var fields = dashboard.FindAll(".pd-dashboard-config-field");

		fields.Select(field => field.QuerySelector("label")!.TextContent).Should().Equal("Dashboard Name", "Tab Name", "Columns", "Row Height (px)");
		fields.Should().OnlyContain(field => field.QuerySelector("label")!.GetAttribute("for") == field.QuerySelector("input")!.Id);
	}

	/// <summary>A host's own header replaces the title and the cross of both dialogs, and can close them.</summary>
	[Theory]
	[InlineData("settings", "Dashboard Settings")]
	[InlineData("props", "View Property Overrides")]
	public async Task DialogHeader_ReplacesTheTitleAndCross_AndCanCloseTheDialog(string button, string title)
	{
		var modal = SetupModalObject();
		var dashboard = RenderDashboard(TwoTabs(), p => p
			.Add(x => x.IsEditable, button == "settings")
			.Add(x => x.AllowViewModePropertyEdit, true)
			.Add(x => x.DialogHeader, context => builder =>
			{
				builder.OpenElement(0, "button");
				builder.AddAttribute(1, "class", "my-header");
				builder.AddAttribute(2, "onclick", context.Close);
				builder.AddContent(3, context.Title);
				builder.CloseElement();
			}));
		await dashboard.Find($".pd-dashboard-{button}-btn").ClickAsync(new MouseEventArgs());

		var dialog = Dialog(dashboard, title);
		dialog.Find(".modal-header .my-header").TextContent.Should().Be(title);
		dialog.FindAll(".btn-close, .modal-title").Should().BeEmpty();

		await dialog.Find(".my-header").ClickAsync(new MouseEventArgs());

		modal.Invocations.Select(i => i.Identifier).Should().Equal("show", "hide");
	}

	/// <summary>The names in the display mode header have a dash between them, or the host's own icon.</summary>
	[Fact]
	public void DisplaySeparator_IsADash_OrTheHostsIcon()
	{
		var dashboard = RenderDashboard(TwoTabs(), p => p
			.Add(x => x.Name, "Ops")
			.Add(x => x.DisplayMode, true)
			.Add(x => x.DisplayModeHeader, Enums.DisplayModeHeaderContent.Both));
		dashboard.Find(".pd-dashboard-display-separator").TextContent.Trim().Should().Be("\u2014");

		dashboard.Render(p => p.Add(x => x.Options, new PDDashboardOptions { DisplaySeparatorIconCssClass = "fas fa-chevron-right" }));

		var separator = dashboard.Find(".pd-dashboard-display-separator");
		separator.TextContent.Trim().Should().BeEmpty();
		separator.QuerySelector("span")!.ClassName.Should().Be("fas fa-chevron-right");
	}
}

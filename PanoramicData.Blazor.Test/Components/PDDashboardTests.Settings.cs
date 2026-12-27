using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Settings dialog, view-mode property override and disposal tests for <see cref="PDDashboard"/>.
/// </summary>
public partial class PDDashboardTests
{
	private BunitJSModuleInterop SetupModalObject()
		=> JSInterop.SetupModule("./_content/PanoramicData.Blazor/PDModal.razor.js").SetupModule("initialize", _ => true);

	private static IRenderedComponent<PDModal> Dialog(IRenderedComponent<PDDashboard> dashboard, string title)
		=> dashboard.FindComponents<PDModal>().Single(m => m.Instance.Title == title);

	private static AngleSharp.Dom.IElement DialogButton(IRenderedComponent<PDDashboard> dashboard, string key)
		=> dashboard.Find($"#pd-tbr-btn-{key}");

	/// <summary>The settings dialog edits the dashboard name, tab name, grid and properties, applied on Apply.</summary>
	[Fact]
	public async Task SettingsDialog_AppliesChanges()
	{
		var modal = SetupModalObject();
		var tabs = TwoTabs();
		var dashboard = RenderDashboard(tabs, p => p
			.Add(x => x.IsEditable, true)
			.Add(x => x.Name, "Ops")
			.Add(x => x.Properties, new Dictionary<string, string> { ["region"] = "eu", ["old"] = "x" }));

		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());
		var inputs = dashboard.FindAll(".pd-dashboard-config-field input");
		inputs[0].GetAttribute("value").Should().Be("Ops");
		await inputs[0].ChangeAsync(new ChangeEventArgs { Value = "  Support  " });
		await dashboard.FindAll(".pd-dashboard-config-field input")[1].ChangeAsync(new ChangeEventArgs { Value = "Main" });
		await dashboard.FindAll(".pd-dashboard-config-field input")[2].ChangeAsync(new ChangeEventArgs { Value = "8" });
		await dashboard.FindAll(".pd-dashboard-config-field input")[3].ChangeAsync(new ChangeEventArgs { Value = "60" });

		var rows = dashboard.FindAll(".pd-dashboard-config-property-row");
		await rows[0].QuerySelectorAll("input")[1].InputAsync(new ChangeEventArgs { Value = "us" });
		await dashboard.FindAll(".pd-dashboard-config-property-row")[1].QuerySelector("button")!.ClickAsync(new MouseEventArgs());
		var newRow = dashboard.FindAll(".pd-dashboard-config-property-row")[^1];
		await newRow.QuerySelectorAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = " team " });
		await dashboard.FindAll(".pd-dashboard-config-property-row")[^1].QuerySelectorAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "blue" });
		await dashboard.FindAll(".pd-dashboard-config-property-row")[^1].QuerySelector("button")!.ClickAsync(new MouseEventArgs());

		await DialogButton(dashboard, "settings-apply").ClickAsync(new MouseEventArgs());

		dashboard.Instance.Name.Should().Be("Support");
		tabs[0].Name.Should().Be("Main");
		tabs[0].ColumnCount.Should().Be(8);
		tabs[0].TileRowHeightPx.Should().Be(60);
		dashboard.Instance.Properties.Should().BeEquivalentTo(new Dictionary<string, string> { ["region"] = "us", ["team"] = "blue" });
		modal.Invocations.Select(i => i.Identifier).Should().Equal("show", "hide");
		_events.Should().Equal("settings");
	}

	/// <summary>Cancelling the settings dialog discards changes; a blank name and no properties clear both.</summary>
	[Fact]
	public async Task SettingsDialog_CancelDiscards_AndBlankValuesClear()
	{
		var tabs = TwoTabs();
		var dashboard = RenderDashboard(tabs, p => p.Add(x => x.IsEditable, true).Add(x => x.Name, "Ops"));

		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());
		await dashboard.FindAll(".pd-dashboard-config-field input")[1].ChangeAsync(new ChangeEventArgs { Value = "Changed" });
		await DialogButton(dashboard, "settings-cancel").ClickAsync(new MouseEventArgs());
		tabs[0].Name.Should().Be("One");

		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());
		await dashboard.FindAll(".pd-dashboard-config-field input")[0].ChangeAsync(new ChangeEventArgs { Value = " " });
		await dashboard.FindAll(".pd-dashboard-config-property-row")[^1].QuerySelector("button")!.ClickAsync(new MouseEventArgs());
		await DialogButton(dashboard, "settings-apply").ClickAsync(new MouseEventArgs());

		dashboard.Instance.Name.Should().BeNull();
		dashboard.Instance.Properties.Should().BeNull();
	}

	/// <summary>Property overrides in view mode are cascaded to widgets and can be reset.</summary>
	[Fact]
	public async Task ViewModePropertyOverrides_AreCascaded()
	{
		var tabs = new List<PDDashboardTab>
		{
			new()
			{
				Tiles =
				[
					new PDDashboardTile
					{
						ChildContent = b =>
						{
							b.OpenComponent<PropertiesProbe>(0);
							b.CloseComponent();
						}
					}
				]
			}
		};
		var dashboard = RenderDashboard(tabs, p => p
			.Add(x => x.AllowViewModePropertyEdit, true)
			.Add(x => x.Properties, new Dictionary<string, string> { ["region"] = "eu" }));
		var probe = dashboard.FindComponent<PropertiesProbe>();
		probe.Instance.Properties!["region"].Should().Be("eu");

		await dashboard.Find(".pd-dashboard-props-btn").ClickAsync(new MouseEventArgs());
		await dashboard.Find(".pd-dashboard-config-field input").InputAsync(new ChangeEventArgs { Value = "us" });
		await DialogButton(dashboard, "overrides-done").ClickAsync(new MouseEventArgs());
		dashboard.FindComponent<PropertiesProbe>().Instance.Properties!["region"].Should().Be("us");

		await dashboard.Find(".pd-dashboard-props-btn").ClickAsync(new MouseEventArgs());
		await DialogButton(dashboard, "overrides-reset").ClickAsync(new MouseEventArgs());
		dashboard.FindComponent<PropertiesProbe>().Instance.Properties!["region"].Should().Be("eu");
	}

	/// <summary>With no properties defined, the override dialog says so; overrides still reach widgets.</summary>
	[Fact]
	public async Task ViewModePropertyOverrides_WithNoProperties_SaySo()
	{
		var modal = SetupModalObject();
		var dashboard = RenderDashboard(TwoTabs(), p => p.Add(x => x.AllowViewModePropertyEdit, true));

		await dashboard.Find(".pd-dashboard-props-btn").ClickAsync(new MouseEventArgs());

		dashboard.Find(".pd-dashboard-config-body p").TextContent.Should().Be("No dashboard properties are defined.");
		await dashboard.Find(".pd-dashboard-overrides-dialog .btn-close").ClickAsync(new MouseEventArgs());
		modal.Invocations.Select(i => i.Identifier).Should().Equal("show", "hide");
	}

	/// <summary>
	/// #503 Both dialogs are PDModals: a title, a close cross, Escape and the backdrop close them, and the primary button
	/// is styled as one.
	/// </summary>
	[Theory]
	[InlineData("settings", "Dashboard Settings", "settings-apply")]
	[InlineData("props", "View Property Overrides", "overrides-done")]
	public async Task Dialogs_AreModalsThatCloseLikeAnyOther(string button, string title, string primaryKey)
	{
		var modal = SetupModalObject();
		var dashboard = RenderDashboard(TwoTabs(), p => p
			.Add(x => x.IsEditable, button == "settings")
			.Add(x => x.AllowViewModePropertyEdit, true)
			.Add(x => x.Properties, new Dictionary<string, string> { ["region"] = "eu" }));
		dashboard.FindAll(".pd-dashboard-config-field").Should().BeEmpty("a closed dialog has no fields for a host to trip over");

		await dashboard.Find($".pd-dashboard-{button}-btn").ClickAsync(new MouseEventArgs());

		var dialog = Dialog(dashboard, title);
		modal.VerifyInvoke("show");
		dialog.FindAll(".pd-dashboard-config-field").Should().NotBeEmpty();
		dialog.FindAll(".btn-close").Should().ContainSingle();
		dialog.Instance.CloseOnEscape.Should().BeTrue();
		dialog.Instance.HideOnBackgroundClick.Should().BeTrue();
		DialogButton(dashboard, primaryKey).ClassList.Should().Contain("btn-primary");

		// The browser reports the dialog hidden, however it was closed
		await dialog.InvokeAsync(dialog.Instance.OnModalHidden);

		dashboard.FindAll(".pd-dashboard-config-field").Should().BeEmpty();
	}

	/// <summary>Closing the settings dialog without a button discards what was typed.</summary>
	[Fact]
	public async Task SettingsDialog_ClosedWithoutAButton_DiscardsChanges()
	{
		var tabs = TwoTabs();
		var dashboard = RenderDashboard(tabs, p => p.Add(x => x.IsEditable, true));
		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());
		await dashboard.FindAll(".pd-dashboard-config-field input")[1].ChangeAsync(new ChangeEventArgs { Value = "Changed" });

		var dialog = Dialog(dashboard, "Dashboard Settings");
		await dialog.InvokeAsync(dialog.Instance.OnModalHidden);
		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());

		dashboard.FindAll(".pd-dashboard-config-field input")[1].GetAttribute("value").Should().Be("One");
		tabs[0].Name.Should().Be("One");
		_events.Should().BeEmpty();
	}

	/// <summary>Settings go to the tab the dialog was opened on, even when rotation has since moved to another.</summary>
	[Fact]
	public async Task SettingsDialog_AppliesToTheTabItWasOpenedOn()
	{
		var tabs = TwoTabs();
		var dashboard = RenderDashboard(tabs, p => p.Add(x => x.IsEditable, true));
		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());
		await dashboard.FindAll(".pd-dashboard-config-field input")[1].ChangeAsync(new ChangeEventArgs { Value = "Renamed" });

		await dashboard.InvokeAsync(() => dashboard.Instance.GoToTabAsync(1));
		await DialogButton(dashboard, "settings-apply").ClickAsync(new MouseEventArgs());

		tabs.Select(t => t.Name).Should().Equal("Renamed", "Two");
		tabs[1].ColumnCount.Should().Be(4);
	}

	/// <summary>With no tab showing, the settings dialog does not open, as there is no tab for it to edit.</summary>
	[Fact]
	public async Task SettingsDialog_WithNoActiveTab_DoesNotOpen()
	{
		var dashboard = RenderDashboard(TwoTabs(), p => p.Add(x => x.IsEditable, true).Add(x => x.StartTab, 5));

		await dashboard.Find(".pd-dashboard-settings-btn").ClickAsync(new MouseEventArgs());

		dashboard.FindAll(".pd-dashboard-config-field").Should().BeEmpty();
	}

	/// <summary>
	/// The active tab's own rotation interval overrides the dashboard's, a non-positive interval means never
	/// rotate, and nothing rotates while rotation is off.
	/// </summary>
	[Theory]
	[InlineData(true, null, 30, 30)]
	[InlineData(true, 7, 30, 7)]
	[InlineData(true, 0, 30, 0)]
	[InlineData(true, -3, 30, 0)]
	[InlineData(true, null, -1, 0)]
	[InlineData(false, 7, 30, 0)]
	public void RotationInterval_PrefersTheActiveTabsOverride(bool enabled, int? tabOverride, int dashboardInterval, int expected)
	{
		var tabs = TwoTabs();
		tabs[0].RotationIntervalSecondsOverride = tabOverride;
		var dashboard = RenderDashboard(tabs, p => p
			.Add(x => x.IsRotationEnabled, enabled)
			.Add(x => x.RotationIntervalSeconds, dashboardInterval));

		dashboard.Instance.GetEffectiveRotationInterval().Should().Be(expected);
	}

	/// <summary>Disposing the dashboard stops its timer and is safe.</summary>
	[Fact]
	public async Task Dispose_IsSafe()
	{
		var dashboard = RenderDashboard(TwoTabs(), p => p.Add(x => x.IsRotationEnabled, true));

		var act = () => dashboard.InvokeAsync(() => dashboard.Instance.DisposeAsync().AsTask());

		await act.Should().NotThrowAsync();
	}
}

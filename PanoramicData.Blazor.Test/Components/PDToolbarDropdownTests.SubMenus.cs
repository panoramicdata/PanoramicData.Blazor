using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDToolbarDropdown's submenus: an item with child items shows an arrow and opens them beside it, and choosing a child
/// raises the dropdown's clicks with the child's key.
/// </summary>
public partial class PDToolbarDropdownTests
{
	private static readonly KeyboardInfo CtrlAlt1 = new() { Key = "1", Code = "Digit1", CtrlKey = true, AltKey = true };
	private static readonly KeyboardInfo CtrlAlt2 = new() { Key = "2", Code = "Digit2", CtrlKey = true, AltKey = true };
	private static readonly KeyboardInfo CtrlAlt3 = new() { Key = "3", Code = "Digit3", CtrlKey = true, AltKey = true };

	private static List<MenuItem> RecentItems(string firstKey = "recent:a") =>
	[
		new MenuItem { Key = "open", Text = "Open", IconCssClass = "fas fa-folder" },
		new MenuItem
		{
			Key = "recent",
			Text = "Recent Files",
			IconCssClass = "fas fa-clock",
			Items =
			[
				new MenuItem { Key = firstKey, Text = "1 a.txt", ShortcutKey = ShortcutKey.Create("ctrl-alt-1") },
				new MenuItem { Key = "recent:b", Text = "2 b.txt" }
			]
		}
	];

	private static MenuItem Parent(params MenuItem[] children) => new() { Key = "parent", Text = "Parent", Items = [.. children] };

	/// <summary>An item with child items shows an arrow and its children in a submenu; it can take the focus, others cannot.</summary>
	[Fact]
	public void A_parent_shows_an_arrow_and_its_children_in_a_submenu()
	{
		var component = RenderDropdown(RecentItems());

		var parent = component.FindAll("tr.pddropdownmenuitem-parent").Should().ContainSingle().Subject;
		parent.QuerySelector("td.pddropdownmenuitem-arrowcell span.pddropdownmenuitem-arrow").Should().NotBeNull();
		parent.GetAttribute("tabindex").Should().Be("-1");
		parent.GetAttribute("aria-haspopup").Should().Be("true");
		component.FindAll("div.pddropdownsubmenu.dropdown-menu tr.pddropdownmenuitem").Should().HaveCount(2);
		component.FindAll("tr.pddropdownmenuitem")[0].HasAttribute("tabindex").Should().BeFalse();
	}

	/// <summary>Choosing a child raises Click and ItemClick once each, with the child's key; its parent raises neither.</summary>
	[Fact]
	public async Task Choosing_a_child_raises_Click_and_ItemClick_with_its_key()
	{
		var component = RenderWithItemClick(RecentItems());

		await component.Find(".pddropdownsubmenu tr.pddropdownmenuitem").ClickAsync(new MouseEventArgs());

		_clicks.Should().Equal("recent:a");
		_itemClicks.Select(args => args.Key).Should().Equal("recent:a");
	}

	/// <summary>Clicking an item with a submenu only opens it, so raises no click.</summary>
	[Fact]
	public async Task Clicking_a_parent_raises_nothing()
	{
		var component = RenderWithItemClick(RecentItems());

		await component.Find("tr.pddropdownmenuitem-parent").ClickAsync(new MouseEventArgs());

		_clicks.Should().BeEmpty();
		_itemClicks.Should().BeEmpty();
	}

	/// <summary>A parent with nothing to show, such as no recent files yet, is greyed with its arrow, and opens nothing.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_parent_with_no_visible_child_is_greyed_and_has_no_submenu(bool withHiddenChildren)
	{
		var parent = withHiddenChildren
			? Parent(new MenuItem { Key = "hidden", Text = "Hidden", IsVisible = false }, new MenuItem { IsSeparator = true })
			: Parent();

		var component = RenderDropdown([parent]);

		var row = component.Find("tr.pddropdownmenuitem-parent");
		row.ClassList.Should().Contain("disabled");
		row.HasAttribute("tabindex").Should().BeFalse();
		row.QuerySelector(".pddropdownmenuitem-arrow").Should().NotBeNull();
		component.FindAll(".pddropdownsubmenu").Should().BeEmpty();
	}

	/// <summary>A disabled parent opens nothing.</summary>
	[Fact]
	public void A_disabled_parent_has_no_submenu()
	{
		var parent = Parent(new MenuItem { Key = "child", Text = "Child" });
		parent.IsDisabled = true;

		var component = RenderDropdown([parent]);

		component.Find("tr.pddropdownmenuitem-parent").ClassList.Should().Contain("disabled");
		component.FindAll(".pddropdownsubmenu").Should().BeEmpty();
	}

	/// <summary>A disabled child raises no click.</summary>
	[Fact]
	public async Task A_disabled_child_raises_nothing()
	{
		var component = RenderDropdown([Parent(new MenuItem { Key = "off", Text = "Off", IsDisabled = true })]);

		await component.Find(".pddropdownsubmenu tr.pddropdownmenuitem.disabled").ClickAsync(new MouseEventArgs());

		_clicks.Should().BeEmpty();
	}

	/// <summary>A submenu's item can have its own submenu, and choosing the deepest raises only its key.</summary>
	[Fact]
	public async Task Children_nest_to_any_depth()
	{
		var component = RenderDropdown(
		[
			new MenuItem { Key = "a", Text = "A", Items = [new MenuItem { Key = "b", Text = "B", Items = [new MenuItem { Key = "c", Text = "C" }] }] }
		]);

		component.FindAll("div.pddropdownsubmenu div.pddropdownsubmenu").Should().ContainSingle();
		await component.Find("div.pddropdownsubmenu div.pddropdownsubmenu tr.pddropdownmenuitem").ClickAsync(new MouseEventArgs());

		_clicks.Should().Equal("c");
	}

	/// <summary>A child's shortcut raises its click, unless the child or its parent is disabled.</summary>
	[Fact]
	public void A_childs_shortcut_raises_its_click_unless_it_or_a_parent_is_disabled()
	{
		var disabledParent = Parent(new MenuItem { Key = "under-disabled", Text = "Under", ShortcutKey = ShortcutKey.Create("ctrl-alt-2") });
		disabledParent.IsDisabled = true;
		var component = RenderDropdown(
		[
			disabledParent,
			Parent(
				new MenuItem { Key = "off", Text = "Off", IsDisabled = true, ShortcutKey = ShortcutKey.Create("ctrl-alt-3") },
				new MenuItem { Key = "on", Text = "On", ShortcutKey = ShortcutKey.Create("ctrl-alt-1") })
		]);

		Events.KeyUp(CtrlAlt2);
		Events.KeyUp(CtrlAlt3);
		Events.KeyUp(CtrlAlt1);

		// The shortcuts are dispatched in order, so a click from either disabled item would arrive first.
		component.WaitForAssertion(() => _clicks.Should().Equal("on"), TimeSpan.FromSeconds(10));
	}

	/// <summary>A child's shortcut is registered with the dropdown's, and unregistered when it is disposed.</summary>
	[Fact]
	public void A_childs_shortcut_is_registered_and_unregistered_on_dispose()
	{
		var component = RenderDropdown(RecentItems());

		Events.GetRegisteredShortcuts().Select(s => s.ToString()).Should().Contain(ShortcutKey.Create("ctrl-alt-1").ToString());

		component.Instance.Dispose();

		Events.GetRegisteredShortcuts().Should().BeEmpty();
	}

	/// <summary>
	/// A host that builds its menu afresh on every render, as the studios do for their recent files, gets the new list's
	/// keys from a click and from a shortcut.
	/// </summary>
	[Fact]
	public async Task A_menu_rebuilt_on_each_render_still_opens_files()
	{
		var component = RenderDropdown(RecentItems());

		component.Render(p => p.Add(x => x.Items, RecentItems("recent:c")));
		await component.Find(".pddropdownsubmenu tr.pddropdownmenuitem").ClickAsync(new MouseEventArgs());
		Events.KeyUp(CtrlAlt1);

		component.WaitForAssertion(() => _clicks.Should().Equal("recent:c", "recent:c"), TimeSpan.FromSeconds(10));
	}

	/// <summary>An item's CSS class is added to its row, on a parent and on an ordinary item.</summary>
	[Fact]
	public void CssClass_is_added_to_the_items_row()
	{
		var parent = Parent(new MenuItem { Key = "child", Text = "Child" });
		parent.CssClass = "recent-files";

		var component = RenderDropdown([parent, new MenuItem { Key = "plain", Text = "Plain", CssClass = "plain-item" }]);

		component.Find("tr.pddropdownmenuitem-parent").ClassList.Should().Contain("recent-files");
		component.Find("tr.plain-item").ClassList.Should().Contain("pddropdownmenuitem");
	}

	/// <summary>
	/// A submenu with no shortcuts gives its shortcut column no minimum width, so it is no wider than its items; one with a
	/// shortcut keeps it, as the top-level menu always does.
	/// </summary>
	[Fact]
	public void A_submenu_keeps_a_shortcut_column_width_only_when_it_has_a_shortcut()
	{
		var component = RenderDropdown(
		[
			new MenuItem { Key = "top", Text = "Top" },
			new MenuItem { Key = "plain", Text = "Plain", Items = [new MenuItem { Key = "a", Text = "A" }] },
			new MenuItem { Key = "keyed", Text = "Keyed", Items = [new MenuItem { Key = "b", Text = "B", ShortcutKey = ShortcutKey.Create("ctrl-alt-1") }] }
		]);

		var submenus = component.FindAll(".pddropdownsubmenu");
		submenus[0].QuerySelector("tr.pddropdownmenuitem > td + td")!.ClassList.Should().NotContain("mw-100-px");
		submenus[1].QuerySelector("tr.pddropdownmenuitem > td + td")!.ClassList.Should().Contain("mw-100-px");
		component.FindAll("tr.pddropdownmenuitem")[0].QuerySelector("td + td")!.ClassList.Should().Contain("mw-100-px");
	}

	/// <summary>Each menu keeps an icon space only when one of its own items has an icon.</summary>
	[Fact]
	public void Each_menu_keeps_its_own_icon_space()
	{
		var withIconsAbove = RenderDropdown(RecentItems());
		withIconsAbove.FindAll(".pddropdownmenuitem-icon").Should().HaveCount(2);
		withIconsAbove.FindAll(".pddropdownsubmenu .pddropdownmenuitem-icon").Should().BeEmpty();

		var withIconsBelow = RenderDropdown([Parent(new MenuItem { Key = "a", Text = "A", IconCssClass = "fas fa-file" }, new MenuItem { Key = "b", Text = "B" })]);
		withIconsBelow.FindAll(".pddropdownmenuitem-icon").Should().HaveCount(2);
		withIconsBelow.FindAll(".pddropdownsubmenu .pddropdownmenuitem-icon").Should().HaveCount(2);
	}
}

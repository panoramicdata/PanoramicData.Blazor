using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDToolbarDropdown with menus a host built wrongly: none of them may take the circuit down, or, for a menu that contains
/// itself, the whole server with a stack overflow.
/// </summary>
public partial class PDToolbarDropdownTests
{
	/// <summary>
	/// A menu that contains itself opens once: inside its own submenu it is greyed rather than opening again, and its
	/// shortcuts and disposal finish.
	/// </summary>
	[Fact]
	public void A_menu_that_contains_itself_opens_only_once()
	{
		var loop = new MenuItem { Key = "loop", Text = "Loop", Items = [new MenuItem { Key = "leaf", Text = "Leaf", ShortcutKey = ShortcutKey.Create("ctrl-alt-1") }] };
		loop.Items.Add(loop);

		var component = RenderDropdown([loop]);

		component.FindAll(".pddropdownsubmenu").Should().ContainSingle();
		component.Find(".pddropdownsubmenu tr.pddropdownmenuitem-parent").ClassList.Should().Contain("disabled");
		Events.KeyUp(CtrlAlt1);
		component.WaitForAssertion(() => _clicks.Should().Equal("leaf"), TimeSpan.FromSeconds(10));
		component.Instance.Dispose();
		Events.GetRegisteredShortcuts().Should().BeEmpty();
	}

	/// <summary>
	/// Items that each list the others, as a host reusing one list could build, open each item once on any one path, so
	/// the menu stays small rather than growing to thousands of rows.
	/// </summary>
	[Fact]
	public void Items_that_refer_back_to_their_own_list_open_once_on_any_path()
	{
		List<MenuItem> shared = [];
		string[] keys = ["a", "b", "c"];
		shared.AddRange(keys.Select(key => new MenuItem { Key = key, Text = key.ToUpperInvariant(), Items = shared }));

		var component = RenderDropdown(shared);

		// A, B and C open three submenus; in each, the two not yet on the path open two more, and in those the last opens one
		component.FindAll(".pddropdownsubmenu").Should().HaveCount(15);
	}

	/// <summary>A menu deeper than eight submenus is drawn eight deep, the deepest parent greyed.</summary>
	[Fact]
	public void A_deep_menu_is_drawn_eight_submenus_deep()
	{
		var deepest = new MenuItem { Key = "level-10", Text = "Level 10" };
		for (var level = 9; level >= 0; level--)
		{
			deepest = new MenuItem { Key = $"level-{level}", Text = $"Level {level}", Items = [deepest] };
		}

		var component = RenderDropdown([deepest]);

		component.FindAll(".pddropdownsubmenu").Should().HaveCount(8);
		component.FindAll("tr.pddropdownmenuitem-parent").Last().ClassList.Should().Contain("disabled");
	}

	/// <summary>Null entries in a list, an item with null text and a null list are passed over rather than failing.</summary>
	[Fact]
	public async Task Null_items_and_null_text_do_not_break_the_menu()
	{
		var component = RenderDropdown(
		[
			null!,
			new MenuItem { Key = "untitled", Text = null!, TextTrimming = MenuTextTrimming.End },
			new MenuItem { Key = "untitled-path", Text = null!, TextTrimming = MenuTextTrimming.Path },
			Parent(null!, new MenuItem { Key = "child", Text = "Child", ShortcutKey = ShortcutKey.Create("ctrl-alt-1") })
		]);

		component.FindAll("tr.pddropdownmenuitem").Should().HaveCount(4);
		await component.Find(".pddropdownsubmenu tr.pddropdownmenuitem").ClickAsync(new MouseEventArgs());
		Events.KeyUp(CtrlAlt1);
		component.WaitForAssertion(() => _clicks.Should().Equal("child", "child"), TimeSpan.FromSeconds(10));

		component.Render(p => p.Add(x => x.Items, null!));
		component.FindAll("tr").Should().BeEmpty();
	}
}

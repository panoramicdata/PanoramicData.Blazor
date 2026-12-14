using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards that PDContextMenu's outline is drawn once, by the menu, so no item's state can break it, and that a host can
/// round its corners and give it a shadow while a host that sets neither sees the menu as before.
/// </summary>
public partial class PDContextMenuStyleTests
{
	private const string Stylesheet = "PDContextMenu.razor.css";
	private const string Outline = "1px solid var(--pd-contextmenu-border-color, rgba(0,0,0,.125));";

	private static IEnumerable<string> Lines() => ComponentStylesheet.Read(Stylesheet).Split('\n').Select(line => line.Trim());

	/// <summary>
	/// The menu draws the outline, clips its items to its corners and casts the shadow, all from variables whose defaults
	/// are the original look, under :where() so a host's own rule on the menu, such as a theme's, still wins. It also
	/// takes the menu's text colour, so a border colour given with currentColor resolves once, against that.
	/// </summary>
	[Fact]
	public void The_menu_draws_the_outline_below_a_hosts_rule()
		=> ComponentStylesheet.Declarations(Stylesheet, ":where(.pdcontextmenu)").Should().Equal(
			"overflow: hidden;",
			$"border: {Outline}",
			"border-radius: var(--pd-contextmenu-border-radius, .25rem);",
			"background-color: var(--pd-contextmenu-bg, #fff);",
			"color: var(--pd-contextmenu-color, inherit);",
			"box-shadow: var(--pd-contextmenu-box-shadow, none);");

	/// <summary>Under Bootstrap's dark theme the menu takes the items' dark colours, still below a host's own rule.</summary>
	[Fact]
	public void The_menu_takes_the_dark_colours_below_a_hosts_rule()
		=> ComponentStylesheet.Declarations(Stylesheet, ":where([data-bs-theme=\"dark\"] .pdcontextmenu)").Should().Equal(
			"border-color: var(--pd-contextmenu-border-color, rgba(255, 255, 255, 0.15));",
			"background-color: var(--pd-contextmenu-bg, #2b2f33);",
			"color: var(--pd-contextmenu-color, #e9ecef);");

	/// <summary>
	/// Only the menu draws edges, and the separators their lines; an item drawing its own share of the outline would
	/// show a break wherever its state changes the colour, such as a disabled item's text under currentColor.
	/// </summary>
	[Fact]
	public void Only_the_menu_draws_the_outline()
		=> Lines().Where(line => EdgeRegex().IsMatch(line)).Should().Equal($"border: {Outline}", $"border-bottom: {Outline}");

	/// <summary>
	/// The item the keyboard is on looks as a hovered one does, from the same setting, with an outline from a setting of its
	/// own, transparent by default so it shows only in forced colours; under :focus-visible, so an item a click focuses is
	/// not marked.
	/// </summary>
	[Fact]
	public void The_keyboards_item_looks_hovered_with_an_outline_setting()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdcontextmenuitem:focus-visible").Should().Equal(
			"background-color: var(--pd-contextmenu-hover-bg, #eee);",
			"outline: var(--pd-contextmenu-focus-outline, 2px solid transparent);",
			"outline-offset: -2px;");

	/// <summary>The menu itself, which takes the focus when opened with the pointer, shows no ring, so a mouse user sees it
	/// as before; its items show where the keyboard is.</summary>
	[Fact]
	public void The_menu_itself_shows_no_focus_ring()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdcontextmenu:focus").Should().Equal("outline: none;");

	/// <summary>Under Bootstrap's dark theme the keyboard's item takes the dark hover colour.</summary>
	[Fact]
	public void The_keyboards_item_takes_the_dark_hover_colour()
		=> ComponentStylesheet.Declarations(Stylesheet, "[data-bs-theme=\"dark\"] .pdcontextmenuitem:focus-visible").Should().Equal(
			"background-color: var(--pd-contextmenu-hover-bg, #343a40);");

	/// <summary>
	/// A disabled item takes no pointer, so it cannot be hovered; one with a tooltip takes it, as a browser shows a title
	/// only for an element under the pointer, with the ordinary arrow rather than the hand of an item that can be chosen.
	/// </summary>
	[Fact]
	public void A_disabled_item_takes_the_pointer_only_when_it_has_a_tooltip()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pdcontextmenuitem.disabled").Should().Contain("pointer-events: none;");
		ComponentStylesheet.Declarations(Stylesheet, ".pdcontextmenuitem.disabled[title]").Should().Equal(
			"pointer-events: auto;",
			"cursor: default;");
	}

	/// <summary>A disabled item with a tooltip keeps the menu's background under the pointer, light or dark, as it is not hovered.</summary>
	[Fact]
	public void A_disabled_item_with_a_tooltip_does_not_look_hovered()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pdcontextmenuitem.disabled[title]:hover").Should().Equal(
			"background-color: var(--pd-contextmenu-bg, #fff);");
		ComponentStylesheet.Declarations(Stylesheet, "[data-bs-theme=\"dark\"] .pdcontextmenuitem.disabled[title]:hover").Should().Equal(
			"background-color: var(--pd-contextmenu-bg, #2b2f33);");
	}

	/// <summary>Only the menu has corners; it clips the items to them.</summary>
	[Fact]
	public void Only_the_menu_has_corners()
		=> Lines().Count(line => line.Contains("radius:", StringComparison.Ordinal)).Should().Be(1);

	/// <summary>Only the menu as a whole casts a shadow, not each item.</summary>
	[Fact]
	public void Only_the_menu_casts_a_shadow()
		=> Lines().Count(line => line.StartsWith("box-shadow:", StringComparison.Ordinal)).Should().Be(1);

	// A declaration that draws an edge: border, or one side of it, but not its colour or corners alone
	[GeneratedRegex(@"^border(-(top|right|bottom|left))?:")]
	private static partial Regex EdgeRegex();
}

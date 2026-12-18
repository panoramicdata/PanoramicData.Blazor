using AwesomeAssertions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards that a disabled item of a PDToolbarDropdown menu takes the pointer only when it has a tooltip, so its tooltip
/// shows while one without keeps the pointer behaviour it always had.
/// </summary>
public class PDToolbarDropdownStyleTests
{
	private const string Stylesheet = "PDToolbarDropdown.razor.css";

	/// <summary>
	/// A disabled item takes no pointer; one with a tooltip takes it, as a browser shows a title only for an element under
	/// the pointer, with the ordinary arrow rather than the hand of an item that can be chosen. Its hover colour is already
	/// kept from it.
	/// </summary>
	[Fact]
	public void A_disabled_item_takes_the_pointer_only_when_it_has_a_tooltip()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem.disabled").Should().Contain("pointer-events: none;");
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem.disabled[title]").Should().Equal(
			"pointer-events: auto;",
			"cursor: default;");
		ComponentStylesheet.Rules(Stylesheet).Should().Contain(".pddropdownmenuitem:hover:not(.disabled) {");
	}

	private const string HoverOpen = ".pddropdownmenuitem-parent:not(.disabled):hover > td > .pddropdownsubmenu";
	private const string FocusOpen = ".pddropdownmenuitem-parent:not(.disabled):focus-within > td > .pddropdownsubmenu";

	/// <summary>
	/// A submenu is laid out but hidden until its parent is hovered, after a pause, or focused by a click, at once; it stays
	/// for a moment after the pointer leaves, so a move across another item on the way to it does not close it.
	/// </summary>
	[Fact]
	public void A_submenu_is_hidden_until_its_parent_is_hovered_or_focused()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownsubmenu").Should().Contain(
		[
			"display: block;",
			"position: absolute;",
			"left: 100%;",
			"visibility: hidden;",
			"transition: visibility 0s linear var(--pd-dropdown-submenu-close-delay, 300ms);"
		]);
		ComponentStylesheet.Declarations(Stylesheet, HoverOpen).Should().Equal(
			"visibility: visible;",
			"transition-delay: var(--pd-dropdown-submenu-open-delay, 150ms);");
		ComponentStylesheet.Declarations(Stylesheet, FocusOpen).Should().Equal(
			"visibility: visible;",
			"transition-delay: 0s;");

		// Hovered and focused, the click's "at once" wins
		var rules = ComponentStylesheet.Rules(Stylesheet);
		rules.IndexOf(FocusOpen + " {", StringComparison.Ordinal).Should().BeGreaterThan(rules.IndexOf(HoverOpen + " {", StringComparison.Ordinal));
	}

	/// <summary>
	/// A submenu that would leave the window opens to the left, or upwards. It is placed against its whole row, so on the
	/// left it clears the menu rather than covering it from the arrow's edge.
	/// </summary>
	[Fact]
	public void A_submenu_can_open_to_the_left_or_upwards()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem-parent").Should().Contain("position: relative;");
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem-arrowcell").Should().NotContain("position: relative;");
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownsubmenu-start").Should().Contain(["left: auto;", "right: 100%;"]);
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownsubmenu-up").Should().Contain("top: auto;");
	}

	/// <summary>
	/// Trimmed text stops at the maximum width, or the room beside the window's edge; a path gives up the folders between
	/// before its file name.
	/// </summary>
	[Fact]
	public void Trimmed_text_stops_at_the_maximum_width()
	{
		// The room the script finds for a submenu at the edge of the window caps it further
		const string maxWidth = "max-width: min(var(--pd-dropdown-text-max-width, 32rem), var(--pd-dropdown-submenu-text-room, 100vw));";
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem-trim-end").Should().Contain([maxWidth, "text-overflow: ellipsis;"]);
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem-trim-path").Should().Contain(maxWidth);

		// From no width at all, so it alone gives way until it is gone, and the file name keeps every pixel it needs
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem-path-middle").Should().Contain(["flex: 1 1 0;", "text-overflow: ellipsis;"]);
		ComponentStylesheet.Declarations(Stylesheet, ".pddropdownmenuitem-path-end").Should().Contain("flex: 0 1 auto;");
	}

	/// <summary>
	/// A drop-down's menu clips what lies outside it, to keep its corners round; one holding a submenu must not, or the
	/// submenu beside it is cut away. Every other menu keeps the clipping.
	/// </summary>
	[Fact]
	public void A_menu_with_a_submenu_does_not_clip_it()
	{
		var rules = ComponentStylesheet.AllRules("PDDropDown.razor.css");
		rules.Should().ContainSingle(rule => rule.Selector == ".pd-dropdown .dropdown-menu")
			.Which.Declarations.Should().Contain("overflow: hidden;");
		rules.Should().ContainSingle(rule => rule.Selector == ".pd-dropdown .dropdown-menu:has(.pddropdownsubmenu)")
			.Which.Declarations.Should().Equal("overflow: visible;");
	}

	/// <summary>The stylesheet's first comment names the settings a host can change.</summary>
	[Fact]
	public void The_settings_are_listed_in_the_header()
		=> ComponentStylesheet.Header(Stylesheet).Should().Contain("--pd-dropdown-text-max-width")
			.And.Contain("--pd-dropdown-submenu-open-delay")
			.And.Contain("--pd-dropdown-submenu-close-delay");
}

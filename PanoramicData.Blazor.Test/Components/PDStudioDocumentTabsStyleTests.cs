using AwesomeAssertions;
using System.Text.RegularExpressions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards the document strip's stylesheet for a read-only document's lock: a host can set its colour, size and gap, each
/// defaulting to what the strip already uses, and the lock keeps one size whatever its icon or the pointer does. Also
/// guards the opt-in looks: the filled style, a tab's colour bar, a tab's maximum width and the open tabs list.
/// </summary>
public class PDStudioDocumentTabsStyleTests
{
	private const string Stylesheet = "PDStudioDocumentTabs.razor.css";
	private const string Lock = ".pd-studio-doc-tab-lock";

	/// <summary>The lock's colour reads its variable, falling back to the strip's muted colour.</summary>
	[Fact]
	public void The_lock_colour_reads_its_variable_with_the_strips_muted_colour()
		=> ComponentStylesheet.Declarations(Stylesheet, Lock).Should()
			.Contain("color: var(--pd-studio-doc-tab-lock-color, var(--_pdsd-muted));");

	/// <summary>The lock's size reads its variable, falling back to the size of the icon before the title.</summary>
	[Fact]
	public void The_lock_size_reads_its_variable_with_the_title_icons_size()
	{
		var iconSize = ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-icon")
			.Single(line => line.StartsWith("font-size: ", StringComparison.Ordinal))["font-size: ".Length..^1];

		ComponentStylesheet.Declarations(Stylesheet, Lock).Should()
			.Contain($"font-size: var(--pd-studio-doc-tab-lock-size, {iconSize});");
	}

	/// <summary>The gap before the lock reads its variable, falling back to the gap between the tab's other parts.</summary>
	[Fact]
	public void The_gap_before_the_lock_reads_its_variable_with_the_tabs_own_gap()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab").Should()
			.Contain("--_pdsd-gap: 0.375rem;").And.Contain("gap: var(--_pdsd-gap);");
		ComponentStylesheet.Declarations(Stylesheet, Lock).Should()
			.Contain("margin-left: calc(var(--pd-studio-doc-tab-lock-gap, var(--_pdsd-gap)) - var(--_pdsd-gap));");
	}

	/// <summary>The lock is a box one lock-size square that neither grows nor shrinks, whatever icon is in it.</summary>
	[Fact]
	public void The_lock_is_a_box_of_fixed_size()
		=> ComponentStylesheet.Declarations(Stylesheet, Lock).Should()
			.Contain("flex: 0 0 auto;").And.Contain("width: 1em;").And.Contain("height: 1em;");

	/// <summary>Nothing hides, swaps or resizes the lock on hover or when its tab is chosen, as is done to the dot and ×.</summary>
	[Fact]
	public void No_hover_or_chosen_rule_touches_the_lock()
		=> ComponentStylesheet.Read(Stylesheet).Split('\n')
			.Where(line => line.Contains("lock", StringComparison.Ordinal) && (line.Contains(":hover", StringComparison.Ordinal) || line.Contains(".active", StringComparison.Ordinal)))
			.Should().BeEmpty();

	/// <summary>The lock's text is out of sight but still read, so it is neither display: none nor visibility: hidden.</summary>
	[Fact]
	public void The_locks_text_is_hidden_from_sight_only()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-lock-text").Should()
			.Contain("position: absolute;").And.Contain("clip-path: inset(50%);").And.Contain("overflow: hidden;")
			.And.NotContain("display: none;").And.NotContain("visibility: hidden;");

	private const string Filled = ".pd-studio-doc-tabs-filled";
	private const string FilledTab = ".pd-studio-doc-tabs-filled .pd-studio-doc-tab";
	private const string FilledChosenTab = ".pd-studio-doc-tabs-filled .pd-studio-doc-tab.active";

	/// <summary>The filled strip's shade reads its setting, then the studio's toolbar colour, then Bootstrap's.</summary>
	[Fact]
	public void TheFilledStrip_TakesItsShadeFromItsSetting()
		=> ComponentStylesheet.Declarations(Stylesheet, Filled).Should()
			.Contain("--_pdsd-filled-bg: var(--pd-studio-doc-tab-filled-bg, var(--_pds-toolbar-bg, var(--bs-tertiary-bg, #f8f9fa)));")
			.And.Contain("background-color: var(--_pdsd-filled-bg);");

	/// <summary>The filled chosen tab takes the editor's colour from its setting, with the accent line across its top
	/// rather than under it.</summary>
	[Fact]
	public void TheFilledChosenTab_IsFilled_WithItsLineAcrossTheTop()
	{
		ComponentStylesheet.Declarations(Stylesheet, Filled).Should()
			.Contain("--_pdsd-active-bg: var(--pd-studio-doc-tab-active-bg, var(--_pds-panel-bg, var(--bs-body-bg, #fff)));");
		var chosen = ComponentStylesheet.Declarations(Stylesheet, FilledChosenTab);
		chosen.Should().Contain("background-color: var(--_pdsd-active-bg);")
			.And.Contain("box-shadow: inset 0 2px 0 var(--_pdsd-underline-color);");
		chosen.Should().NotContain(line => line.Contains("inset 0 -2px", StringComparison.Ordinal));
	}

	/// <summary>
	/// The filled strip draws its bottom line inside itself, where the tabs reach, so the chosen tab's own colour covers it
	/// and the tab joins the editor; every other tab keeps the line, whatever its colour on hover.
	/// </summary>
	[Fact]
	public void TheFilledChosenTab_HasNoLineBeneathIt()
	{
		ComponentStylesheet.Declarations(Stylesheet, Filled).Should()
			.Contain("border-bottom: none;").And.Contain("box-shadow: inset 0 -1px 0 var(--_pdsd-border-color);");
		ComponentStylesheet.Declarations(Stylesheet, FilledTab).Should()
			.Contain("box-shadow: inset 0 -1px 0 var(--_pdsd-border-color);");
		ComponentStylesheet.Declarations(Stylesheet, FilledChosenTab).Should()
			.ContainSingle(line => line.StartsWith("box-shadow: ", StringComparison.Ordinal))
			.Which.Should().NotContain("-1px").And.NotContain("-2px");
	}

	/// <summary>An unchosen filled tab takes its setting on hover, by default halfway to the chosen tab's colour; the
	/// chosen tab does not change.</summary>
	[Fact]
	public void AFilledUnchosenTab_OnHover_TakesItsSetting()
	{
		ComponentStylesheet.Declarations(Stylesheet, Filled).Should().Contain(
			"--_pdsd-filled-hover-bg: var(--pd-studio-doc-tab-filled-hover-bg, color-mix(in srgb, var(--_pdsd-filled-bg), var(--_pdsd-active-bg)));");
		ComponentStylesheet.Declarations(Stylesheet, FilledTab + ":not(.active):hover").Should()
			.Contain("background-color: var(--_pdsd-filled-hover-bg);");
		ComponentStylesheet.AllRules(Stylesheet)
			.Where(rule => rule.Selector.Contains(":hover", StringComparison.Ordinal)
				&& rule.Declarations.Any(line => line.StartsWith("background", StringComparison.Ordinal)))
			.Select(rule => rule.Selector)
			.Should().NotContain(selector => Regex.IsMatch(selector, @"\.pd-studio-doc-tab(\.active)?:hover"));
	}

	/// <summary>
	/// The arrows, the list's button and + have no background of their own but on hover, so on a filled strip they sit on
	/// its shade, as its empty space does.
	/// </summary>
	[Fact]
	public void TheFilledStrip_ArrowsListAndAdd_SitOnTheStripsShade()
	{
		var buttons = ComponentStylesheet.AllRules(Stylesheet)
			.Where(rule => Regex.IsMatch(rule.Selector, @"\.pd-studio-doc-tabs-(arrow|add|list)(?![\w-])"))
			.ToList();

		buttons.Select(rule => rule.Selector).Should()
			.Contain(selector => selector.Contains(".pd-studio-doc-tabs-arrow", StringComparison.Ordinal))
			.And.Contain(selector => selector.Contains(".pd-studio-doc-tabs-add", StringComparison.Ordinal))
			.And.Contain(selector => Regex.IsMatch(selector, @"\.pd-studio-doc-tabs-list(?![\w-])"));
		buttons.Where(rule => !rule.Selector.Contains(":hover", StringComparison.Ordinal))
			.SelectMany(rule => rule.Declarations)
			.Where(line => line.StartsWith("background", StringComparison.Ordinal))
			.Should().OnlyContain(line => line == "background: none;" || line == "background-color: transparent;");
		ComponentStylesheet.AllRules(Stylesheet)
			.Where(rule => rule.Selector is ".pd-studio-doc-tabs-scroller" or ".pd-studio-doc-tabs-space")
			.SelectMany(rule => rule.Declarations)
			.Should().NotContain(line => line.StartsWith("background", StringComparison.Ordinal));
	}

	/// <summary>
	/// A tab's colour bar takes its colour and width from settings a host's class on the tab can set, and with no colour
	/// set shows nothing; it sits at the tab's left, out of the way of the tab's own parts and of the pointer.
	/// </summary>
	[Fact]
	public void TheBar_TakesItsColourFromItsSetting_AndShowsNothingWithout()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab").Should().Contain("position: relative;");
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab::before").Should()
			.Contain("content: \"\";").And.Contain("position: absolute;").And.Contain("left: 0;")
			.And.Contain("width: var(--pd-studio-doc-tab-bar-width, 3px);")
			.And.Contain("background-color: var(--pd-studio-doc-tab-bar-color, transparent);")
			.And.Contain("pointer-events: none;");
	}

	/// <summary>On the filled chosen tab the bar runs from the line across its top to its foot.</summary>
	[Fact]
	public void TheBar_OnTheFilledChosenTab_MeetsItsTopLine()
		=> ComponentStylesheet.Declarations(Stylesheet, FilledChosenTab + "::before").Should()
			.Contain("top: 2px;").And.Contain("bottom: 0;");

	/// <summary>A tab is no wider than its setting, which by default sets no limit.</summary>
	[Fact]
	public void ATab_IsNoWiderThanItsSetting()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab").Should()
			.Contain("max-width: var(--pd-studio-doc-tab-max-width, none);");

	/// <summary>A title too long for its tab can shrink, and ends in an ellipsis rather than spilling over.</summary>
	[Fact]
	public void ALongTitle_EndsInAnEllipsis()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-title").Should()
			.Contain("min-width: 0;").And.Contain("overflow: hidden;").And.Contain("text-overflow: ellipsis;");

	/// <summary>A folder hint shrinks as the title does, so a long one cannot push the tab's other parts out of it.</summary>
	[Fact]
	public void ALongFolderHint_EndsInAnEllipsis()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-folder").Should()
			.Contain("min-width: 0;").And.Contain("overflow: hidden;").And.Contain("text-overflow: ellipsis;");

	/// <summary>
	/// In a tab, or a list entry, too narrow for both, the folder hint gives way first: it starts from nothing and grows
	/// only into the room the title leaves, up to its own width, so the title, which keeps the default flex, ends in an
	/// ellipsis only once the hint has gone. Shrink weights alone are not enough: the title would still take a sliver of
	/// the squeeze, and any overflow at all shows its ellipsis.
	/// </summary>
	[Fact]
	public void ATabsFolderHint_GivesWayBeforeItsTitle()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-folder").Should()
			.Contain("flex: 1 1 0;").And.Contain("min-width: 0;").And.Contain("max-width: max-content;");
		foreach (var title in new[] { ".pd-studio-doc-tab-title", ".pd-studio-doc-tabs-list-title" })
		{
			ComponentStylesheet.Declarations(Stylesheet, title).Should()
				.NotContain(line => line.StartsWith("flex", StringComparison.Ordinal), "{0} keeps the default flex-shrink of 1", title);
		}
	}

	/// <summary>The box an untitled tab is renamed in can shrink to fit a narrow tab.</summary>
	[Fact]
	public void TheRenameBox_ShrinksWithItsTab()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-rename").Should().Contain("min-width: 0;");

	/// <summary>The icon, the lock, the dot and the close slot, with its unsaved dot and ×, keep their size in a tab too
	/// narrow for its title.</summary>
	/// <param name="selector">The part's rule.</param>
	[Theory]
	[InlineData(".pd-studio-doc-tab-icon")]
	[InlineData(Lock)]
	[InlineData(".pd-studio-doc-tab-dot")]
	[InlineData(".pd-studio-doc-tab-close-slot")]
	[InlineData(".pd-studio-doc-tab-unsaved-dot")]
	public void TheIconLockDotAndClose_NeverShrink(string selector)
		=> ComponentStylesheet.Declarations(Stylesheet, selector).Should().Contain("flex: 0 0 auto;");

	/// <summary>
	/// The open tabs list hangs from the strip's right end, above the editor, scrolling past its maximum height; a backdrop
	/// under it, over the rest of the page, takes the click that closes it.
	/// </summary>
	[Fact]
	public void TheList_HangsFromTheStrip_AboveTheEditor()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-with-list").Should().Contain("position: relative;");
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-menu").Should()
			.Contain("position: absolute;").And.Contain("top: 100%;").And.Contain("right: 0;")
			.And.Contain("max-height: var(--pd-studio-doc-tab-list-max-height, 20rem);").And.Contain("overflow-y: auto;")
			.And.Contain("z-index: var(--pd-contextmenu-z-index, 1000);");
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-backdrop").Should()
			.Contain("position: fixed;").And.Contain("inset: 0;").And.Contain("z-index: calc(var(--pd-contextmenu-z-index, 1000) - 1);");
	}

	/// <summary>
	/// The open tabs list takes PDContextMenu's own settings, with PDContextMenu's own defaults in light and dark, so a host
	/// that styles its menus styles the list too: every declaration here is read from PDContextMenu's stylesheet. The list
	/// has no disabled entries; its muted text, the folder hint, takes the menu's disabled colour.
	/// </summary>
	[Fact]
	public void TheList_IsStyledByTheContextMenusSettings()
	{
		const string menu = "PDContextMenu.razor.css";
		const string dark = "[data-bs-theme=\"dark\"] ";
		var outline = ComponentStylesheet.Declarations(menu, ":where(.pdcontextmenu)")
			.Where(line => line.Contains("var(--pd-contextmenu-", StringComparison.Ordinal)).ToList();
		outline.Should().HaveCount(5, "the menu's border, corners, colours and shadow are its settings");

		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-menu").Should().Contain(outline)
			.And.Contain(ComponentStylesheet.Declarations(menu, ".pdcontextmenu").Single(line => line.StartsWith("z-index: ", StringComparison.Ordinal)));
		ComponentStylesheet.Declarations(Stylesheet, dark + ".pd-studio-doc-tabs-list-menu").Should()
			.Equal(ComponentStylesheet.Declarations(menu, $":where({dark}.pdcontextmenu)"));
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-entry:hover").Should()
			.Contain(ComponentStylesheet.Declarations(menu, ".pdcontextmenuitem:hover"));
		ComponentStylesheet.Declarations(Stylesheet, dark + ".pd-studio-doc-tabs-list-entry:hover").Should()
			.Contain(ComponentStylesheet.Declarations(menu, dark + ".pdcontextmenuitem:hover"));
		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-menu .pd-studio-doc-tab-folder").Should()
			.Contain(ComponentStylesheet.Declarations(menu, ".pdcontextmenuitem.disabled").Single(line => line.StartsWith("color: ", StringComparison.Ordinal)));
	}

	/// <summary>
	/// The unsaved dot's slot in a list entry is exactly the dot's width and never grows or shrinks, so an entry with no dot
	/// is as wide at its end as one with, and the locks before the slots line up.
	/// </summary>
	[Fact]
	public void TheListsDotSlot_IsTheDotsWidth_AndNeverChanges()
	{
		var dotWidth = ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-unsaved-dot")
			.Single(line => line.StartsWith("width: ", StringComparison.Ordinal));

		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-dot-slot").Should()
			.Contain("flex: 0 0 auto;").And.Contain(dotWidth).And.Contain("display: inline-flex;");
	}

	/// <summary>An untitled tab's entry in the list is in italics, as its tab is.</summary>
	[Fact]
	public void TheList_ShowsAnUntitledTitleInItalics()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-entry-untitled .pd-studio-doc-tabs-list-title").Should()
			.Contain("font-style: italic;");

	/// <summary>
	/// With ShowRunningOnArrowsAndList, the arrow hiding the running document pulses as the running tab's dot does, in the
	/// same colour setting and rhythm, at its top left: apart from the unsaved dot at its top right, and the same size.
	/// </summary>
	[Fact]
	public void ARunningArrow_PulsesAsTheRunningTabDoes_AtItsTopLeft()
	{
		var tabPulse = ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-dot-running");
		var unsaved = ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-arrow-unsaved::after");
		var running = ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-arrow-running::before");

		tabPulse.Should().Contain("color: var(--_pdsd-running-color);");
		unsaved.Should().Contain("top: 0.125rem;").And.Contain("right: 0.125rem;");
		running.Should().Contain("content: \"\";").And.Contain("position: absolute;")
			.And.Contain("top: 0.125rem;").And.Contain("left: 0.125rem;").And.Contain("border-radius: 50%;")
			.And.Contain("background-color: var(--_pdsd-running-color);")
			.And.Contain(tabPulse.Single(line => line.StartsWith("animation: ", StringComparison.Ordinal)))
			.And.Contain(unsaved.Single(line => line.StartsWith("width: ", StringComparison.Ordinal)))
			.And.Contain(unsaved.Single(line => line.StartsWith("height: ", StringComparison.Ordinal)));
	}

	/// <summary>Where the browser asks for less motion, the arrow's pulse stops, as the running tab's does.</summary>
	[Fact]
	public void ReducedMotion_StopsTheArrowsPulse_AsItStopsTheTabs()
	{
		var reduced = Regex.Match(ComponentStylesheet.Rules(Stylesheet), @"@media \(prefers-reduced-motion: reduce\) \{((?:[^{}]*\{[^{}]*\})*)[^{}]*\}");
		reduced.Success.Should().BeTrue();

		var stopped = Regex.Matches(reduced.Groups[1].Value, @"([^{}]+)\{([^{}]*animation: none;[^{}]*)\}")
			.SelectMany(rule => rule.Groups[1].Value.Split(',').Select(selector => selector.Trim()))
			.ToList();
		stopped.Should().Contain(".pd-studio-doc-tab-dot-running").And.Contain(".pd-studio-doc-tabs-arrow-running::before");
	}

	/// <summary>
	/// The pulse's slot in a list entry is exactly the running dot's width and never grows or shrinks, so the titles after it
	/// line up whichever entry runs.
	/// </summary>
	[Fact]
	public void TheListsRunningSlot_IsTheRunningDotsWidth_AndNeverChanges()
	{
		var dotWidth = ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tab-dot-running")
			.Single(line => line.StartsWith("width: ", StringComparison.Ordinal));

		ComponentStylesheet.Declarations(Stylesheet, ".pd-studio-doc-tabs-list-running-slot").Should()
			.Contain("flex: 0 0 auto;").And.Contain(dotWidth).And.Contain("display: inline-flex;");
	}

	/// <summary>What a screen reader reads for a running entry is out of sight but still read, as the lock's text is.</summary>
	[Fact]
	public void TheListsRunningText_IsHiddenFromSightOnly()
		=> ComponentStylesheet.AllRules(Stylesheet)
			.Single(rule => rule.Selector.Split(',').Select(selector => selector.Trim()).Contains(".pd-studio-doc-tabs-list-running-text"))
			.Declarations.Should().Contain("position: absolute;").And.Contain("clip-path: inset(50%);").And.Contain("overflow: hidden;")
			.And.NotContain("display: none;").And.NotContain("visibility: hidden;");

	/// <summary>Each setting added for the tabs' look is listed in the stylesheet's header and read by its rules.</summary>
	/// <param name="setting">The setting's name.</param>
	[Theory]
	[InlineData("--pd-studio-doc-tab-filled-bg")]
	[InlineData("--pd-studio-doc-tab-active-bg")]
	[InlineData("--pd-studio-doc-tab-filled-hover-bg")]
	[InlineData("--pd-studio-doc-tab-bar-color")]
	[InlineData("--pd-studio-doc-tab-bar-width")]
	[InlineData("--pd-studio-doc-tab-max-width")]
	[InlineData("--pd-studio-doc-tab-list-max-height")]
	public void EveryNewSetting_IsListedInTheHeader(string setting)
	{
		ComponentStylesheet.Header(Stylesheet).Should().Contain($"   {setting} ");
		ComponentStylesheet.Rules(Stylesheet).Should().Contain($"var({setting},");
	}
}

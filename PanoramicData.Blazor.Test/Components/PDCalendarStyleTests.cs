using AwesomeAssertions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards how the week view of <see cref="PDCalendar{TItem}"/> is drawn: an item's name before its time, the line for the
/// current time behind the items, and default colours from the page's theme rather than the operating system's.
/// </summary>
public class PDCalendarStyleTests
{
	private const string Stylesheet = "PDCalendar.razor.css";

	/// <summary>In a short item the name keeps its height and the time gives way.</summary>
	[Fact]
	public void AnItemsName_KeepsItsHeight()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-column .pdcal-item-title").Should().Equal(
			"flex: none;",
			"order: -1;",
			"max-height: 100%;");

	/// <summary>What the host draws in an item is cut off where there is no room, rather than each line being squashed.</summary>
	[Fact]
	public void TheHostsContent_IsNotSquashed()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-column .pdcal-item ::deep > :not(.pdcal-item-time)").Should().Contain("flex-shrink: 0;");

	/// <summary>The line for the current time runs behind the items, and its dot stays in front to mark the time.</summary>
	[Fact]
	public void TheCurrentTime_IsDrawnBehindTheItems()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-now").Should().NotContain(line => line.StartsWith("z-index", StringComparison.Ordinal));
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-column .pdcal-item").Should().Contain("z-index: 1;");
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-now::before").Should().Contain("z-index: 2;");
	}

	/// <summary>A selected item is outlined inside its own edges, where its neighbours cannot cover any side.</summary>
	[Fact]
	public void ASelectedItem_IsOutlinedInsideItsEdges()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-column .pdcal-item-selected").Should().Contain("outline-offset: -2px;");

	/// <summary>The highlighted hour is outlined over the items, and a click passes through the outline to them.</summary>
	[Fact]
	public void TheHighlightedHour_IsOutlinedOverTheItems()
		=> ComponentStylesheet.AllRules(Stylesheet).Should().ContainSingle(rule => rule.Selector == ".pdcal-week:focus .pdcal-slot.pdcal-focused::after")
			.Which.Declarations.Should().Contain("z-index: 2;").And.Contain("pointer-events: none;");

	/// <summary>The host can set the height of the headings, which the items and the scrolling both follow.</summary>
	[Fact]
	public void TheHeightOfTheHeadings_CanBeSet()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-scroll").Should().Contain("--pdcal-header-height: var(--pd-calendar-header-height, 3.25rem);");
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-scroll").Should().Contain("--pdcal-top-height: calc(var(--pdcal-header-height) + var(--pdcal-all-day-height));");
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-week-items").Should().Contain("inset: var(--pdcal-top-height) 0 0 var(--pdcal-axis-width);");
	}

	/// <summary>The host can set the colour of an hour, at the weekend too, and what it draws there cannot make the hour taller.</summary>
	[Fact]
	public void AnHour_CanBeColoured_AndKeepsItsHeight()
	{
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-slot").Should().Contain("background-color: var(--pd-calendar-slot-bg, transparent);").And.Contain("overflow: hidden;");
		ComponentStylesheet.Declarations(Stylesheet, ".pdcal-slot.pdcal-weekend").Should().Contain("background-color: var(--pd-calendar-slot-bg, var(--pd-calendar-weekend));");
	}

	/// <summary>No rule asks for the operating system's theme, which can differ from the page's.</summary>
	[Fact]
	public void DefaultColours_DoNotAskTheOperatingSystem()
		=> ComponentStylesheet.Rules(Stylesheet).Should().NotContain("prefers-color-scheme");
}

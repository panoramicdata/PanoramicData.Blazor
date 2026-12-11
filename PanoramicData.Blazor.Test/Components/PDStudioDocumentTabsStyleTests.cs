using AwesomeAssertions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards the document strip's stylesheet for a read-only document's lock: a host can set its colour, size and gap, each
/// defaulting to what the strip already uses, and the lock keeps one size whatever its icon or the pointer does.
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
}

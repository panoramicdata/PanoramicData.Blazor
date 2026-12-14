using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards the look of the node a right-click marked as the target of a context menu: an outline and a background, each
/// from a variable a host can set, defaulting to the host's Bootstrap primary colour (--bs-primary, which Bootstrap 5.1
/// has too), lightened on a dark page so it still reads, and no background over a selected node.
/// </summary>
public partial class PDTreeNodeStyleTests
{
	private const string Stylesheet = "PDTreeNode.razor.css";
	private const string Primary = "var(--bs-primary, #0d6efd)";

	/// <summary>The marked node has an outline from --pd-tree-menu-target-outline, in the primary colour, drawn just
	/// inside its edges.</summary>
	[Fact]
	public void The_marked_node_has_an_outline_setting()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdtreenode .pdtreenode_content.menu-target").Should().Equal(
			$"outline: var(--pd-tree-menu-target-outline, 1px solid {Primary});",
			"outline-offset: -1px;");

	/// <summary>A marked node that is not selected has a background from --pd-tree-menu-target-bg, a tint of the primary
	/// colour; a selected one keeps the selection's.</summary>
	[Fact]
	public void The_marked_node_has_a_background_setting_unless_selected()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdtreenode .pdtreenode_content.menu-target:not(.selected)").Should().Equal(
			$"background-color: var(--pd-tree-menu-target-bg, color-mix(in srgb, {Primary} 10%, transparent));");

	/// <summary>Under Bootstrap's dark theme the same settings default to the primary colour lightened, which reads on a
	/// dark page, and a stronger tint.</summary>
	[Fact]
	public void The_mark_takes_lighter_defaults_in_the_dark_theme()
	{
		ComponentStylesheet.Declarations(Stylesheet, ":where([data-bs-theme=\"dark\"]) .pdtreenode .pdtreenode_content.menu-target").Should().Equal(
			$"outline: var(--pd-tree-menu-target-outline, 1px solid color-mix(in srgb, {Primary} 60%, white));");
		ComponentStylesheet.Declarations(Stylesheet, ":where([data-bs-theme=\"dark\"]) .pdtreenode .pdtreenode_content.menu-target:not(.selected)").Should().Equal(
			$"background-color: var(--pd-tree-menu-target-bg, color-mix(in srgb, {Primary} 25%, transparent));");
	}

	/// <summary>The mark uses no Bootstrap 5.3 variable such as the subtle colours, so it looks right on Bootstrap 5.1 too,
	/// and forces nothing, so a host's own rule can always change it.</summary>
	[Fact]
	public void The_mark_needs_only_bs_primary_and_forces_nothing()
	{
		var declarations = ComponentStylesheet.AllRules(Stylesheet)
			.Where(rule => rule.Selector.Contains("menu-target", StringComparison.Ordinal))
			.SelectMany(rule => rule.Declarations)
			.ToList();

		declarations.Should().NotBeEmpty().And.NotContain(declaration => declaration.Contains("!important", StringComparison.Ordinal));
		declarations.SelectMany(declaration => BootstrapVariableRegex().Matches(declaration).Select(match => match.Value))
			.Distinct().Should().Equal("--bs-primary");
	}

	[GeneratedRegex(@"--bs-[a-z-]+")]
	private static partial Regex BootstrapVariableRegex();
}

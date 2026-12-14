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
}

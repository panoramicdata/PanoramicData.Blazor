using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Every gesture on the strip raises its event, and the host decides what it does.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	/// <summary>Clicking a tab chooses its document.</summary>
	[Fact]
	public void Clicking_a_tab_chooses_its_document()
	{
		var chosen = new List<string>();
		var component = RenderStrip(_three, p => p.Add(x => x.Chosen, key => chosen.Add(key)));

		TabOf(component, "c").Click();

		chosen.Should().Equal("c");
	}

	/// <summary>A tab's × asks to close its document, and does not choose it on the way.</summary>
	[Fact]
	public void A_tabs_close_button_asks_to_close_its_document_without_choosing_it()
	{
		var chosen = new List<string>();
		var closing = new List<string>();
		var component = RenderStrip(_three, p => p
			.Add(x => x.Chosen, key => chosen.Add(key))
			.Add(x => x.CloseRequested, key => closing.Add(key)));

		TabOf(component, "b").QuerySelector(".pd-studio-doc-tab-close")!.Click();

		closing.Should().Equal("b");
		chosen.Should().BeEmpty();
	}

	/// <summary>A middle-click, which the strip's script passes on, asks to close the document.</summary>
	[Fact]
	public async Task A_middle_click_asks_to_close_the_document()
	{
		var closing = new List<string>();
		var component = RenderStrip(_three, p => p.Add(x => x.CloseRequested, key => closing.Add(key)));

		await component.InvokeAsync(() => component.Instance.OnMiddleClickAsync("b"));

		closing.Should().Equal("b");
	}

	/// <summary>+ and a double-click on the strip's empty space each ask for a new document; one on a title does not.</summary>
	[Fact]
	public void Plus_and_a_double_click_on_empty_strip_space_ask_for_a_new_document()
	{
		var added = 0;
		var component = RenderStrip(_three, p => p.Add(x => x.AddRequested, () => added++));

		component.Find(".pd-studio-doc-tabs-add").Click();
		component.Find(".pd-studio-doc-tabs-space").DoubleClick();
		TabOf(component, "a").QuerySelector(".pd-studio-doc-tab-title")!.DoubleClick();

		added.Should().Be(2);
		var plus = component.Find(".pd-studio-doc-tabs-add");
		plus.GetAttribute("title").Should().Be("New Tab");
		plus.HasAttribute("disabled").Should().BeFalse();
		plus.HasAttribute("aria-disabled").Should().BeFalse();
	}

	/// <summary>While the host refuses new documents, + is disabled with the reason as its tooltip, and neither it nor a
	/// double-click on the strip's empty space asks for one.</summary>
	[Fact]
	public void A_refusal_disables_plus_with_its_reason_and_nothing_asks_for_a_new_document()
	{
		const string refusal = "You have 3 tabs open. Close one to open another.";
		var added = 0;
		var component = RenderStrip(_three, p => p.Add(x => x.AddRequested, () => added++).Add(x => x.AddRefusal, refusal));

		var plus = component.Find(".pd-studio-doc-tabs-add");
		plus.HasAttribute("disabled").Should().BeTrue();
		plus.GetAttribute("aria-disabled").Should().Be("true");
		plus.GetAttribute("title").Should().Be(refusal);
		plus.GetAttribute("aria-label").Should().Be(refusal);
		plus.Click();
		component.Find(".pd-studio-doc-tabs-space").DoubleClick();

		added.Should().Be(0);
	}

	/// <summary>Once the refusal is withdrawn, or when it is blank, + and a double-click on empty strip space ask again.</summary>
	[Theory]
	[InlineData(null)]
	[InlineData(" ")]
	public void Withdrawing_the_refusal_lets_plus_and_a_double_click_ask_again(string? withdrawn)
	{
		var added = 0;
		var component = RenderStrip(_three, p => p.Add(x => x.AddRequested, () => added++).Add(x => x.AddRefusal, "Refused"));

		component.Render(p => p.Add(x => x.AddRefusal, withdrawn));
		component.Find(".pd-studio-doc-tabs-add").Click();
		component.Find(".pd-studio-doc-tabs-space").DoubleClick();

		added.Should().Be(2);
		var plus = component.Find(".pd-studio-doc-tabs-add");
		plus.HasAttribute("disabled").Should().BeFalse();
		plus.HasAttribute("aria-disabled").Should().BeFalse();
		plus.GetAttribute("title").Should().Be("New Tab");
	}

	/// <summary>Dragging a tab onto another asks to move its document to that one's place.</summary>
	[Fact]
	public void Dragging_a_tab_onto_another_moves_it_to_that_place()
	{
		var moves = new List<PDStudioDocumentMovedEventArgs>();
		var component = RenderStrip(_three, p => p.Add(x => x.Moved, move => moves.Add(move)));

		TabOf(component, "a").DragStart();
		TabOf(component, "c").Drop();

		moves.Should().Equal(new PDStudioDocumentMovedEventArgs("a", 2));
	}

	/// <summary>A tab dropped on itself, or a drop after the drag ended elsewhere, moves nothing.</summary>
	[Fact]
	public void A_drop_on_itself_or_after_the_drag_ended_moves_nothing()
	{
		var moves = new List<PDStudioDocumentMovedEventArgs>();
		var component = RenderStrip(_three, p => p.Add(x => x.Moved, move => moves.Add(move)));

		TabOf(component, "b").DragStart();
		TabOf(component, "b").Drop();
		TabOf(component, "a").DragStart();
		TabOf(component, "a").DragEnd();
		TabOf(component, "c").Drop();

		moves.Should().BeEmpty();
	}

	/// <summary>A right-click reports the document and where it was; the browser's own menu is held back only while
	/// someone listens.</summary>
	[Fact]
	public void A_right_click_reports_its_position_and_holds_back_the_browsers_menu_only_while_bound()
	{
		var menus = new List<PDStudioDocumentContextMenuEventArgs>();
		var unbound = RenderStrip(_three);
		var bound = RenderStrip(_three, p => p.Add(x => x.ContextMenu, menu => menus.Add(menu)));

		TabOf(bound, "b").ContextMenu(new MouseEventArgs { ClientX = 120, ClientY = 40 });

		menus.Should().Equal(new PDStudioDocumentContextMenuEventArgs("b", 120, 40));
		TabOf(bound, "b").HasAttribute("blazor:oncontextmenu:preventdefault").Should().BeTrue();
		TabOf(unbound, "b").HasAttribute("blazor:oncontextmenu:preventdefault").Should().BeFalse();
	}

	/// <summary>The arrow keys choose the neighbour, Home and End the first and last, Enter and Space the tab itself.</summary>
	[Theory]
	[InlineData("b", "ArrowLeft", "a")]
	[InlineData("b", "ArrowRight", "c")]
	[InlineData("b", "Home", "a")]
	[InlineData("b", "End", "c")]
	[InlineData("b", "Enter", "b")]
	[InlineData("b", " ", "b")]
	[InlineData("a", "ArrowLeft", null)]
	[InlineData("c", "ArrowRight", null)]
	[InlineData("b", "x", null)]
	public void The_keyboard_chooses_a_neighbour_or_an_end(string from, string key, string? expected)
	{
		var chosen = new List<string>();
		var component = RenderStrip(_three, p => p.Add(x => x.ChosenKey, from).Add(x => x.Chosen, k => chosen.Add(k)));

		TabOf(component, from).KeyDown(new KeyboardEventArgs { Key = key });

		string[] expectedKeys = expected is null ? [] : [expected];
		chosen.Should().Equal(expectedKeys);
	}

	/// <summary>A tab chosen from the keyboard takes the focus once it is chosen; one chosen by a click does not.</summary>
	[Fact]
	public void A_tab_chosen_from_the_keyboard_takes_the_focus()
	{
		var component = RenderStrip(_three, p => p.Add(x => x.ChosenKey, "b"));

		TabOf(component, "b").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
		component.Render(p => p.Add(x => x.ChosenKey, "c"));
		TabOf(component, "c").Click();
		component.Render(p => p.Add(x => x.ChosenKey, "a"));

		ArgumentsOf("reveal").Select(arguments => (arguments[1], arguments[2])).Should().Equal(("b", false), ("c", true), ("a", false));
	}
}

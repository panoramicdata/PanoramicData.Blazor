using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDToolbarDropdown's ItemClick: raised for the same item clicks as Click, straight after it, with the mouse state, so a
/// host can tell whether Ctrl, Shift or the Meta key was held.
/// </summary>
public partial class PDToolbarDropdownTests
{
	private readonly List<KeyedEventArgs<MouseEventArgs>> _itemClicks = [];

	// The keys Click had raised when each ItemClick arrived
	private readonly List<string[]> _clicksBeforeItemClick = [];

	private IRenderedComponent<PDToolbarDropdown> RenderWithItemClick(List<MenuItem> items, Action<ComponentParameterCollectionBuilder<PDToolbarDropdown>>? configure = null)
		=> RenderDropdown(items, parameters =>
		{
			parameters.Add(p => p.ItemClick, args =>
			{
				_itemClicks.Add(args);
				_clicksBeforeItemClick.Add([.. _clicks]);
			});
			configure?.Invoke(parameters);
		});

	/// <summary>
	/// A click raises ItemClick after Click, with the same key, or the text without accelerator markers when the item has no
	/// key, and the click's mouse state.
	/// </summary>
	[Fact]
	public async Task A_click_raises_ItemClick_after_Click_with_the_key_and_the_mouse_state()
	{
		var component = RenderWithItemClick(StandardItems());

		await component.FindAll("tr.pddropdownmenuitem")[0].ClickAsync(new MouseEventArgs { CtrlKey = true, MetaKey = true });
		await component.FindAll("tr.pddropdownmenuitem")[1].ClickAsync(new MouseEventArgs { ShiftKey = true });

		_clicks.Should().Equal("open", "Save As");
		_itemClicks.Select(args => args.Key).Should().Equal("open", "Save As");
		_itemClicks[0].Args.CtrlKey.Should().BeTrue();
		_itemClicks[0].Args.MetaKey.Should().BeTrue();
		_itemClicks[0].Args.ShiftKey.Should().BeFalse();
		_itemClicks[1].Args.ShiftKey.Should().BeTrue();
		_itemClicks[1].Args.CtrlKey.Should().BeFalse();
		_clicksBeforeItemClick[0].Should().Equal("open");
		_clicksBeforeItemClick[1].Should().Equal("open", "Save As");
	}

	/// <summary>An item chosen by its shortcut key raises ItemClick too, with a new mouse state, as no mouse was used.</summary>
	[Fact]
	public void A_shortcut_raises_ItemClick_with_a_new_mouse_state()
	{
		var component = RenderWithItemClick(StandardItems());

		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });

		component.WaitForAssertion(() => _itemClicks.Should().ContainSingle());
		_itemClicks[0].Key.Should().Be("open");
		_itemClicks[0].Args.Should().BeEquivalentTo(new MouseEventArgs());
		_clicks.Should().Equal("open");
	}

	/// <summary>Neither a disabled item nor any item of a disabled dropdown raises ItemClick, clicked or by shortcut.</summary>
	[Fact]
	public async Task A_disabled_item_or_dropdown_raises_no_ItemClick()
	{
		var component = RenderWithItemClick(
		[
			new MenuItem { Key = "off", Text = "Off", IsDisabled = true, ShortcutKey = ShortcutKey.Create("ctrl-q") },
			new MenuItem { Key = "open", Text = "Open", ShortcutKey = ShortcutKey.Create("ctrl-o") }
		]);

		await component.Find("tr.pddropdownmenuitem.disabled").ClickAsync(new MouseEventArgs { CtrlKey = true });
		Events.KeyUp(new KeyboardInfo { Key = "q", Code = "KeyQ", CtrlKey = true });
		component.Render(p => p.Add(x => x.IsEnabled, false));
		await component.FindAll("tr.pddropdownmenuitem")[1].ClickAsync(new MouseEventArgs());
		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });
		await DrainAsync(component);

		_itemClicks.Should().BeEmpty();
		_clicks.Should().BeEmpty();
	}

	/// <summary>Without an ItemClick handler, a click raises Click alone, as before.</summary>
	[Fact]
	public async Task Without_ItemClick_a_click_raises_Click_as_before()
	{
		var component = RenderDropdown(StandardItems());

		await component.FindAll("tr.pddropdownmenuitem")[0].ClickAsync(new MouseEventArgs { CtrlKey = true });

		_clicks.Should().Equal("open");
		_itemClicks.Should().BeEmpty();
	}
}

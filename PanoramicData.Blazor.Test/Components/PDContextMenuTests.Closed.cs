using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDContextMenu's Closed event: raised once for each menu that UpdateState was raised for, when it closes or does not
/// show, so a host can undo what it did as the menu opened.
/// </summary>
public partial class PDContextMenuTests
{
	private IRenderedComponent<PDContextMenu> RenderClosingMenu(List<string> events, Action<MenuItemsEventArgs>? updateState = null)
		=> Render<PDContextMenu>(parameters => parameters
			.Add(p => p.Items, KeyboardItems())
			.Add(p => p.ItemClick, item => events.Add($"click {item.Key}"))
			.Add(p => p.UpdateState, args =>
			{
				events.Add("update");
				updateState?.Invoke(args);
			})
			.Add(p => p.Closed, () => events.Add("closed")));

	// The number the script was given for the latest show, which it reports back when that menu closes
	private int LastShowNumber() => (int)_module.Invocations["showMenu"][^1].Arguments[4]!;

	/// <summary>With a Closed handler the script is given a reference to the menu and the show's number, to report the
	/// menu closing; without one it is asked to show the menu exactly as before.</summary>
	[Fact]
	public async Task With_a_Closed_handler_the_script_is_given_a_reference_and_the_shows_number()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);

		await component.InvokeAsync(() => component.Instance.ShowAsync(3, 4));

		var arguments = _module.VerifyInvoke("showMenu").Arguments;
		arguments.Take(3).Should().Equal(component.Instance.Id, 3d, 4d);
		arguments[3].Should().BeOfType<DotNetObjectReference<PDContextMenu>>().Which.Value.Should().BeSameAs(component.Instance);
		arguments[4].Should().BeOfType<int>().Which.Should().BePositive();
		events.Should().Equal("update");
	}

	/// <summary>The script reporting the menu closed, after Escape, a click elsewhere or the window losing the focus, raises
	/// Closed once, however often it is reported.</summary>
	[Fact]
	public async Task The_script_reporting_the_menu_closed_raises_Closed_once()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);
		await component.InvokeAsync(() => component.Find(".pdcontextmenuhost").MouseDownAsync(new MouseEventArgs { Button = 2 }));
		var show = LastShowNumber();

		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(show));
		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(show));

		events.Should().Equal("update", "closed");
	}

	/// <summary>A report of an earlier show that arrives once the menu has been shown again is ignored: only the menu now
	/// open is reported closed.</summary>
	[Fact]
	public async Task A_late_report_of_an_earlier_show_is_ignored()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);
		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 1));
		var first = LastShowNumber();
		await component.InvokeAsync(() => component.Instance.ShowAsync(2, 2));
		var second = LastShowNumber();

		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(first));
		events.Should().Equal("update", "update");

		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(second));
		events.Should().Equal("update", "update", "closed");
		second.Should().NotBe(first);
	}

	/// <summary>Choosing an item raises ItemClick and then Closed, so a host still has what it set up for the menu while
	/// the item's action runs; the script's own report of hiding the menu is then ignored.</summary>
	[Fact]
	public async Task Choosing_an_item_raises_ItemClick_then_Closed()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);
		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 1));
		var show = LastShowNumber();

		await component.InvokeAsync(() => component.FindAll(".pdcontextmenuitem").Single(item => item.TextContent.Trim() == "Open").ClickAsync(new MouseEventArgs()));
		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(show));

		events.Should().Equal("update", "click open", "closed");
	}

	/// <summary>An item whose action fails still has Closed raised after it.</summary>
	[Fact]
	public async Task Closed_is_raised_even_when_the_items_action_fails()
	{
		var events = new List<string>();
		var component = Render<PDContextMenu>(parameters => parameters
			.Add(p => p.Items, KeyboardItems())
			.Add(p => p.ItemClick, _ => throw new InvalidOperationException("The item's action failed."))
			.Add(p => p.Closed, () => events.Add("closed")));
		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 1));

		var choosing = () => component.InvokeAsync(() => component.Instance.ClickHandler(component.Instance.Items[1]));

		await choosing.Should().ThrowAsync<InvalidOperationException>();
		events.Should().Equal("closed");
	}

	/// <summary>Choosing an item from the keyboard raises ItemClick and then Closed, as a click does.</summary>
	[Fact]
	public async Task Choosing_an_item_from_the_keyboard_raises_ItemClick_then_Closed()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);
		await OpenFromTheKeyboardAsync(component);
		var show = LastShowNumber();

		await PressOnTheFocusAsync(component, "Enter");
		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(show));

		events.Should().Equal("update", "click open", "closed");
	}

	/// <summary>Tab closes the menu, choosing nothing, and raises Closed.</summary>
	[Fact]
	public async Task Tab_closes_the_menu_and_raises_Closed()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);
		await OpenFromTheKeyboardAsync(component);
		var show = LastShowNumber();

		await PressOnTheMenuAsync(component, "Tab");
		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(show));

		events.Should().Equal("update", "closed");
	}

	/// <summary>A menu cancelled in UpdateState does not show, and raises Closed straight after, so the host can undo what
	/// it did for it; a disabled menu raises neither.</summary>
	[Fact]
	public async Task A_menu_cancelled_in_UpdateState_raises_Closed_straight_after()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events, args => args.Cancel = true);

		await component.InvokeAsync(() => component.Find(".pdcontextmenuhost").MouseDownAsync(new MouseEventArgs { Button = 2 }));
		component.Render(parameters => parameters.Add(p => p.Enabled, false));
		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 1));

		events.Should().Equal("update", "closed");
		_module.Invocations["showMenu"].Should().BeEmpty();
	}

	/// <summary>A menu the script fails to show raises Closed, as it did not open.</summary>
	[Fact]
	public async Task A_menu_the_script_fails_to_show_raises_Closed()
	{
		var events = new List<string>();
		_module.SetupVoid("showMenu", _ => true).SetException(new JSException("popper is not defined"));
		var component = RenderClosingMenu(events);

		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 1));

		events.Should().Equal("update", "closed");
	}

	/// <summary>Disposing the menu while it is open does not raise Closed, and a report arriving afterwards is ignored.</summary>
	[Fact]
	public async Task Disposing_an_open_menu_does_not_raise_Closed()
	{
		var events = new List<string>();
		var component = RenderClosingMenu(events);
		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 1));
		var show = LastShowNumber();

		await component.Instance.DisposeAsync();
		await component.InvokeAsync(() => component.Instance.OnMenuClosedAsync(show));

		events.Should().Equal("update");
	}
}

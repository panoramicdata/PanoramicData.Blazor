using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDContextMenu from the keyboard: a screen reader hears a menu of menu items, the focus moves into the menu as it
/// opens, the arrows, Home and End move between the items that can be chosen, Enter and Space choose one as a click
/// does, and Tab closes the menu, giving the focus back.
/// </summary>
public partial class PDContextMenuTests
{
	// Shown as items in this order: Copy (disabled), Open, Rename, Delete; a separator and a hidden item are passed over
	private static List<MenuItem> KeyboardItems() =>
	[
		new MenuItem("copy", "Copy", string.Empty, enabled: false),
		new MenuItem("open", "Open", string.Empty),
		new MenuItem { IsSeparator = true },
		new MenuItem("hidden", "Hidden", string.Empty, enabled: true, visible: false),
		new MenuItem("rename", "Rename", string.Empty),
		new MenuItem("delete", "Delete", string.Empty)
	];

	private IRenderedComponent<PDContextMenu> RenderKeyboardMenu(Action<MenuItem> itemClick, Action<MenuItemsEventArgs>? updateState = null)
		=> Render<PDContextMenu>(parameters => parameters
			.Add(p => p.Items, KeyboardItems())
			.Add(p => p.ItemClick, item => itemClick(item))
			.Add(p => p.UpdateState, args => updateState?.Invoke(args)));

	// Opened as the Menu key or Shift+F10 opens it: the script then focuses the first item it is given, as it reports back
	private async Task OpenFromTheKeyboardAsync(IRenderedComponent<PDContextMenu> component)
	{
		_module.Setup<int>("focusFirst", _ => true).SetResult(1);
		await component.InvokeAsync(() => component.Instance.ShowAsync(5, 6));
	}

	// A key pressed on one of the items, whether or not the focus has reached it yet
	private static Task PressAsync(IRenderedComponent<PDContextMenu> component, string itemText, string key)
		=> component.InvokeAsync(() => component.FindAll(".pdcontextmenuitem")
			.Single(item => item.TextContent.Trim() == itemText)
			.KeyDownAsync(new KeyboardEventArgs { Key = key }));

	private static Task PressOnTheMenuAsync(IRenderedComponent<PDContextMenu> component, string key)
		=> component.InvokeAsync(() => component.Find(".pdcontextmenu").KeyDownAsync(new KeyboardEventArgs { Key = key }));

	// A key pressed where the keyboard has got to, which the menu's own handler hears wherever in the menu it lands
	private static Task PressOnTheFocusAsync(IRenderedComponent<PDContextMenu> component, string key)
		=> PressOnTheMenuAsync(component, key);

	// The index, among the menu's shown items, given the focus last; -1 is the menu itself
	private int? LastFocusedIndex()
		=> _module.Invocations["focusItem"].LastOrDefault() is { } focus ? (int)focus.Arguments[1]! : null;

	/// <summary>A screen reader hears a menu of menu items, with the disabled ones said to be so; the menu and its items can
	/// take the focus but are not stops for Tab.</summary>
	[Fact]
	public void The_menu_is_a_menu_of_menu_items_to_a_screen_reader()
	{
		var component = RenderKeyboardMenu(_ => { });

		var menu = component.Find(".pdcontextmenu");
		menu.GetAttribute("role").Should().Be("menu");
		menu.GetAttribute("tabindex").Should().Be("-1");
		var items = component.FindAll(".pdcontextmenuitem");
		items.Select(item => item.TextContent.Trim()).Should().Equal("Copy", "Open", "Rename", "Delete");
		items.Select(item => item.GetAttribute("role")).Should().AllBe("menuitem");
		items.Select(item => item.GetAttribute("tabindex")).Should().AllBe("-1");
		items.Select(item => item.GetAttribute("aria-disabled")).Should().Equal("true", null, null, null);
		component.Find(".pdcontextmenuseparator").GetAttribute("role").Should().Be("separator");
	}

	/// <summary>As the menu opens, from a right-click or ShowAsync, the script is given its first item that can be chosen to
	/// focus, which it does after a key; after a pointer it focuses the menu itself.</summary>
	[Fact]
	public async Task Opening_gives_the_script_the_first_item_that_can_be_chosen()
	{
		var component = RenderKeyboardMenu(_ => { });

		await component.InvokeAsync(() => component.Find(".pdcontextmenuhost").MouseDownAsync(new MouseEventArgs { Button = 2 }));
		await component.InvokeAsync(() => component.Instance.ShowAsync(5, 6));

		_module.Invocations["focusFirst"].Select(focus => focus.Arguments).Should().HaveCount(2)
			.And.AllSatisfy(arguments => arguments.Should().Equal(component.Instance.Id, 1));
	}

	/// <summary>A menu with nothing that can be chosen has the script focus the menu itself, so the keyboard can still close it.</summary>
	[Fact]
	public async Task Opening_a_menu_with_nothing_to_choose_focuses_the_menu_itself()
	{
		var component = Render<PDContextMenu>(parameters => parameters
			.Add(p => p.Items, [new MenuItem("copy", "Copy", string.Empty, enabled: false), new MenuItem { IsSeparator = true }]));

		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 2));

		_module.VerifyInvoke("focusFirst").Arguments.Should().Equal(component.Instance.Id, -1);
	}

	/// <summary>A menu that does not show, cancelled or disabled, leaves the focus where it is.</summary>
	[Fact]
	public async Task A_menu_that_does_not_show_leaves_the_focus_alone()
	{
		var component = RenderKeyboardMenu(_ => { }, args => args.Cancel = true);

		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 2));
		component.Render(parameters => parameters.Add(p => p.Enabled, false));
		await component.InvokeAsync(() => component.Instance.ShowAsync(1, 2));

		_module.Invocations["focusFirst"].Should().BeEmpty();
		_module.Invocations["focusItem"].Should().BeEmpty();
	}

	/// <summary>Opened with the pointer, the script focuses the menu itself, so no item is marked, and the keys start from
	/// there: Down goes to the first item that can be chosen.</summary>
	[Fact]
	public async Task Opened_with_the_pointer_the_keys_start_from_the_menu_itself()
	{
		_module.Setup<int>("focusFirst", _ => true).SetResult(-1);
		var component = RenderKeyboardMenu(_ => { });
		await component.InvokeAsync(() => component.Find(".pdcontextmenuhost").MouseDownAsync(new MouseEventArgs { Button = 2 }));

		await PressOnTheFocusAsync(component, "ArrowDown");

		LastFocusedIndex().Should().Be(1);
	}

	/// <summary>Down and Up move between the items that can be chosen, passing over separators, hidden and disabled items,
	/// and wrapping at either end; another key moves nothing.</summary>
	[Fact]
	public async Task The_arrows_move_between_the_items_that_can_be_chosen_wrapping_at_either_end()
	{
		var component = RenderKeyboardMenu(_ => { });
		await OpenFromTheKeyboardAsync(component);
		var moves = new List<int?>();

		foreach (var key in new[] { "ArrowDown", "ArrowDown", "ArrowDown", "ArrowUp", "ArrowUp" })
		{
			await PressOnTheFocusAsync(component, key);
			moves.Add(LastFocusedIndex());
		}

		moves.Should().Equal(2, 3, 1, 3, 2);
		await PressOnTheFocusAsync(component, "x");
		_module.Invocations["focusItem"].Should().HaveCount(5);
	}

	/// <summary>Home and End go to the first and last items that can be chosen.</summary>
	[Fact]
	public async Task Home_and_End_go_to_the_first_and_last_items_that_can_be_chosen()
	{
		var component = RenderKeyboardMenu(_ => { });
		await OpenFromTheKeyboardAsync(component);

		await PressOnTheFocusAsync(component, "End");
		LastFocusedIndex().Should().Be(3);
		await PressOnTheFocusAsync(component, "Home");
		LastFocusedIndex().Should().Be(1);
	}

	/// <summary>Before the keyboard has moved in the menu, Down goes to the first item that can be chosen and Up to the last.</summary>
	/// <param name="key">The key pressed.</param>
	/// <param name="index">Where it takes the focus.</param>
	[Theory]
	[InlineData("ArrowDown", 1)]
	[InlineData("ArrowUp", 3)]
	public async Task Before_the_keyboard_has_moved_Down_goes_to_the_first_item_and_Up_to_the_last(string key, int index)
	{
		var component = RenderKeyboardMenu(_ => { });

		await PressOnTheMenuAsync(component, key);

		LastFocusedIndex().Should().Be(index);
	}

	/// <summary>Keys pressed before the focus has caught up, as a quick run of keys can be on Blazor Server, move on from
	/// where the keyboard has got to, and Enter chooses that item, not the one the key landed on.</summary>
	[Fact]
	public async Task Keys_pressed_before_the_focus_has_caught_up_move_on_from_where_the_keyboard_has_got_to()
	{
		var chosen = new List<string>();
		var component = RenderKeyboardMenu(item => chosen.Add(item.Key));
		await OpenFromTheKeyboardAsync(component);

		await PressAsync(component, "Open", "ArrowDown");
		await PressAsync(component, "Open", "ArrowDown");
		await PressAsync(component, "Open", "Enter");

		LastFocusedIndex().Should().Be(3);
		chosen.Should().Equal("delete");
	}

	/// <summary>Enter and Space choose the item with the focus as a click does, closing the menu first and giving the focus
	/// back to where it was as the menu opened.</summary>
	/// <param name="key">The key pressed.</param>
	[Theory]
	[InlineData("Enter")]
	[InlineData(" ")]
	public async Task Enter_and_Space_choose_the_item_as_a_click_does_and_give_the_focus_back(string key)
	{
		var chosen = new List<(string Key, int Closed)>();
		var component = RenderKeyboardMenu(item => chosen.Add((item.Key, _module.Invocations["closeMenu"].Count)));
		await OpenFromTheKeyboardAsync(component);
		await PressOnTheFocusAsync(component, "ArrowDown");

		await PressOnTheFocusAsync(component, key);

		chosen.Should().Equal(("rename", 1));
		_module.VerifyInvoke("closeMenu").Arguments.Should().Equal(component.Instance.Id);
		_module.Invocations["hideMenu"].Should().BeEmpty();
	}

	/// <summary>Enter chooses nothing on an item disabled while the menu was open, as a click on it does nothing, nor on the
	/// menu itself.</summary>
	[Fact]
	public async Task Enter_on_a_disabled_item_or_the_menu_itself_chooses_nothing()
	{
		var chosen = new List<MenuItem>();
		var items = KeyboardItems();
		var component = Render<PDContextMenu>(parameters => parameters
			.Add(p => p.Items, items)
			.Add(p => p.ItemClick, item => chosen.Add(item)));
		await PressOnTheMenuAsync(component, "Enter");
		await OpenFromTheKeyboardAsync(component);

		items[1].IsDisabled = true;
		component.Render();
		await PressOnTheFocusAsync(component, "Enter");

		chosen.Should().BeEmpty();
		_module.Invocations["closeMenu"].Should().BeEmpty();
	}

	/// <summary>Tab closes the menu and gives the focus back, from an item or from the menu itself, choosing nothing.</summary>
	[Fact]
	public async Task Tab_closes_the_menu_and_gives_the_focus_back()
	{
		var chosen = new List<MenuItem>();
		var component = RenderKeyboardMenu(chosen.Add);

		await OpenFromTheKeyboardAsync(component);
		await PressOnTheFocusAsync(component, "Tab");
		await PressOnTheMenuAsync(component, "Tab");

		_module.Invocations["closeMenu"].Select(close => close.Arguments).Should().HaveCount(2)
			.And.AllSatisfy(arguments => arguments.Should().Equal(component.Instance.Id));
		chosen.Should().BeEmpty();
		_module.Invocations["focusItem"].Should().BeEmpty("only opening the menu moved the focus");
	}

	/// <summary>A click hides the menu as it always did, without moving the focus.</summary>
	[Fact]
	public async Task A_click_still_only_hides_the_menu()
	{
		var component = RenderKeyboardMenu(_ => { });

		await component.InvokeAsync(() => component.FindAll(".pdcontextmenuitem")[1].ClickAsync(new MouseEventArgs()));

		_module.VerifyInvoke("hideMenu").Arguments.Should().Equal(component.Instance.Id);
		_module.Invocations["closeMenu"].Should().BeEmpty();
		_module.Invocations["focusItem"].Should().BeEmpty();
	}

	/// <summary>The keyboard's calls into the script that fail, such as a script cached from before they existed, are
	/// logged, and the menu and the circuit carry on: the menu shows, and Enter still chooses.</summary>
	/// <param name="browserGone">Whether the browser has gone, which is not worth logging.</param>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task The_keyboards_script_calls_that_fail_leave_the_menu_working(bool browserGone)
	{
		Exception failure = browserGone ? new JSDisconnectedException("gone") : new JSException("focusFirst is not a function");
		_module.Setup<int>("focusFirst", _ => true).SetException(failure);
		_module.SetupVoid("focusItem", _ => true).SetException(failure);
		_module.SetupVoid("closeMenu", _ => true).SetException(failure);
		var logger = new ListLogger<PDContextMenu>();
		Services.AddSingleton<ILogger<PDContextMenu>>(logger);
		var chosen = new List<MenuItem>();
		var component = RenderKeyboardMenu(chosen.Add);

		await component.InvokeAsync(() => component.Find(".pdcontextmenuhost").MouseDownAsync(new MouseEventArgs { Button = 2 }));
		await PressOnTheMenuAsync(component, "ArrowDown");
		await PressOnTheMenuAsync(component, "Enter");

		Renderer.UnhandledException.IsCompleted.Should().BeFalse();
		_module.VerifyInvoke("showMenu");
		chosen.Select(item => item.Key).Should().Equal("open");
		const string couldNotFocus = "PDContextMenu could not move the focus from the keyboard";
		logger.Entries.Select(entry => (entry.Level, entry.Message)).Should().Equal(browserGone ? [] :
		[
			(LogLevel.Warning, couldNotFocus),
			(LogLevel.Warning, couldNotFocus),
			(LogLevel.Warning, "PDContextMenu could not close the menu from the keyboard")
		]);
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Tests that <see cref="PDToolbarDropdown"/> renders its menu items, raises clicks for them and honours
/// their shortcut keys and its own.
/// </summary>
public partial class PDToolbarDropdownTests : BunitContext
{
	private const string DropDownModulePath = "./_content/PanoramicData.Blazor/PDDropDown.razor.js";

	private readonly List<string> _clicks = [];

	/// <summary>Sets up the rendering context.</summary>
	public PDToolbarDropdownTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		Services.AddPanoramicDataBlazor();
	}

	private IGlobalEventService Events => Services.GetRequiredService<IGlobalEventService>();

	private IRenderedComponent<PDToolbarDropdown> RenderDropdown(List<MenuItem> items, Action<ComponentParameterCollectionBuilder<PDToolbarDropdown>>? configure = null)
		=> Render<PDToolbarDropdown>(parameters =>
		{
			parameters
				.Add(p => p.Items, items)
				.Add(p => p.Text, "Actions")
				.Add(p => p.Click, key => _clicks.Add(key));
			configure?.Invoke(parameters);
		});

	/// <summary>Verifies that the dropdown's tooltip reaches its button.</summary>
	[Fact]
	public void The_tooltip_is_shown_on_the_button()
		=> RenderDropdown(StandardItems(), p => p.Add(x => x.ToolTip, "Open or save files"))
			.Find("button.dropdown-toggle").GetAttribute("title").Should().Be("Open or save files");

	/// <summary>
	/// Guards that a menu using no submenus, trimming or item classes renders exactly as it did before they were added.
	/// </summary>
	[Fact]
	public void A_menu_without_submenus_or_trimming_renders_as_before()
		=> RenderDropdown(StandardItems()).Find("table").MarkupMatches(ExpectedStandardTable);

	// Captured from the menu as it rendered before submenus and trimming were added
	private const string ExpectedStandardTable = """
		<table b-c2b1bju46t=""><tbody>
			<tr class="pddropdownmenuitem" b-c2b1bju46t="">
				<td class="text-nowrap" b-c2b1bju46t=""><span class="pddropdownmenuitem-icon fas fa-folder" b-c2b1bju46t=""></span><span class="text-nowrap" b-c2b1bju46t="">Open</span></td>
				<td class="text-nowrap text-muted small mw-100-px text-right" b-c2b1bju46t=""><span class="pe-1" b-c2b1bju46t="">Ctrl-O</span></td>
			</tr>
			<tr class="pddropdownseparator" b-c2b1bju46t=""><td colspan="2" b-c2b1bju46t=""></td></tr>
			<tr class="pddropdownmenuitem" b-c2b1bju46t="">
				<td class="text-nowrap" b-c2b1bju46t=""><span class="pddropdownmenuitem-icon fa fa-fw" b-c2b1bju46t=""></span><span class="text-nowrap pe-1" b-c2b1bju46t=""><span>Save <u>A</u>s</span></span></td>
				<td class="text-nowrap text-muted small mw-100-px text-right" b-c2b1bju46t=""></td>
			</tr>
			<tr class="pddropdownmenuitem disabled" b-c2b1bju46t="">
				<td class="text-nowrap" b-c2b1bju46t=""><span class="pddropdownmenuitem-icon fa fa-fw" b-c2b1bju46t=""></span><span class="text-nowrap pe-1" b-c2b1bju46t="">Off</span></td>
				<td class="text-nowrap text-muted small mw-100-px text-right" b-c2b1bju46t=""></td>
			</tr>
			<tr class="pddropdownmenuitem" b-c2b1bju46t=""><td colspan="2" b-c2b1bju46t=""><b class="custom">Custom</b></td></tr>
		</tbody></table>
		""";

	private static List<MenuItem> StandardItems() =>
	[
		new MenuItem { Key = "open", Text = "Open", IconCssClass = "fas fa-folder", ShortcutKey = ShortcutKey.Create("ctrl-o") },
		new MenuItem { IsSeparator = true },
		new MenuItem { Text = "Save &&As" },
		new MenuItem { Key = "hidden", Text = "Hidden", IsVisible = false },
		new MenuItem { Key = "off", Text = "Off", IsDisabled = true },
		new MenuItem { Key = "custom", Content = "<b class=\"custom\">Custom</b>" }
	];

	/// <summary>
	/// Verifies that visible items render as rows, separators as separator rows, hidden items not at all,
	/// and custom content as raw markup.
	/// </summary>
	[Fact]
	public void Items_RenderAsMenuRows()
	{
		var component = RenderDropdown(StandardItems());

		component.FindAll("tr.pddropdownmenuitem").Should().HaveCount(4);
		component.FindAll("tr.pddropdownseparator").Should().ContainSingle();
		component.Markup.Should().NotContain("Hidden");
		component.Find("tr.pddropdownmenuitem.disabled").TextContent.Should().Contain("Off");
		component.Find("b.custom").TextContent.Should().Be("Custom");
		component.Find("span.fas.fa-folder").Should().NotBeNull();
		component.Markup.Should().Contain("Ctrl-O");
	}

	/// <summary>
	/// Verifies that items keep an icon space, blank where an item has none, so text lines up when any item has an
	/// icon, and that a menu with no icons at all has no icon space, which would only indent the text.
	/// </summary>
	[Fact]
	public void IconSpace_IsKeptOnlyWhenSomeItemHasAnIcon()
	{
		var withIcons = RenderDropdown(StandardItems());
		withIcons.FindAll(".pddropdownmenuitem-icon").Should().HaveCount(3);
		withIcons.FindAll(".pddropdownmenuitem-icon.fa-fw").Should().HaveCount(2);

		var withoutIcons = RenderDropdown([new MenuItem { Key = "a", Text = "Tables you can query" }, new MenuItem { Key = "b", Text = "Devices" }]);
		withoutIcons.FindAll(".pddropdownmenuitem-icon").Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that clicking an item raises its key, or its text without accelerator markers when it has no key.
	/// </summary>
	[Fact]
	public void ClickingAnItem_RaisesItsKeyOrText()
	{
		var component = RenderDropdown(StandardItems());
		var rows = component.FindAll("tr.pddropdownmenuitem");

		rows[0].Click();
		component.FindAll("tr.pddropdownmenuitem")[1].Click();

		_clicks.Should().Equal("open", "Save As");
	}

	/// <summary>
	/// Verifies that clicking a disabled item raises no click (#180).
	/// </summary>
	[Fact]
	public async Task ClickingADisabledItem_RaisesNothing()
	{
		var component = RenderDropdown(StandardItems());

		await component.Find("tr.pddropdownmenuitem.disabled").ClickAsync(new());

		_clicks.Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that the shortcut key of a disabled item raises no click (#180).
	/// </summary>
	[Fact]
	public void PressingTheShortcutOfADisabledItem_RaisesNothing()
	{
		var component = RenderDropdown(
		[
			new MenuItem { Key = "off", Text = "Off", IsDisabled = true, ShortcutKey = ShortcutKey.Create("ctrl-q") },
			new MenuItem { Key = "open", Text = "Open", ShortcutKey = ShortcutKey.Create("ctrl-o") }
		]);

		Events.KeyUp(new KeyboardInfo { Key = "q", Code = "KeyQ", CtrlKey = true });
		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });

		// The shortcuts are dispatched in order, so a click from the disabled item would arrive first.
		component.WaitForAssertion(() => _clicks.Should().Equal("open"), TimeSpan.FromSeconds(10));
	}

	/// <summary>
	/// Verifies that the shortcut key of an item in a disabled dropdown raises no click (#257).
	/// </summary>
	[Fact]
	public void PressingTheShortcutOfAnItemInADisabledDropdown_RaisesNothing()
	{
		RenderDropdown(
			[new MenuItem { Key = "off", Text = "Off", ShortcutKey = ShortcutKey.Create("ctrl-q") }],
			p => p.Add(x => x.IsEnabled, false));
		var component = RenderDropdown([new MenuItem { Key = "open", Text = "Open", ShortcutKey = ShortcutKey.Create("ctrl-o") }]);

		Events.KeyUp(new KeyboardInfo { Key = "q", Code = "KeyQ", CtrlKey = true });
		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });

		// The shortcuts are dispatched in order, so a click from the disabled dropdown would arrive first.
		component.WaitForAssertion(() => _clicks.Should().Equal("open"), TimeSpan.FromSeconds(10));
	}

	/// <summary>
	/// Verifies that the button carries the configured text, classes and size, and the item container
	/// carries the positioning and visibility classes.
	/// </summary>
	[Theory]
	[InlineData(ButtonSizes.Small, "btn-sm")]
	[InlineData(ButtonSizes.Large, "btn-lg")]
	public void Appearance_ReflectsTheParameters(ButtonSizes size, string sizeClass)
	{
		var component = RenderDropdown([], p => p
			.Add(x => x.Size, size)
			.Add(x => x.CssClass, "btn-primary")
			.Add(x => x.ItemCssClass, "extra")
			.Add(x => x.ShiftRight, true)
			.Add(x => x.IsVisible, false));

		var item = component.Find("div.pdtoolbaritem");
		item.ClassList.Should().Contain(["pd-hidden", "align-right", "extra"]);
		var button = component.Find("button.dropdown-toggle");
		button.ClassList.Should().Contain(["btn-primary", sizeClass]);
		button.TextContent.Should().Contain("Actions");
	}

	/// <summary>
	/// Verifies that a medium size adds no size class and a visible item is not hidden.
	/// </summary>
	[Fact]
	public void Appearance_Defaults_AddNoSizeOrHiddenClass()
	{
		var component = RenderDropdown([]);

		component.Find("div.pdtoolbaritem").ClassList.Should().NotContain(["pd-hidden", "align-right"]);
		component.Find("button.dropdown-toggle").ClassList.Should().NotContain(["btn-sm", "btn-lg"]);
	}

	/// <summary>
	/// Verifies that items with shortcut keys are registered with the global event service while the
	/// dropdown lives, and unregistered when it is disposed.
	/// </summary>
	[Fact]
	public void ShortcutKeys_AreRegistered_AndUnregisteredOnDispose()
	{
		var component = RenderDropdown(StandardItems());

		Events.GetRegisteredShortcuts().Select(s => s.ToString()).Should().Contain("Ctrl-O");

		component.Instance.Dispose();

		Events.GetRegisteredShortcuts().Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that pressing a registered shortcut raises the click for its item, and an unmatched key raises nothing.
	/// </summary>
	[Fact]
	public void PressingAShortcut_RaisesTheItemsClick()
	{
		var component = RenderDropdown(StandardItems());

		Events.KeyUp(new KeyboardInfo { Key = "x", Code = "KeyX", CtrlKey = true });
		_clicks.Should().BeEmpty();

		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });

		component.WaitForAssertion(() => _clicks.Should().Equal("open"));
	}

	/// <summary>
	/// Verifies that with IgnoreShortcutsWhileModalOpen a shortcut pressed while a modal is open raises nothing, and
	/// works again once the modal has closed.
	/// </summary>
	[Fact]
	public void IgnoreShortcutsWhileModalOpen_IgnoresAShortcutWhileAModalIsOpen()
	{
		var component = RenderDropdown(ShortcutItems(), p => p.Add(x => x.IgnoreShortcutsWhileModalOpen, true));
		var modal = new PDModal();

		Events.ModalOpened(modal);
		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });
		Events.ModalClosed(modal);
		Events.KeyUp(new KeyboardInfo { Key = "s", Code = "KeyS", CtrlKey = true });

		// The shortcuts are dispatched in order, so a click from the ignored one would arrive first.
		component.WaitForAssertion(() => _clicks.Should().Equal("save"), TimeSpan.FromSeconds(10));
	}

	/// <summary>Verifies that without IgnoreShortcutsWhileModalOpen a shortcut still works while a modal is open.</summary>
	[Fact]
	public void ByDefault_AShortcutWorksWhileAModalIsOpen()
	{
		var component = RenderDropdown(ShortcutItems());

		Events.ModalOpened(new PDModal());
		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });

		component.WaitForAssertion(() => _clicks.Should().Equal("open"));
	}

	/// <summary>
	/// Verifies that the dropdown's own shortcut toggles its menu, as a click on its button does, without raising an
	/// item's click, and that another key does nothing (#16).
	/// </summary>
	[Fact]
	public void PressingTheDropdownsShortcut_TogglesTheMenu()
	{
		var dropdown = SetupDropdownObject();
		var component = RenderDropdown(StandardItems(), p => p.Add(x => x.ShortcutKey, ShortcutKey.Create("alt-a")));

		Events.KeyUp(new KeyboardInfo { Key = "b", Code = "KeyB", AltKey = true });
		PressAltA();
		PressAltA();

		component.WaitForAssertion(() => dropdown.Invocations.Select(i => i.Identifier).Should().Equal("toggle", "toggle"));
		_clicks.Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that the dropdown's shortcut does nothing while the dropdown is disabled or hidden, and works again once
	/// it is enabled and shown (#16).
	/// </summary>
	[Theory]
	[InlineData(false, true)]
	[InlineData(true, false)]
	public async Task TheDropdownsShortcut_IsIgnoredWhileDisabledOrHidden(bool isEnabled, bool isVisible)
	{
		var dropdown = SetupDropdownObject();
		var component = RenderDropdown([], p => p
			.Add(x => x.ShortcutKey, ShortcutKey.Create("alt-a"))
			.Add(x => x.IsEnabled, isEnabled)
			.Add(x => x.IsVisible, isVisible));

		PressAltA();
		component.Render(p => p.Add(x => x.IsEnabled, true).Add(x => x.IsVisible, true));
		PressAltA();
		await DrainAsync(component);

		dropdown.Invocations.Select(i => i.Identifier).Should().Equal("toggle");
	}

	/// <summary>
	/// Verifies that with IgnoreShortcutsWhileModalOpen the dropdown's shortcut does nothing while a modal is open, and
	/// works again once the modal has closed (#16).
	/// </summary>
	[Fact]
	public async Task IgnoreShortcutsWhileModalOpen_IgnoresTheDropdownsShortcutWhileAModalIsOpen()
	{
		var dropdown = SetupDropdownObject();
		var component = RenderDropdown([], p => p
			.Add(x => x.ShortcutKey, ShortcutKey.Create("alt-a"))
			.Add(x => x.IgnoreShortcutsWhileModalOpen, true));
		var modal = new PDModal();

		Events.ModalOpened(modal);
		PressAltA();
		Events.ModalClosed(modal);
		PressAltA();
		await DrainAsync(component);

		dropdown.Invocations.Select(i => i.Identifier).Should().Equal("toggle");
	}

	/// <summary>
	/// Verifies that the dropdown's shortcut is registered with the global event service alongside its items' shortcuts,
	/// and unregistered when the dropdown is disposed (#16).
	/// </summary>
	[Fact]
	public void TheDropdownsShortcut_IsRegistered_AndUnregisteredOnDispose()
	{
		var component = RenderDropdown(StandardItems(), p => p.Add(x => x.ShortcutKey, ShortcutKey.Create("alt-a")));

		Events.GetRegisteredShortcuts().Select(s => s.ToString()).Should().BeEquivalentTo(["Ctrl-O", "Alt-A"]);

		component.Instance.Dispose();

		Events.GetRegisteredShortcuts().Should().BeEmpty();
	}

	private BunitJSModuleInterop SetupDropdownObject()
		=> JSInterop.SetupModule(DropDownModulePath).SetupModule("initialize", _ => true);

	private void PressAltA() => Events.KeyUp(new KeyboardInfo { Key = "a", Code = "KeyA", AltKey = true });

	// Queued on the renderer after every earlier press, so each of them has been handled once this returns.
	private static Task DrainAsync(IRenderedComponent<PDToolbarDropdown> component) => component.InvokeAsync(() => { });

	private static List<MenuItem> ShortcutItems() =>
	[
		new MenuItem { Key = "open", Text = "Open", ShortcutKey = ShortcutKey.Create("ctrl-o") },
		new MenuItem { Key = "save", Text = "Save", ShortcutKey = ShortcutKey.Create("ctrl-s") }
	];

	/// <summary>
	/// Verifies that after disposal the dropdown no longer responds to shortcut keys.
	/// </summary>
	[Fact]
	public void PressingAShortcut_AfterDispose_RaisesNothing()
	{
		var component = RenderDropdown(StandardItems());
		component.Instance.Dispose();

		Events.KeyUp(new KeyboardInfo { Key = "o", Code = "KeyO", CtrlKey = true });

		_clicks.Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that <see cref="PDMenuItem"/> children add themselves as items of the dropdown.
	/// </summary>
	[Fact]
	public void PDMenuItemChildren_AddThemselvesAsItems()
	{
		var component = RenderDropdown([], p => p.Add(x => x.ChildContent, builder =>
		{
			builder.OpenComponent<PDMenuItem>(0);
			builder.AddAttribute(1, nameof(PDMenuItem.Key), "child");
			builder.AddAttribute(2, nameof(PDMenuItem.Text), "Child item");
			builder.AddAttribute(3, nameof(PDMenuItem.IconCssClass), "fas fa-star");
			builder.CloseComponent();
		}));

		component.Instance.Items.Should().ContainSingle().Which.Key.Should().Be("child");
		component.Find("tr.pddropdownmenuitem").TextContent.Should().Contain("Child item");
		component.Find("tr.pddropdownmenuitem").Click();
		_clicks.Should().Equal("child");
	}

	/// <summary>
	/// Verifies that disabling the dropdown disables its button, and enabling restores it.
	/// </summary>
	[Fact]
	public async Task DisableAndEnable_ToggleTheButton()
	{
		var component = RenderDropdown([]);

		await component.InvokeAsync(() => component.Instance.Disable());
		component.Find("button.dropdown-toggle").HasAttribute("disabled").Should().BeTrue();

		await component.InvokeAsync(() => component.Instance.Enable());
		component.Find("button.dropdown-toggle").HasAttribute("disabled").Should().BeFalse();

		await component.InvokeAsync(() => component.Instance.SetEnabled(false));
		component.Instance.IsEnabled.Should().BeFalse();
		component.Find("button.dropdown-toggle").HasAttribute("disabled").Should().BeTrue();
	}
}

using static PanoramicData.Blazor.PDDropDown;

namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that provides a dropdown button for use within a <see cref="PDToolbar"/>.
/// </summary>
public partial class PDToolbarDropdown : IDisposable, IEnablable
{
	private readonly EventHandler<KeyboardInfo> _keyUpHandler;

	/// <summary>
	/// Initializes a new instance of the <see cref="PDToolbarDropdown"/> class.
	/// </summary>
	public PDToolbarDropdown()
	{
		_keyUpHandler = async (_, e) => await OnGlobalKeyUpAsync(e).ConfigureAwait(true);
	}

	#region Inject
	[Inject] IGlobalEventService GlobalEventService { get; set; } = null!;
	#endregion

	/// <summary>
	/// Child HTML content.
	/// </summary>
	[Parameter] public RenderFragment ChildContent { get; set; } = null!;

	/// <summary>
	/// Event raised whenever user clicks on the button.
	/// </summary>
	[Parameter] public EventCallback<string> Click { get; set; }

	/// <summary>
	/// Event raised for the same item clicks as <see cref="Click"/>, straight after it, with the item's key and the mouse
	/// state, so a host can tell whether Ctrl, Shift or the Meta key was held. An item chosen by its shortcut key gives a
	/// new <see cref="MouseEventArgs"/>.
	/// </summary>
	[Parameter] public EventCallback<KeyedEventArgs<MouseEventArgs>> ItemClick { get; set; }

	/// <summary>
	/// Gets or sets the unique identifier.
	/// </summary>
	[Parameter] public string Key { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the button sizes.
	/// </summary>
	[Parameter] public ButtonSizes? Size { get; set; }

	/// <summary>
	/// Gets or sets the text displayed on the button.
	/// </summary>
	[Parameter] public string Text { get; set; } = string.Empty;

	/// <summary>
	/// Determines when the dropdown should close.
	/// </summary>
	[Parameter]
	public CloseOptions CloseOption { get; set; } = CloseOptions.InsideOrOutside;

	/// <summary>
	/// Gets or sets CSS classes for the button.
	/// </summary>
	[Parameter] public string CssClass { get; set; } = "btn-secondary";

	/// <summary>
	/// Gets or sets CSS classes for the toolbar item.
	/// </summary>
	[Parameter] public string ItemCssClass { get; set; } = "";

	/// <summary>
	/// Gets or sets CSS classes for an optional icon.
	/// </summary>
	[Parameter] public string IconCssClass { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets whether the toolbar item is visible.
	/// </summary>
	[Parameter] public bool IsVisible { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the toolbar item is enabled.
	/// </summary>
	[Parameter] public bool IsEnabled { get; set; } = true;

	/// <summary>
	/// Gets or sets the menu items to be displayed in the context menu.
	/// </summary>
	[Parameter] public List<MenuItem> Items { get; set; } = [];

	private PDDropDown? _dropDown;

	private PDDropDown? DropDown
	{
		get => _dropDown;
		set => _dropDown = value;
	}

	// How many submenus deep a menu is drawn and searched. A menu that contains itself is also stopped where it would open
	// again, as recursing until the stack overflowed would end the whole server process, not only the circuit.
	private const int MaxSubmenuDepth = 8;

	// Icons keep a menu's text aligned only when some item has one; otherwise the space is just an indent.
	private static bool HasIcons(IEnumerable<MenuItem> items)
		=> items.Any(item => item is { IsVisible: true, IsSeparator: false } && !string.IsNullOrWhiteSpace(item.IconCssClass));

	// The top-level menu keeps its shortcut column's width, as it always has; a submenu only while it has a shortcut
	private static string ShortcutCellCssClass(IEnumerable<MenuItem> items, IReadOnlyList<MenuItem> path)
		=> path.Count == 0 || items.Any(item => item is { IsVisible: true, ShortcutKey.HasValue: true })
			? "text-nowrap text-muted small mw-100-px text-right"
			: "text-nowrap text-muted small text-right";

	private static bool IsParent(MenuItem item) => item.Items is not null;

	// A path is a file's name, shown exactly; other trimmed text drops its accelerator marker, which it does not underline
	private static string PlainText(MenuItem item)
	{
		var text = item.Text ?? string.Empty;
		var marker = text.IndexOf("&&", StringComparison.Ordinal);
		return item.TextTrimming == MenuTextTrimming.Path || marker < 0 ? text : text.Remove(marker, 2);
	}

	private static string TextSpacing(MenuItem item) => item.ShortcutKey.HasValue ? string.Empty : "pe-1";

	// A trimmed item shows its full text on hover, unless it has a tooltip of its own
	private static string? TitleOf(MenuItem item)
	{
		if (!string.IsNullOrWhiteSpace(item.ToolTip))
		{
			return item.ToolTip;
		}

		return item.TextTrimming == MenuTextTrimming.None || string.IsNullOrWhiteSpace(item.Text) ? null : PlainText(item);
	}

	// A parent with nothing to show, such as no recent files yet, is greyed rather than opening an empty menu
	private static bool IsAvailable(MenuItem item)
		=> !item.IsDisabled && (item.Items is null || item.Items.Any(child => child is { IsVisible: true, IsSeparator: false }));

	// Within the depth drawn, and not already open further up this path
	private static bool IsWithinReach(MenuItem item, IReadOnlyList<MenuItem> path)
		=> path.Count < MaxSubmenuDepth && !path.Any(ancestor => ReferenceEquals(ancestor, item));

	private static bool CanOpen(MenuItem item, IReadOnlyList<MenuItem> path) => IsWithinReach(item, path) && IsAvailable(item);

	private static string RowCssClass(MenuItem item, bool isAvailable)
	{
		string[] classes = ["pddropdownmenuitem", IsParent(item) ? "pddropdownmenuitem-parent" : string.Empty, isAvailable ? string.Empty : "disabled", item.CssClass];
		return string.Join(' ', classes.Where(css => !string.IsNullOrWhiteSpace(css)));
	}

	// Every item a menu can show, for registering and unregistering their shortcuts
	private static IEnumerable<MenuItem> Descendants(IEnumerable<MenuItem>? items) => Descendants(items, []);

	private static IEnumerable<MenuItem> Descendants(IEnumerable<MenuItem>? items, IReadOnlyList<MenuItem> path)
	{
		foreach (var item in (items ?? []).Where(item => item is not null))
		{
			yield return item;
			if (IsWithinReach(item, path))
			{
				foreach (var child in Descendants(item.Items, [.. path, item]))
				{
					yield return child;
				}
			}
		}
	}

	// The items a shortcut can choose: a parent's children can be reached only while it is enabled
	private static IEnumerable<MenuItem> ShortcutItems(IEnumerable<MenuItem>? items) => ShortcutItems(items, []);

	private static IEnumerable<MenuItem> ShortcutItems(IEnumerable<MenuItem>? items, IReadOnlyList<MenuItem> path)
	{
		foreach (var item in (items ?? []).Where(item => item is not null && (!item.IsDisabled || !IsParent(item))))
		{
			if (!IsParent(item))
			{
				yield return item;
			}
			else if (IsWithinReach(item, path))
			{
				foreach (var child in ShortcutItems(item.Items, [.. path, item]))
				{
					yield return child;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the toolbar item is positioned further to the right of the previous toolbar item.
	/// </summary>
	[Parameter] public bool ShiftRight { get; set; }

	/// <summary>
	/// Gets or sets whether the dropdown is shown on mouse enter.
	/// </summary>
	[Parameter]
	public bool ShowOnMouseEnter { get; set; }

	/// <summary>
	/// Gets or sets CSS classes for the text.
	/// </summary>
	[Parameter] public string TextCssClass { get; set; } = string.Empty;

	/// <summary>
	/// Sets the shortcut key that opens or closes the menu, as a click on the button does.
	/// In format: 'alt-f', 'alt-ctrl-w' (case in-sensitive)
	/// </summary>
	[Parameter] public ShortcutKey ShortcutKey { get; set; } = new ShortcutKey();

	/// <summary>
	/// Gets or sets whether the dropdown's and its items' shortcut keys are ignored while a <see cref="PDModal"/> is
	/// open, so a shortcut cannot open one pop-up over another.
	/// </summary>
	[Parameter] public bool IgnoreShortcutsWhileModalOpen { get; set; }

	/// <summary>
	/// Gets or sets the tooltip for the toolbar item.
	/// </summary>
	[Parameter] public string ToolTip { get; set; } = string.Empty;

	/// <summary>
	/// Adds a menu item to the dropdown.
	/// </summary>
	/// <param name="item">The menu item to add.</param>
	public void AddMenuItem(PDMenuItem item)
	{
		Items.Add(new MenuItem
		{
			Content = item.Content,
			CssClass = item.CssClass,
			IconCssClass = item.IconCssClass,
			IsDisabled = item.IsDisabled,
			IsSeparator = item.IsSeparator,
			IsVisible = item.IsVisible,
			Key = item.Key,
			ShortcutKey = item.ShortcutKey,
			Text = item.Text,
			TextTrimming = item.TextTrimming,
			ToolTip = item.ToolTip
		});
		StateHasChanged();
	}

	private string ButtonSizeCssClass
	{
		get
		{
			return Size switch
			{
				ButtonSizes.Small => "btn-sm",
				ButtonSizes.Large => "btn-lg",
				_ => string.Empty
			};
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized()
	{
		GlobalEventService.KeyUpEvent += _keyUpHandler;
		if (ShortcutKey.HasValue)
		{
			GlobalEventService.RegisterShortcutKey(ShortcutKey);
		}

		foreach (var item in Descendants(Items))
		{
			if (item.ShortcutKey.HasValue)
			{
				GlobalEventService.RegisterShortcutKey(item.ShortcutKey);
			}
		}
	}

	private async Task OnGlobalKeyUpAsync(KeyboardInfo e)
	{
		if (IgnoreShortcutsWhileModalOpen && GlobalEventService.IsModalOpen)
		{
			return;
		}

		if (ShortcutKey.HasValue && ShortcutKey.IsMatch(e.Key, e.Code, e.AltKey, e.CtrlKey, e.ShiftKey))
		{
			await InvokeAsync(ToggleMenuAsync).ConfigureAwait(true);
			return;
		}

		foreach (var item in ShortcutItems(Items))
		{
			if (item.ShortcutKey.IsMatch(e.Key, e.Code, e.AltKey, e.CtrlKey, e.ShiftKey))
			{
				await InvokeAsync(async () => await OnItemClick(item, new MouseEventArgs()).ConfigureAwait(true)).ConfigureAwait(true);
				break;
			}
		}
	}

	// A hidden or disabled dropdown's button cannot be clicked, so its shortcut must not open the menu either.
	private Task ToggleMenuAsync()
		=> IsEnabled && IsVisible && DropDown is not null ? DropDown.ToggleAsync() : Task.CompletedTask;

	/// <inheritdoc />
	public void Dispose()
	{
		if (ShortcutKey.HasValue)
		{
			GlobalEventService.UnregisterShortcutKey(ShortcutKey);
		}

		foreach (var item in Descendants(Items))
		{
			if (item.ShortcutKey.HasValue)
			{
				GlobalEventService.UnregisterShortcutKey(item.ShortcutKey);
			}
		}

		GlobalEventService.KeyUpEvent -= _keyUpHandler;

		GC.SuppressFinalize(this);
	}

	private async Task OnItemClick(MenuItem item, MouseEventArgs args)
	{
		// A disabled item, or any item of a disabled dropdown, must not raise its click, whether clicked or by shortcut; a
		// parent only opens its submenu.
		if (!IsEnabled || item.IsDisabled || IsParent(item))
		{
			return;
		}

		var key = item.GetKeyOrText();
		await Click.InvokeAsync(key).ConfigureAwait(true);
		await ItemClick.InvokeAsync(new KeyedEventArgs<MouseEventArgs>(key, args)).ConfigureAwait(true);
	}

	/// <summary>
	/// Disables the dropdown button.
	/// </summary>
	public void Disable()
	{
		IsEnabled = false;
		StateHasChanged();
	}

	/// <summary>
	/// Enables the dropdown button.
	/// </summary>
	public void Enable()
	{
		IsEnabled = true;
		StateHasChanged();
	}

	/// <summary>
	/// Sets whether the dropdown button is enabled.
	/// </summary>
	/// <param name="isEnabled">True to enable; false to disable.</param>
	public void SetEnabled(bool isEnabled)
	{
		IsEnabled = isEnabled;
		StateHasChanged();
	}
}

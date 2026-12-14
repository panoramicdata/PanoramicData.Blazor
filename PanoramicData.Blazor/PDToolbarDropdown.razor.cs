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

	// Icons keep the menu's text aligned only when some item has one; otherwise the space is just an indent.
	private bool HasIcons => Items.Any(item => item.IsVisible && !item.IsSeparator && !string.IsNullOrWhiteSpace(item.IconCssClass));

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
			IconCssClass = item.IconCssClass,
			IsDisabled = item.IsDisabled,
			IsSeparator = item.IsSeparator,
			IsVisible = item.IsVisible,
			Key = item.Key,
			ShortcutKey = item.ShortcutKey,
			Text = item.Text,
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

		foreach (var item in Items)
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

		foreach (var item in Items)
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

		foreach (var item in Items)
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
		// A disabled item, or any item of a disabled dropdown, must not raise its click, whether clicked or by shortcut.
		if (!IsEnabled || item.IsDisabled)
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

using System.Security.Cryptography;

namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDContextMenuPage
{
	private readonly List<MenuItem> _items = [];

	// Looks for the second menu: each a class in the page's stylesheet that sets the menu's variables, Default none
	private static readonly (string Name, string CssClass)[] _looks =
	[
		("Default", string.Empty),
		("Gear Pop-up", "demo-look-gear"),
		("Soft Shadow", "demo-look-soft"),
		("Large Corners", "demo-look-large")
	];

	private PDContextMenu? _keyboardMenu;

	private MenuItem? _disabledItem;

	private string LookCssClass { get; set; } = "demo-look-gear";

	private bool DarkBackground { get; set; } = true;

	// @ref target
	private PDContextMenu? KeyboardMenu
	{
		get => _keyboardMenu;
		set => _keyboardMenu = value;
	}

	protected bool ShowOnMouseUp { get; set; }

	[CascadingParameter] protected EventManager? EventManager { get; set; }

	public bool Enabled { get; set; } = true;

	protected override void OnInitialized()
	{
		_items.Add(new MenuItem { Content = "<span style=\"font-size:0.8rem; font-weight: bold;color: #ffa500\">Please choose ... </span>", IsDisabled = true });
		_items.Add(new MenuItem { IsSeparator = true });
		_items.Add(new MenuItem { Text = "One", IconCssClass = "fas fa-dice-one" });
		_items.Add(new MenuItem { Text = "Two", IconCssClass = "fas fa-dice-two" });
		_items.Add(new MenuItem { Text = "Three", IconCssClass = "fas fa-dice-three" });
		_items.Add(new MenuItem { Text = "Four", IconCssClass = "fas fa-dice-four" });
		_items.Add(new MenuItem { Text = "Five", IconCssClass = "fas fa-dice-five" });
		_items.Add(new MenuItem { Text = "Six", IconCssClass = "fas fa-dice-six" });
		_items.Add(new MenuItem { IsSeparator = true });
		_items.Add(new MenuItem { Text = "Help", IconCssClass = "fas fa-question-circle", ToolTip = "Shows how to use the menu" });
		_items.Add(new MenuItem { Text = "About", IsVisible = false });
	}

	public void OnUpdateState(CancelEventArgs _)
	{
		EventManager?.Add(new Event("UpdateState"));

		// randomly disable one item, whose tooltip says why
		_items.ForEach(x => x.IsDisabled = false);
		if (_disabledItem is not null)
		{
			_disabledItem.ToolTip = string.Empty;
		}

		_disabledItem = _items[RandomNumberGenerator.GetInt32(2, 8)];
		_disabledItem.IsDisabled = true;
		_disabledItem.ToolTip = "Not available this time: open the menu again for another choice";
	}

	public void OnItemClick(MenuItem item) => EventManager?.Add(new Event("ItemClick", new EventArgument("Text", item.Text)));

	private void OnClick() => Enabled = !Enabled;

	// The Menu key and Shift+F10 raise the contextmenu event, as a right-click does, at the box's place
	private Task ShowKeyboardMenuAsync(MouseEventArgs args)
		=> KeyboardMenu is null ? Task.CompletedTask : KeyboardMenu.ShowAsync(args.ClientX, args.ClientY);
}

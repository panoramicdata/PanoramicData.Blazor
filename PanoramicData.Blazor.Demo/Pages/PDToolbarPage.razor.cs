namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDToolbarPage
{
	private string _searchText;
	private readonly ButtonSizes _size;

	private readonly List<MenuItem> _fileMenuItems =
	[
		// ctrl-n is reserved by Chrome
		new MenuItem { Text = "&&New", IconCssClass = "fas fa-fw fa-file-word", ShortcutKey = (ShortcutKey)"ctrl-alt-n" },
		new MenuItem { Key = "Open", Text = "&&Open...", IconCssClass = "fas fa-fw fa-folder-open", ShortcutKey = ShortcutKey.Create("ctrl-o") },
		new MenuItem { Key = "Recent", Text = "Recent Files", IconCssClass = "fas fa-fw fa-history", Items = RecentFileItems() },
		new MenuItem { IsSeparator = true },
		new MenuItem { Text = "&&Save", IconCssClass = "fas fa-fw fa-save", IsDisabled = true, ShortcutKey = new ShortcutKey { Key = "s", CtrlKey = true }, ToolTip = "Nothing to save yet" },
		new MenuItem { Key = "SaveAs", Text = "Save &&As...", ShortcutKey = ShortcutKey.Create("ctrl-a") },
		new MenuItem { Text = "Exit", IsVisible = false }
	];

	// A submenu several levels deep, one placed at the right-hand end of the toolbar, and one with nothing in it
	private readonly List<MenuItem> _viewMenuItems =
	[
		new MenuItem
		{
			Key = "Zoom",
			Text = "Zoom",
			IconCssClass = "fas fa-fw fa-search",
			Items =
			[
				new MenuItem { Key = "zoom-in", Text = "Zoom In", IconCssClass = "fas fa-fw fa-search-plus" },
				new MenuItem { Key = "zoom-out", Text = "Zoom Out", IconCssClass = "fas fa-fw fa-search-minus" },
				new MenuItem { IsSeparator = true },
				new MenuItem
				{
					Key = "zoom-preset",
					Text = "Preset",
					Items =
					[
						new MenuItem { Key = "zoom-50", Text = "50%" },
						new MenuItem { Key = "zoom-100", Text = "100%" },
						new MenuItem { Key = "zoom-200", Text = "200%" }
					]
				}
			]
		},
		new MenuItem { Key = "Panels", Text = "Panels", IconCssClass = "fas fa-fw fa-columns", Items = [], ToolTip = "No panels to show" },
		new MenuItem { IsSeparator = true },
		new MenuItem { Key = "FullScreen", Text = "Full Screen", IconCssClass = "fas fa-fw fa-expand" }
	];

	// Numbered as a desktop application numbers them; each path is cut in the middle, with the whole path as its tooltip
	private static List<MenuItem> RecentFileItems()
	{
		string[] paths =
		[
			@"D:\Source\PanoramicData.Blazor\PanoramicData.Blazor.Demo\Pages\Documentation\Examples\PDToolbarSubmenuExample.razor",
			"/Reports/Monthly/Customers/Summary.docx",
			@"C:\Temp\notes.txt",
			"README.md"
		];
		return
		[
			.. paths.Select((path, index) => new MenuItem
			{
				Key = $"recent:{path}",
				Text = $"{index + 1} {path}",
				ToolTip = path,
				TextTrimming = MenuTextTrimming.Path
			}),
			new MenuItem { IsSeparator = true },
			new MenuItem { Key = "RecentMore", Text = "More..." }
		];
	}

	public PDToolbarPage()
	{
		_searchText = string.Empty;
		_size = ButtonSizes.Small;
	}

	private bool ShowButtons { get; set; } = true;
	private bool EnableButtons { get; set; } = true;

	[CascadingParameter] protected EventManager? EventManager { get; set; }

	public void OnButtonClick(KeyedEventArgs<MouseEventArgs> args) => EventManager?.Add(new Event("Click", new EventArgument("Key", args.Key)));

	private void OnEditMenuClick(string itemKey) => EventManager?.Add(new Event("EditMenuClick", new EventArgument("Key", itemKey)));

	private void OnKeypress(KeyboardEventArgs args) => EventManager?.Add(new Event("Keypress", new EventArgument("Key", args.Code)));

	private void OnFileMenuClick(string itemKey) => EventManager?.Add(new Event("FileMenuClick", new EventArgument("Key", itemKey)));

	private void OnViewMenuClick(string itemKey) => EventManager?.Add(new Event("ViewMenuClick", new EventArgument("Key", itemKey)));

	// Raised after FileMenuClick, with the mouse state: try Ctrl or Shift as you click
	private void OnFileMenuItemClick(KeyedEventArgs<MouseEventArgs> args) => EventManager?.Add(new Event("FileMenuItemClick",
		new EventArgument("Key", args.Key),
		new EventArgument("CtrlKey", args.Args.CtrlKey),
		new EventArgument("ShiftKey", args.Args.ShiftKey)));

	private void OnCleared() => EventManager?.Add(new Event("Cleared"));

	private void OnValueChanged(string value)
	{
		_searchText = value;
		EventManager?.Add(new Event("ValueChanged", new EventArgument("Value", value)));
	}
}

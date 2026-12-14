using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// PDFileExplorer's TidyMenuSeparators: after the application's UpdateTableContextState or UpdateTreeContextState, every
/// separator in that menu, the explorer's and the application's, shows only between two visible items.
/// </summary>
public partial class PDFileExplorerTests
{
	private const string Separator = "-";

	// The menu as it shows: each visible item's text, and a dash for each visible separator
	private static string[] MenuShape(IRenderedComponent<PDContextMenu> menu)
		=> [.. menu.Instance.Items.Where(x => x.IsVisible).Select(x => x.IsSeparator ? Separator : x.Text)];

	// An application's handler: its own group at each end of the menu, each with a separator placed beside it and never
	// shown or hidden, its items hidden unless asked for, and one of the explorer's items hidden
	private static void AddApplicationGroups(MenuItemsEventArgs args, bool showProperties, params string[] hide)
	{
		if (!args.MenuItems.Exists(x => x.Key == "header"))
		{
			args.MenuItems.InsertRange(0, [new MenuItem { Key = "header", Text = "Header" }, new MenuItem { IsSeparator = true }]);
			args.MenuItems.AddRange([new MenuItem { IsSeparator = true }, new MenuItem { Key = "properties", Text = "Properties" }]);
		}

		args.MenuItems.Single(x => x.Key == "header").IsVisible = false;
		args.MenuItems.Single(x => x.Key == "properties").IsVisible = showProperties;
		foreach (var item in args.MenuItems.Where(x => hide.Contains(x.Text)))
		{
			item.IsVisible = false;
		}
	}

	/// <summary>
	/// With TidyMenuSeparators, the table menu's separators show only between visible items once the application has
	/// changed it, and one hidden before is shown again when its group comes back.
	/// </summary>
	[Fact]
	public async Task TidyMenuSeparators_TableMenu_ShowsSeparatorsOnlyBetweenVisibleItems()
	{
		var showProperties = false;
		var cut = RenderExplorer(p => p
			.Add(x => x.TidyMenuSeparators, true)
			.Add(x => x.UpdateTableContextState, a => AddApplicationGroups(a, showProperties, "Rename")));
		await SelectRowsAsync(cut, "/Docs");
		var menu = TableMenu(cut);

		await UpdateMenuAsync(menu);
		MenuShape(menu).Should().Equal("Open", Separator, "Copy", "Cut", Separator, "Delete");

		showProperties = true;
		await UpdateMenuAsync(menu);
		MenuShape(menu).Should().Equal("Open", Separator, "Copy", "Cut", Separator, "Delete", Separator, "Properties");
	}

	/// <summary>Without TidyMenuSeparators, the application's separators and the explorer's are left as before.</summary>
	[Fact]
	public async Task WithoutTidyMenuSeparators_TableMenu_LeavesTheSeparatorsAsBefore()
	{
		var cut = RenderExplorer(p => p
			.Add(x => x.UpdateTableContextState, a => AddApplicationGroups(a, false, "Rename")));
		await SelectRowsAsync(cut, "/Docs");
		var menu = TableMenu(cut);

		await UpdateMenuAsync(menu);

		MenuShape(menu).Should().Equal(Separator, "Open", Separator, Separator, "Copy", "Cut", Separator, "Delete", Separator);
	}

	/// <summary>With TidyMenuSeparators, the tree menu is tidied after the application's handler too.</summary>
	[Fact]
	public async Task TidyMenuSeparators_TreeMenu_ShowsSeparatorsOnlyBetweenVisibleItems()
	{
		var cut = RenderExplorer(p => p
			.Add(x => x.TidyMenuSeparators, true)
			.Add(x => x.UpdateTreeContextState, a => AddApplicationGroups(a, false, "Copy", "Cut")));
		await NavigateAsync(cut, "/Docs");
		var menu = TreeMenu(cut);

		await UpdateMenuAsync(menu);

		MenuShape(menu).Should().Equal("New Folder", "Rename", Separator, "Delete");
	}

	/// <summary>Without TidyMenuSeparators, the tree menu's separators are left as before.</summary>
	[Fact]
	public async Task WithoutTidyMenuSeparators_TreeMenu_LeavesTheSeparatorsAsBefore()
	{
		var cut = RenderExplorer(p => p
			.Add(x => x.UpdateTreeContextState, a => AddApplicationGroups(a, false, "Copy", "Cut")));
		await NavigateAsync(cut, "/Docs");
		var menu = TreeMenu(cut);

		await UpdateMenuAsync(menu);

		MenuShape(menu).Should().Equal(Separator, "New Folder", "Rename", Separator, Separator, "Delete", Separator);
	}

	/// <summary>With TidyMenuSeparators and no application handler, the explorer's own menus look as they always have.</summary>
	[Fact]
	public async Task TidyMenuSeparators_WithoutAnApplicationHandler_ChangesNothing()
	{
		var tidy = RenderExplorer(p => p.Add(x => x.TidyMenuSeparators, true));
		var plain = RenderExplorer();
		await SelectRowsAsync(tidy, "/Docs");
		await SelectRowsAsync(plain, "/Docs");

		await UpdateMenuAsync(TableMenu(tidy));
		await UpdateMenuAsync(TableMenu(plain));

		MenuShape(TableMenu(tidy)).Should().Equal(MenuShape(TableMenu(plain)))
			.And.Equal("Open", Separator, "Rename", Separator, "Copy", "Cut", Separator, "Delete");
	}
}

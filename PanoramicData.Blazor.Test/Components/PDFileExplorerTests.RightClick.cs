using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Whether a right-click selects, set for the tree and the table of <see cref="PDFileExplorer"/> together with
/// RightClickSelectsItem, or apart with TreeRightClickSelectsItem and TableRightClickSelectsRow.
/// </summary>
public partial class PDFileExplorerTests
{
	private const string ContextMenuModulePath = "./_content/PanoramicData.Blazor/PDContextMenu.razor.js";

	private BunitJSModuleInterop? _menuScript;

	// The menus' script, with popper.js reported present, so a right-click shows a menu as it does in a browser
	private void SetUpMenuScript()
	{
		_menuScript = JSInterop.SetupModule(ContextMenuModulePath);
		_menuScript.Setup<bool>("hasPopperJs").SetResult(true);
	}

	// A right-click on a row: the press, then the release, which selects and shows the table's menu
	private static async Task RightClickRowAsync(IRenderedComponent<PDFileExplorer> cut, string path)
	{
		await cut.InvokeAsync(() => cut.Find($"tr[id='{path}'] td").MouseDownAsync(new MouseEventArgs { Button = 2 }));
		await cut.InvokeAsync(() => cut.Find($"tr[id='{path}'] td").MouseUpAsync(new MouseEventArgs { Button = 2 }));
	}

	// A right-click on a folder in the tree, which shows the tree's menu on the press
	private static async Task RightClickFolderAsync(IRenderedComponent<PDFileExplorer> cut, string path)
	{
		var node = Tree(cut).Instance.RootNode.Find(path) ?? throw new InvalidOperationException($"No folder '{path}' in the tree.");
		await cut.InvokeAsync(() => cut.Find($"#pdtnc-{node.Id}").MouseDownAsync(new MouseEventArgs { Button = 2 }));
	}

	/// <summary>By default the tree and the table both follow RightClickSelectsItem, as before, and nothing is marked.</summary>
	/// <param name="rightClickSelectsItem">The RightClickSelectsItem parameter.</param>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void ByDefault_TheTreeAndTheTable_FollowRightClickSelectsItem(bool rightClickSelectsItem)
	{
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, rightClickSelectsItem));

		Tree(cut).Instance.RightClickSelectsItem.Should().Be(rightClickSelectsItem);
		Table(cut).Instance.RightClickSelectsRow.Should().Be(rightClickSelectsItem);
		Tree(cut).Instance.RightClickMarksMenuTarget.Should().BeFalse();
		cut.Instance.TableRightClickSelectsRow.Should().BeNull();
		cut.Instance.TreeRightClickSelectsItem.Should().BeNull();
		cut.Instance.TreeRightClickMarksMenuTarget.Should().BeFalse();
	}

	/// <summary>With TableRightClickSelectsRow, a right-click selects the row under the pointer while the tree still does
	/// not select: its right-click leaves the open folder as it was.</summary>
	[Fact]
	public async Task TableRightClickSelectsRow_SelectsRows_WhileTheTreeDoesNot()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p
			.Add(x => x.RightClickSelectsItem, false)
			.Add(x => x.TableRightClickSelectsRow, true));

		await RightClickRowAsync(cut, "/Docs");
		await RightClickFolderAsync(cut, "/Media");
		await Task.Delay(400, Xunit.TestContext.Current.CancellationToken);

		Table(cut).Instance.RightClickSelectsRow.Should().BeTrue();
		Tree(cut).Instance.RightClickSelectsItem.Should().BeFalse();
		cut.Instance.SelectedFilesAndFolders.Should().Equal("/Docs");
		cut.Instance.FolderPath.Should().Be("/");
	}

	/// <summary>TreeRightClickSelectsItem sets the tree alone, the table following RightClickSelectsItem.</summary>
	[Fact]
	public void TreeRightClickSelectsItem_SetsTheTreeAlone()
	{
		var cut = RenderExplorer(p => p.Add(x => x.TreeRightClickSelectsItem, false));

		Tree(cut).Instance.RightClickSelectsItem.Should().BeFalse();
		Table(cut).Instance.RightClickSelectsRow.Should().BeTrue();
	}

	/// <summary>As in Windows Explorer, a right-click on a row already in a selection keeps the whole selection.</summary>
	[Fact]
	public async Task TableRightClick_OnARowInTheSelection_KeepsTheSelection()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TableRightClickSelectsRow, true));
		await NavigateAsync(cut, "/Docs");
		await SelectRowsAsync(cut, "/Docs/a.docx", "/Docs/b.xlsx");

		await RightClickRowAsync(cut, "/Docs/b.xlsx");

		Table(cut).Instance.RightClickSelectsRow.Should().BeTrue();
		cut.Instance.SelectedFilesAndFolders.Should().Equal("/Docs/a.docx", "/Docs/b.xlsx");
		VisibleMenuTexts(TableMenu(cut)).Should().Contain("Delete");
	}

	/// <summary>A right-click on a row outside the selection selects that row alone.</summary>
	[Fact]
	public async Task TableRightClick_OnARowOutsideTheSelection_SelectsOnlyIt()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TableRightClickSelectsRow, true));
		await NavigateAsync(cut, "/Docs");
		await SelectRowsAsync(cut, "/Docs/a.docx", "/Docs/b.xlsx");

		await RightClickRowAsync(cut, "/Docs/Sub");

		cut.Instance.SelectedFilesAndFolders.Should().Equal("/Docs/Sub");
	}

	/// <summary>
	/// With TableRightClickSelectsRow, a row's menu keeps New Folder, so it can be reached in a table with no empty space
	/// to right-click; it creates the folder in the folder that is open, not in the folder right-clicked.
	/// </summary>
	[Fact]
	public async Task TableRowMenu_WithTheTableOption_KeepsNewFolder_ForTheOpenFolder()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TableRightClickSelectsRow, true));

		await RightClickRowAsync(cut, "/Docs");
		VisibleMenuTexts(TableMenu(cut)).Should().Equal("Open", "New Folder", "Rename", "Copy", "Cut", "Delete");

		await ClickMenuAsync(TableMenu(cut), "New Folder");
		_provider.Creates.Should().Equal("/New Folder");
	}

	/// <summary>With TableRightClickSelectsRow and uploads, a row's menu keeps Upload Files too, for the open folder.</summary>
	[Fact]
	public async Task TableRowMenu_WithTheTableOption_KeepsUploadFiles()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p
			.Add(x => x.RightClickSelectsItem, false)
			.Add(x => x.TableRightClickSelectsRow, true)
			.Add(x => x.UploadUrl, "https://example.com/upload"));
		await NavigateAsync(cut, "/Docs");

		await RightClickRowAsync(cut, "/Docs/a.docx");

		VisibleMenuTexts(TableMenu(cut)).Should().Contain("Upload Files").And.Contain("New Folder").And.Contain("Download");
	}

	/// <summary>
	/// With TableRightClickSelectsRow and something copied, a file row's menu offers Paste, which pastes into the open
	/// folder, never into the row, as there may be no empty space to right-click.
	/// </summary>
	[Fact]
	public async Task TableRowMenu_WithTheTableOption_PastesOnAFileRow_IntoTheOpenFolder()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TableRightClickSelectsRow, true));
		await NavigateAsync(cut, "/Media");
		await SelectRowsAsync(cut, "/Media/pic.png");
		await KeyDownTableAsync(cut, "KeyC", ctrl: true);
		await NavigateAsync(cut, "/Docs");
		_common.Setup<ElementInfo>("getElementAtPoint", _ => true).SetResult(Cell("/Docs/b.xlsx", "selected"));

		await RightClickRowAsync(cut, "/Docs/b.xlsx");
		cut.Instance.SelectedFilesAndFolders.Should().Equal("/Docs/b.xlsx");
		VisibleMenuTexts(TableMenu(cut)).Should().Contain("Paste");
		await ClickMenuAsync(TableMenu(cut), "Paste");

		var update = _provider.Updates.Should().ContainSingle().Subject;
		update.Path.Should().Be("/Media/pic.png");
		update.Delta["Path"].Should().Be("/Docs/pic.png");
		update.Delta["Copy"].Should().Be(true);
	}

	/// <summary>With nothing copied, a file row's menu offers no Paste, as before.</summary>
	[Fact]
	public async Task TableRowMenu_WithTheTableOption_OffersNoPaste_WithNothingCopied()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TableRightClickSelectsRow, true));
		await NavigateAsync(cut, "/Docs");
		_common.Setup<ElementInfo>("getElementAtPoint", _ => true).SetResult(Cell("/Docs/b.xlsx", "selected"));

		await RightClickRowAsync(cut, "/Docs/b.xlsx");

		VisibleMenuTexts(TableMenu(cut)).Should().NotContain("Paste");
	}

	/// <summary>With TableRightClickSelectsRow, a folder row's Paste is as before: into that folder.</summary>
	[Fact]
	public async Task TableRowMenu_WithTheTableOption_PastesOnAFolderRow_IntoThatFolder()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TableRightClickSelectsRow, true));
		await NavigateAsync(cut, "/Media");
		await SelectRowsAsync(cut, "/Media/pic.png");
		await KeyDownTableAsync(cut, "KeyC", ctrl: true);
		await NavigateAsync(cut, "/Docs");
		_common.Setup<ElementInfo>("getElementAtPoint", _ => true).SetResult(Cell("/Docs/Sub", "selected"));

		await RightClickRowAsync(cut, "/Docs/Sub");
		await ClickMenuAsync(TableMenu(cut), "Paste");

		_provider.Updates.Should().ContainSingle().Which.Delta["Path"].Should().Be("/Docs/Sub/pic.png");
	}

	/// <summary>With RightClickSelectsItem alone a right-click selects the row as before, and its menu offers no New Folder.</summary>
	[Fact]
	public async Task TableRowMenu_WithRightClickSelectsItemAlone_OffersNoNewFolder()
	{
		SetUpMenuScript();
		MenuItemsEventArgs? update = null;
		var cut = RenderExplorer(p => p.Add(x => x.UpdateTableContextState, (MenuItemsEventArgs a) => update = a));

		await RightClickRowAsync(cut, "/Docs");

		update.Should().NotBeNull("the right-click showed the table's menu");
		cut.Instance.SelectedFilesAndFolders.Should().Equal("/Docs");
		VisibleMenuTexts(TableMenu(cut)).Should().Equal("Open", "Rename", "Copy", "Cut", "Delete");
	}

	/// <summary>A right-click on a row that does not select leaves the menu as before: New Folder, for the open folder.</summary>
	[Fact]
	public async Task TableRowMenu_WhenARightClickDoesNotSelect_OffersNewFolder_AsBefore()
	{
		SetUpMenuScript();
		var cut = RenderExplorer(p => p.Add(x => x.RightClickSelectsItem, false));

		await RightClickRowAsync(cut, "/Docs");

		cut.Instance.SelectedFilesAndFolders.Should().BeEmpty();
		VisibleMenuTexts(TableMenu(cut)).Should().Equal("New Folder");
	}
}

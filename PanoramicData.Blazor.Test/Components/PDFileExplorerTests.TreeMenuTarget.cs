using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// TreeRightClickMarksMenuTarget: a right-click in the tree that does not select marks the folder under the pointer as
/// the target of the tree's menu, as the folder pane of Windows Explorer does, and every item of the menu acts on it.
/// </summary>
public partial class PDFileExplorerTests
{
	private IRenderedComponent<PDFileExplorer> RenderMarkingExplorer(Action<ComponentParameterCollectionBuilder<PDFileExplorer>>? configure = null)
	{
		SetUpMenuScript();
		return RenderExplorer(p =>
		{
			p.Add(x => x.RightClickSelectsItem, false).Add(x => x.TreeRightClickMarksMenuTarget, true);
			configure?.Invoke(p);
		});
	}

	private static string[] MarkedFolders(IRenderedComponent<PDFileExplorer> cut)
		=> [.. cut.FindAll(".pdtreenode_content.menu-target").Select(content => content.TextContent.Trim())];

	// The script reporting the tree's menu closed, as on Escape, a click elsewhere or the window losing the focus
	private async Task CloseTreeMenuInTheBrowserAsync(IRenderedComponent<PDFileExplorer> cut)
	{
		var show = (int)_menuScript!.Invocations["showMenu"][^1].Arguments[4]!;
		var menu = TreeMenu(cut);
		await menu.InvokeAsync(() => menu.Instance.OnMenuClosedAsync(show));
	}

	private async Task ChooseOnMarkedFolderAsync(IRenderedComponent<PDFileExplorer> cut, string path, string item)
	{
		await RightClickFolderAsync(cut, path);
		await ClickMenuAsync(TreeMenu(cut), item);
	}

	/// <summary>A right-click marks the folder with the menu-target class, and the open folder, the selection and the
	/// table stay as they were.</summary>
	[Fact]
	public async Task TreeRightClick_MarksTheFolder_AndLeavesTheOpenFolderAlone()
	{
		var cut = RenderMarkingExplorer();

		await RightClickFolderAsync(cut, "/Docs");
		await Task.Delay(400, Xunit.TestContext.Current.CancellationToken);

		MarkedFolders(cut).Should().Equal("Docs");
		Tree(cut).Instance.SelectedNode!.Data!.Path.Should().Be("/");
		cut.Instance.FolderPath.Should().Be("/");
		RowNames(cut).Should().Equal("Docs", "Empty", "Media");
	}

	/// <summary>The menu is built for the marked folder, and UpdateTreeContextState is given it as the Context: on Docs it
	/// offers what a sub-folder offers, though the root, which offers only New Folder, is selected.</summary>
	[Fact]
	public async Task TreeMenu_IsBuiltForTheMarkedFolder_AndGivesItAsContext()
	{
		object? context = null;
		var cut = RenderMarkingExplorer(p => p.Add(x => x.UpdateTreeContextState, (MenuItemsEventArgs a) => context = a.Context));

		await RightClickFolderAsync(cut, "/Docs");

		((FileExplorerItem)context!).Path.Should().Be("/Docs");
		VisibleMenuTexts(TreeMenu(cut)).Should().Equal("New Folder", "Rename", "Copy", "Cut", "Delete");
	}

	/// <summary>A host's own menu item is given the marked folder as the Context of its click.</summary>
	[Fact]
	public async Task TreeMenuClick_GivesTheMarkedFolderAsContext()
	{
		object? context = null;
		var cut = RenderMarkingExplorer(p => p.Add(x => x.TreeContextMenuClick, (MenuItemEventArgs a) => context = a.Context));

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Copy");

		((FileExplorerItem)context!).Path.Should().Be("/Docs");
	}

	/// <summary>New Folder creates the folder in the marked folder, not in the open one.</summary>
	[Fact]
	public async Task TreeMenu_NewFolder_CreatesItInTheMarkedFolder()
	{
		var cut = RenderMarkingExplorer();
		await NavigateAsync(cut, "/Empty");

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "New Folder");

		_provider.Creates.Should().Equal("/Docs/New Folder");
	}

	/// <summary>New Folder on a marked folder expands it and starts renaming the new folder in place, as the folder pane of
	/// Windows Explorer does: the open folder and the selection stay as they were, also once the new name is given.</summary>
	[Fact]
	public async Task TreeMenu_NewFolder_RenamesTheNewFolderInPlace_WithoutOpeningIt()
	{
		var cut = RenderMarkingExplorer();
		await NavigateAsync(cut, "/Empty");

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "New Folder");

		var tree = Tree(cut).Instance;
		_provider.Creates.Should().Equal("/Docs/New Folder");
		tree.RootNode.Find("/Docs")!.IsExpanded.Should().BeTrue();
		tree.RootNode.Find("/Docs/New Folder")!.IsEditing.Should().BeTrue();
		tree.SelectedNode!.Data!.Path.Should().Be("/Empty");
		cut.Instance.FolderPath.Should().Be("/Empty");

		cut.Find("input.pdtreenode_edit").Input("Reports");
		await cut.InvokeAsync(() => cut.Find("input.pdtreenode_edit").BlurAsync(new Microsoft.AspNetCore.Components.Web.FocusEventArgs()));

		_provider.Updates.Should().ContainSingle().Which.Delta["Path"].Should().Be("/Docs/Reports");
		cut.Instance.FolderPath.Should().Be("/Empty");
	}

	/// <summary>New Folder on the marked open folder shows the new folder as a row of its table while it is renamed in the
	/// tree, and the open folder stays open.</summary>
	[Fact]
	public async Task TreeMenu_NewFolder_OnTheOpenFolder_ShowsTheNewRow_AndStaysOpen()
	{
		var cut = RenderMarkingExplorer();
		await NavigateAsync(cut, "/Docs");

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "New Folder");

		cut.Instance.FolderPath.Should().Be("/Docs");
		Tree(cut).Instance.SelectedNode!.Data!.Path.Should().Be("/Docs");
		Tree(cut).Instance.RootNode.Find("/Docs/New Folder")!.IsEditing.Should().BeTrue();
		RowNames(cut).Should().Contain("New Folder");
	}

	/// <summary>Rename edits the marked folder in place, leaving the open folder selected, and the folder's new name shows
	/// in the table of the open folder that holds it.</summary>
	[Fact]
	public async Task TreeMenu_Rename_EditsTheMarkedFolderInPlace()
	{
		var cut = RenderMarkingExplorer();

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Rename");

		var docs = Tree(cut).Instance.RootNode.Find("/Docs")!;
		docs.IsEditing.Should().BeTrue();
		Tree(cut).Instance.SelectedNode!.Data!.Path.Should().Be("/");

		cut.Find("input.pdtreenode_edit").Input("Papers");
		await cut.InvokeAsync(() => cut.Find("input.pdtreenode_edit").BlurAsync(new Microsoft.AspNetCore.Components.Web.FocusEventArgs()));

		_provider.Updates.Should().ContainSingle().Which.Path.Should().Be("/Docs");
		_provider.Updates[0].Delta["Path"].Should().Be("/Papers");
		cut.Instance.FolderPath.Should().Be("/");
		cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Empty", "Media", "Papers"));
	}

	/// <summary>While the marked folder is renamed, the Delete key typed into its box does not delete the open folder.</summary>
	[Fact]
	public async Task TreeMenu_Rename_DeleteKeyInTheBox_DeletesNothing()
	{
		var deleteRequests = 0;
		var cut = RenderMarkingExplorer(p => p.Add(x => x.DeleteRequest, (DeleteArgs _) => deleteRequests++));
		await NavigateAsync(cut, "/Empty");

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Rename");
		await KeyDownTreeAsync(cut, "Delete");

		Tree(cut).Instance.RootNode.Find("/Docs")!.IsEditing.Should().BeTrue();
		deleteRequests.Should().Be(0);
	}

	/// <summary>Delete deletes the marked folder, and the open folder stays open.</summary>
	[Fact]
	public async Task TreeMenu_Delete_DeletesTheMarkedFolder_AndKeepsTheOpenFolder()
	{
		DeleteArgs? request = null;
		var cut = RenderMarkingExplorer(p => p.Add(x => x.DeleteRequest, (DeleteArgs a) =>
		{
			request = a;
			a.Resolution = DeleteArgs.DeleteResolutions.Delete;
		}));
		await NavigateAsync(cut, "/Docs");

		await ChooseOnMarkedFolderAsync(cut, "/Empty", "Delete");

		request!.Items.Select(x => x.Path).Should().Equal("/Empty");
		_provider.Deletes.Should().Equal("/Empty");
		Tree(cut).Instance.RootNode.Find("/Empty").Should().BeNull();
		cut.Instance.FolderPath.Should().Be("/Docs");
	}

	/// <summary>Deleting a marked folder that holds the open folder opens the marked folder's parent, as deleting the open
	/// folder itself does.</summary>
	[Fact]
	public async Task TreeMenu_Delete_OfAFolderHoldingTheOpenFolder_OpensItsParent()
	{
		var cut = RenderMarkingExplorer(p => p.Add(x => x.DeleteRequest, (DeleteArgs a) => a.Resolution = DeleteArgs.DeleteResolutions.Delete));
		await NavigateAsync(cut, "/Docs/Sub");

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Delete");

		_provider.Deletes.Should().Equal("/Docs");
		cut.Instance.FolderPath.Should().Be("/");
		RowNames(cut).Should().Equal("Empty", "Media");
	}

	/// <summary>Deleting a marked folder in the open folder takes its row out of the table.</summary>
	[Fact]
	public async Task TreeMenu_Delete_OfAFolderInTheOpenFolder_TakesItsRowOut()
	{
		var cut = RenderMarkingExplorer(p => p.Add(x => x.DeleteRequest, (DeleteArgs a) => a.Resolution = DeleteArgs.DeleteResolutions.Delete));

		await ChooseOnMarkedFolderAsync(cut, "/Empty", "Delete");

		cut.Instance.FolderPath.Should().Be("/");
		RowNames(cut).Should().Equal("Docs", "Media");
	}

	/// <summary>Copy and Cut take the marked folder, and Paste pastes into the marked folder.</summary>
	[Fact]
	public async Task TreeMenu_CopyCutAndPaste_UseTheMarkedFolders()
	{
		var cut = RenderMarkingExplorer();

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Copy");
		await ChooseOnMarkedFolderAsync(cut, "/Empty", "Paste");

		_provider.Updates.Should().ContainSingle().Which.Path.Should().Be("/Docs");
		_provider.Updates[0].Delta["Path"].Should().Be("/Empty/Docs");
		_provider.Updates[0].Delta["Copy"].Should().Be(true);

		await ChooseOnMarkedFolderAsync(cut, "/Empty/Docs", "Cut");
		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Paste");

		_provider.Updates[^1].Path.Should().Be("/Empty/Docs");
		_provider.Updates[^1].Delta["Path"].Should().Be("/Docs/Docs");
		_provider.Updates[^1].Delta["Copy"].Should().Be(false);
	}

	/// <summary>Upload Files uploads what is chosen in its dialog into the marked folder; a drop anywhere else still goes
	/// into the open folder.</summary>
	[Fact]
	public async Task TreeMenu_UploadFiles_UploadsIntoTheMarkedFolder()
	{
		var cut = RenderMarkingExplorer(p => p.Add(x => x.UploadUrl, "https://example.com/upload"));

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Upload Files");
		var dialogDrop = await DropAsync(cut, "pdfe-drop-zone-1");
		var tableDrop = await DropAsync(cut, "pdfe-drop-zone-3");

		dialogDrop.BaseFolder.Should().Be("/Docs");
		dialogDrop.State.Should().Be("/Docs");
		tableDrop.BaseFolder.Should().Be("/");

		await ClickToolbarAsync(cut, "upload");
		(await DropAsync(cut, "pdfe-drop-zone-1")).BaseFolder.Should().Be("/", "the toolbar's upload is for the open folder");
	}

	private static async Task<DropZoneEventArgs> DropAsync(IRenderedComponent<PDFileExplorer> cut, string zoneId)
	{
		var zone = DropZone(cut, zoneId);
		var args = new DropZoneEventArgs(zone.Instance, []);
		await zone.InvokeAsync(() => zone.Instance.Drop.InvokeAsync(args));
		return args;
	}

	/// <summary>The mark goes when the browser reports the menu closed, on Escape, a click elsewhere or the window losing
	/// the focus, and the selection is still where it was.</summary>
	[Fact]
	public async Task TheMark_Clears_WhenTheMenuCloses()
	{
		var cut = RenderMarkingExplorer();
		await RightClickFolderAsync(cut, "/Docs");

		await CloseTreeMenuInTheBrowserAsync(cut);

		MarkedFolders(cut).Should().BeEmpty();
		Tree(cut).Instance.MenuTargetNode.Should().BeNull();
		Tree(cut).Instance.SelectedNode!.Data!.Path.Should().Be("/");
	}

	/// <summary>The mark goes once a chosen item's action is done.</summary>
	[Fact]
	public async Task TheMark_Clears_OnceAChosenItemIsDone()
	{
		string[] markedDuringTheAction = [];
		IRenderedComponent<PDFileExplorer>? explorer = null;
		var cut = RenderMarkingExplorer(p => p.Add(x => x.TreeContextMenuClick, (MenuItemEventArgs _) => markedDuringTheAction = MarkedFolders(explorer!)));
		explorer = cut;

		await ChooseOnMarkedFolderAsync(cut, "/Docs", "Copy");

		markedDuringTheAction.Should().Equal("Docs");
		MarkedFolders(cut).Should().BeEmpty();
	}

	/// <summary>The mark goes when the application cancels the menu, which then does not show.</summary>
	[Fact]
	public async Task TheMark_Clears_WhenTheApplicationCancelsTheMenu()
	{
		object? context = null;
		var cut = RenderMarkingExplorer(p => p.Add(x => x.UpdateTreeContextState, (MenuItemsEventArgs a) =>
		{
			context = a.Context;
			a.Cancel = true;
		}));

		await RightClickFolderAsync(cut, "/Docs");

		((FileExplorerItem)context!).Path.Should().Be("/Docs", "the menu was about to open for the marked folder");
		MarkedFolders(cut).Should().BeEmpty();
	}

	/// <summary>A menu opened without a right-click, as from the keyboard, acts on the selected folder, as before, also
	/// after a right-click marked another folder and its menu closed.</summary>
	[Fact]
	public async Task TreeMenu_OpenedWithoutARightClick_ActsOnTheSelectedFolder()
	{
		var contexts = new List<string?>();
		var cut = RenderMarkingExplorer(p => p.Add(x => x.UpdateTreeContextState, (MenuItemsEventArgs a) => contexts.Add((a.Context as FileExplorerItem)?.Path)));
		await NavigateAsync(cut, "/Docs/Sub");
		await RightClickFolderAsync(cut, "/Empty");
		await CloseTreeMenuInTheBrowserAsync(cut);

		var menu = TreeMenu(cut);
		await menu.InvokeAsync(() => menu.Instance.ShowAsync(1, 1));
		await ClickMenuAsync(menu, "Copy");
		await ChooseOnMarkedFolderAsync(cut, "/Empty", "Paste");

		contexts.Should().Equal("/Empty", "/Docs/Sub", "/Empty");
		_provider.Updates.Should().ContainSingle().Which.Path.Should().Be("/Docs/Sub");
	}

	/// <summary>Without TreeRightClickMarksMenuTarget a right-click that does not select marks nothing and the menu acts on
	/// the selected folder, exactly as before; the tree's menu is not asked to report closing.</summary>
	[Fact]
	public async Task WithoutTheOption_ARightClickMarksNothing_AndTheMenuActsOnTheSelectedFolder()
	{
		object? context = null;
		SetUpMenuScript();
		var cut = RenderExplorer(p => p
			.Add(x => x.RightClickSelectsItem, false)
			.Add(x => x.UpdateTreeContextState, (MenuItemsEventArgs a) => context = a.Context));

		await RightClickFolderAsync(cut, "/Docs");

		MarkedFolders(cut).Should().BeEmpty();
		((FileExplorerItem)context!).Path.Should().Be("/");
		VisibleMenuTexts(TreeMenu(cut)).Should().Equal("New Folder");
		TreeMenu(cut).Instance.Closed.HasDelegate.Should().BeFalse();
	}

	/// <summary>With the context menu turned off, a right-click marks nothing, as no menu would clear the mark.</summary>
	[Fact]
	public async Task WithTheContextMenuOff_ARightClickMarksNothing()
	{
		var cut = RenderMarkingExplorer(p => p.Add(x => x.ShowContextMenu, false));

		await RightClickFolderAsync(cut, "/Docs");

		MarkedFolders(cut).Should().BeEmpty();
	}
}

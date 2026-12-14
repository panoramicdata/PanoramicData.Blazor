using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Arguments;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// PDFileExplorer's FileDoubleClick: raised whenever ItemDoubleClick is, straight after it, with the file and the mouse
/// state of the double-click.
/// </summary>
public partial class PDFileExplorerTests
{
	private readonly List<string> _doubleClicks = [];

	private TableRowMouseEventArgs<FileExplorerItem>? _fileDoubleClick;

	private IRenderedComponent<PDFileExplorer> RenderWithFileDoubleClick()
		=> RenderExplorer(p => p
			.Add(x => x.ItemDoubleClick, item => _doubleClicks.Add($"item {item.Path}"))
			.Add(x => x.FileDoubleClick, args =>
			{
				_doubleClicks.Add($"file {args.Item.Path}");
				_fileDoubleClick = args;
			}));

	private static Task DoubleClickRowAsync(IRenderedComponent<PDFileExplorer> cut, string path, MouseEventArgs args)
		=> cut.Find($"tr[id='{path}']").DoubleClickAsync(args);

	/// <summary>Double-clicking a file raises FileDoubleClick after ItemDoubleClick, with the file and the mouse state.</summary>
	[Fact]
	public async Task FileDoubleClick_CarriesTheFileAndTheMouseState()
	{
		var cut = RenderWithFileDoubleClick();
		await NavigateAsync(cut, "/Docs");

		await DoubleClickRowAsync(cut, "/Docs/a.docx", new MouseEventArgs { CtrlKey = true, Detail = 2 });

		_doubleClicks.Should().Equal("item /Docs/a.docx", "file /Docs/a.docx");
		_fileDoubleClick!.MouseArgs.CtrlKey.Should().BeTrue();
		_fileDoubleClick.MouseArgs.MetaKey.Should().BeFalse();
		_fileDoubleClick.MouseArgs.Detail.Should().Be(2);
	}

	/// <summary>Double-clicking a folder opens it, as before, and raises neither event.</summary>
	[Fact]
	public async Task FileDoubleClick_IsNotRaisedForAFolder()
	{
		var cut = RenderWithFileDoubleClick();

		await DoubleClickRowAsync(cut, "/Docs", new MouseEventArgs { CtrlKey = true });

		cut.Instance.FolderPath.Should().Be("/Docs");
		_doubleClicks.Should().BeEmpty();
	}

	/// <summary>While a row is being renamed, a double-click on a file raises neither event, as before.</summary>
	[Fact]
	public async Task FileDoubleClick_IsNotRaisedWhileEditing()
	{
		var cut = RenderWithFileDoubleClick();
		await NavigateAsync(cut, "/Docs");
		await SelectRowsAsync(cut, "/Docs/a.docx");
		await ClickMenuAsync(TableMenu(cut), "Rename");

		await DoubleClickRowAsync(cut, "/Docs/a.docx", new MouseEventArgs { MetaKey = true });

		Table(cut).Instance.IsEditing.Should().BeTrue();
		_doubleClicks.Should().BeEmpty();
	}

	/// <summary>
	/// A double-click on a folder after ItemDoubleClick was raised for a file without the table's mouse state, as a host
	/// raising the table's DoubleClick itself does, does not raise FileDoubleClick for that earlier file.
	/// </summary>
	[Fact]
	public async Task FileDoubleClick_IsNotRaisedForAnEarlierFileOnALaterFolderDoubleClick()
	{
		var cut = RenderWithFileDoubleClick();
		await NavigateAsync(cut, "/Docs");
		var table = Table(cut);
		await table.InvokeAsync(() => table.Instance.DoubleClick.InvokeAsync(table.Instance.ItemsToDisplay.Single(x => x.Name == "a.docx")));

		await DoubleClickRowAsync(cut, "/Docs/Sub", new MouseEventArgs { CtrlKey = true });

		cut.Instance.FolderPath.Should().Be("/Docs/Sub");
		_doubleClicks.Should().Equal("item /Docs/a.docx");
	}
}

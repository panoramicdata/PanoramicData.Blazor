using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDContextMenu shows an item's <see cref="MenuItem.ToolTip"/> as its title, enabled or disabled, and an item without
/// one has no title at all, so its markup is as before.
/// </summary>
public partial class PDContextMenuTests
{
	private static List<MenuItem> ToolTipItems() =>
	[
		new MenuItem { Key = "open", Text = "Open", ToolTip = "Opens the file" },
		new MenuItem { Key = "edit", Text = "Edit", IsDisabled = true, ToolTip = "Choose one file to edit it" },
		new MenuItem { IsSeparator = true, ToolTip = "Not shown" },
		new MenuItem { Key = "plain", Text = "Plain" },
		new MenuItem { Key = "custom", Content = "<b>Custom</b>", ToolTip = "Custom content" }
	];

	private IRenderedComponent<PDContextMenu> RenderToolTipMenu(Action<MenuItem> itemClick)
		=> Render<PDContextMenu>(parameters => parameters
			.Add(p => p.Items, ToolTipItems())
			.Add(p => p.ItemClick, itemClick));

	/// <summary>An item's tooltip is its row's title, for a disabled item too; an item with none has no title.</summary>
	[Fact]
	public void An_items_tooltip_is_its_rows_title_whether_enabled_or_not()
	{
		var component = RenderToolTipMenu(_ => { });

		component.FindAll(".pdcontextmenuitem").Select(item => item.GetAttribute("title"))
			.Should().Equal("Opens the file", "Choose one file to edit it", null, "Custom content");
		component.Find(".pdcontextmenuseparator").HasAttribute("title").Should().BeFalse();
	}

	/// <summary>A disabled item with a tooltip, which takes the pointer so its tooltip shows, still cannot be chosen.</summary>
	[Fact]
	public async Task A_disabled_item_with_a_tooltip_still_cannot_be_chosen()
	{
		MenuItem? clicked = null;
		var component = RenderToolTipMenu(item => clicked = item);

		await component.InvokeAsync(() => component.Find(".pdcontextmenuitem.disabled").ClickAsync(new MouseEventArgs()));

		clicked.Should().BeNull();
		_module.Invocations["hideMenu"].Should().BeEmpty();
	}
}

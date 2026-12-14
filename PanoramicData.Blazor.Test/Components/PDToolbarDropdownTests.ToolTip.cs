using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDToolbarDropdown shows an item's <see cref="MenuItem.ToolTip"/> as its row's title, enabled or disabled, and a row
/// without one has no title at all, so its markup is as before.
/// </summary>
public partial class PDToolbarDropdownTests
{
	private static List<MenuItem> ToolTipItems() =>
	[
		new MenuItem { Key = "open", Text = "Open", ToolTip = "Opens the file" },
		new MenuItem { Key = "edit", Text = "Edit", IsDisabled = true, ToolTip = "Choose one file to edit it" },
		new MenuItem { IsSeparator = true, ToolTip = "Not shown" },
		new MenuItem { Key = "plain", Text = "Plain" },
		new MenuItem { Key = "custom", Content = "<b>Custom</b>", ToolTip = "Custom content" }
	];

	/// <summary>An item's tooltip is its row's title, for a disabled item too; a row with none has no title.</summary>
	[Fact]
	public void An_items_tooltip_is_its_rows_title_whether_enabled_or_not()
	{
		var component = RenderDropdown(ToolTipItems());

		component.FindAll("tr.pddropdownmenuitem").Select(row => row.GetAttribute("title"))
			.Should().Equal("Opens the file", "Choose one file to edit it", null, "Custom content");
		component.Find("tr.pddropdownseparator").HasAttribute("title").Should().BeFalse();
	}

	/// <summary>A disabled item with a tooltip, which takes the pointer so its tooltip shows, still raises no click.</summary>
	[Fact]
	public async Task A_disabled_item_with_a_tooltip_still_raises_no_click()
	{
		var component = RenderDropdown(ToolTipItems());

		await component.Find("tr.pddropdownmenuitem.disabled").ClickAsync(new MouseEventArgs());

		_clicks.Should().BeEmpty();
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Arguments;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// PDTable's RowDoubleClick: raised whenever DoubleClick is, straight after it, with the row's item and the mouse state.
/// </summary>
public partial class PDTableTests
{
	/// <summary>A double-click raises RowDoubleClick after DoubleClick, with the row's item and the mouse state.</summary>
	[Fact]
	public async Task A_double_click_raises_RowDoubleClick_after_DoubleClick_with_the_item_and_the_mouse_state()
	{
		var events = new List<string>();
		TableRowMouseEventArgs<Item>? raised = null;
		var table = RenderTable(p => p
			.Add(x => x.DoubleClick, item => events.Add($"double {item.Name}"))
			.Add(x => x.RowDoubleClick, args =>
			{
				events.Add($"row double {args.Item.Name}");
				raised = args;
			}));

		await Rows(table)[1].DoubleClickAsync(new MouseEventArgs { CtrlKey = true, MetaKey = true, Detail = 2 });

		events.Should().Equal("double Beta", "row double Beta");
		raised!.Item.Should().BeSameAs(table.Instance.ItemsToDisplay[1]);
		raised.MouseArgs.CtrlKey.Should().BeTrue();
		raised.MouseArgs.MetaKey.Should().BeTrue();
		raised.MouseArgs.ShiftKey.Should().BeFalse();
		raised.MouseArgs.Detail.Should().Be(2);
	}

	/// <summary>A disabled table raises neither DoubleClick nor RowDoubleClick.</summary>
	[Fact]
	public async Task A_disabled_table_raises_no_RowDoubleClick()
	{
		var raised = 0;
		var table = RenderTable(p => p
			.Add(x => x.IsEnabled, false)
			.Add(x => x.DoubleClick, _ => raised++)
			.Add(x => x.RowDoubleClick, _ => raised++));

		await Rows(table)[0].DoubleClickAsync(new MouseEventArgs { CtrlKey = true });

		raised.Should().Be(0);
	}

	/// <summary>With EditOnDoubleClick a double-click still begins the edit, and RowDoubleClick still follows DoubleClick.</summary>
	[Fact]
	public async Task With_EditOnDoubleClick_a_double_click_edits_and_raises_RowDoubleClick()
	{
		TableRowMouseEventArgs<Item>? raised = null;
		var table = RenderEditable(p => p
			.Add(x => x.EditOnDoubleClick, true)
			.Add(x => x.RowDoubleClick, args => raised = args));
		MouseUp(table, 0);

		await Rows(table)[0].DoubleClickAsync(new MouseEventArgs { ShiftKey = true });

		table.Instance.IsEditing.Should().BeTrue();
		raised!.Item.Name.Should().Be("Alpha");
		raised.MouseArgs.ShiftKey.Should().BeTrue();
	}
}

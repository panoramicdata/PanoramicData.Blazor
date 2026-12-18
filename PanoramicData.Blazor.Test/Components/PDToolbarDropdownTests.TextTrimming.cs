using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// PDToolbarDropdown's text trimming: an item can have its text cut at the end, or cut in the middle as a file path, and
/// then shows it as plain text, with its full text as the tooltip.
/// </summary>
public partial class PDToolbarDropdownTests
{
	private IRenderedComponent<PDToolbarDropdown> RenderInSubmenu(string text, MenuTextTrimming trimming)
		=> RenderDropdown([Parent(new MenuItem { Key = "file", Text = text, TextTrimming = trimming })]);

	/// <summary>End trimming shows the text in its own span, and the full text as the row's tooltip.</summary>
	[Fact]
	public void End_trimming_shows_the_text_with_the_full_text_as_its_tooltip()
	{
		const string text = "Quarterly report for the whole estate";
		var component = RenderDropdown([new MenuItem { Key = "report", Text = text, TextTrimming = MenuTextTrimming.End }]);

		component.Find("span.pddropdownmenuitem-trim-end").TextContent.Should().Be(text);
		component.Find("tr.pddropdownmenuitem").GetAttribute("title").Should().Be(text);
	}

	/// <summary>An item's own tooltip is shown rather than its trimmed text.</summary>
	[Fact]
	public void An_items_own_tooltip_wins_over_its_text()
	{
		var component = RenderDropdown([new MenuItem { Key = "file", Text = "1 report.docx", ToolTip = @"D:\Reports\report.docx", TextTrimming = MenuTextTrimming.Path }]);

		component.Find("tr.pddropdownmenuitem").GetAttribute("title").Should().Be(@"D:\Reports\report.docx");
	}

	/// <summary>Path trimming keeps the first folder and the last folder with the file name, around the folders between.</summary>
	[Theory]
	[InlineData(@"D:\Source\ReportMagic\ReportMagic.Web\Pages\BouncedRecipients.razor", @"D:\", @"Source\ReportMagic\ReportMagic.Web\", @"Pages\BouncedRecipients.razor")]
	[InlineData("/Reports/Monthly/Customers/Summary.docx", "/Reports/", "Monthly/", "Customers/Summary.docx")]
	[InlineData(@"\\server\share\folder\sub\file.txt", @"\\server\", @"share\folder\", @"sub\file.txt")]
	[InlineData(@"1 D:\a\b\c\d.txt", @"1 D:\", @"a\b\", @"c\d.txt")]
	public void Path_trimming_splits_the_path_into_start_middle_and_end(string text, string start, string middle, string end)
	{
		var component = RenderInSubmenu(text, MenuTextTrimming.Path);

		var path = component.Find(".pddropdownsubmenu span.pddropdownmenuitem-trim-path");
		path.QuerySelector(".pddropdownmenuitem-path-start")!.TextContent.Should().Be(start);
		path.QuerySelector(".pddropdownmenuitem-path-middle")!.TextContent.Should().Be(middle);
		path.QuerySelector(".pddropdownmenuitem-path-end")!.TextContent.Should().Be(end);
		component.Find(".pddropdownsubmenu tr.pddropdownmenuitem").GetAttribute("title").Should().Be(text);
	}

	/// <summary>A path with no folders between its first and last is cut at the end instead.</summary>
	[Theory]
	[InlineData("README.md")]
	[InlineData(@"C:\Temp\notes.txt")]
	[InlineData(@"D:\a\b\")]
	public void A_path_with_no_middle_falls_back_to_end_trimming(string text)
	{
		var component = RenderInSubmenu(text, MenuTextTrimming.Path);

		component.Find(".pddropdownsubmenu span.pddropdownmenuitem-trim-end").TextContent.Should().Be(text);
		component.FindAll(".pddropdownmenuitem-trim-path").Should().BeEmpty();
	}

	/// <summary>A path is a file's name, so it is shown exactly as given, ampersands and all, and so is its tooltip.</summary>
	[Fact]
	public void Path_trimming_keeps_ampersands_in_a_file_name()
	{
		const string text = @"D:\Films\Cartoons\Tom && Jerry.docx";
		var component = RenderInSubmenu(text, MenuTextTrimming.Path);

		component.Find(".pddropdownmenuitem-path-end").TextContent.Should().Be(@"Cartoons\Tom && Jerry.docx");
		component.Find(".pddropdownsubmenu tr.pddropdownmenuitem").GetAttribute("title").Should().Be(text);
	}

	/// <summary>End trimming drops only the first accelerator marker, as an untrimmed item underlines only the first.</summary>
	[Fact]
	public void End_trimming_drops_only_the_first_accelerator_marker()
	{
		var component = RenderInSubmenu("Save &&As && more", MenuTextTrimming.End);

		component.Find(".pddropdownmenuitem-trim-end").TextContent.Should().Be("Save As && more");
	}

	/// <summary>
	/// Trimmed text, such as the name of a file a person chose, is shown as text and never as markup; the accelerator
	/// marker is dropped.
	/// </summary>
	[Theory]
	[InlineData(MenuTextTrimming.End, "<i>Name</i> &&Save", ".pddropdownmenuitem-trim-end", "<i>Name</i> Save", "i")]
	[InlineData(MenuTextTrimming.Path, @"D:\<b>x</b>\R&D\y\z.txt", ".pddropdownmenuitem-path-middle", @"<b>x</b>\R&D\", "b")]
	public void Trimmed_text_is_shown_as_text_not_markup(MenuTextTrimming trimming, string text, string selector, string shown, string element)
	{
		var component = RenderInSubmenu(text, trimming);

		var row = component.Find(".pddropdownsubmenu tr.pddropdownmenuitem");
		row.QuerySelector(element).Should().BeNull();
		row.QuerySelector(selector)!.TextContent.Should().Be(shown);
	}
}

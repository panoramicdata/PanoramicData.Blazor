using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// An untitled document is renamed in its tab: a double-click on its title opens a box, Enter or leaving it keeps the
/// new title, Escape or a blank one changes nothing. A saved document's title is its file name and stays.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private static readonly PDStudioDocument[] _untitled =
	[
		new("u", "Untitled 1") { IsUntitled = true },
		new("s", "Saved.rmscript")
	];

	private (IRenderedComponent<PDStudioDocumentTabs> Component, List<PDStudioDocumentRenamedEventArgs> Renames) RenderRenamable()
	{
		var renames = new List<PDStudioDocumentRenamedEventArgs>();
		var component = RenderStrip(_untitled, p => p.Add(x => x.Renamed, rename => renames.Add(rename)));
		return (component, renames);
	}

	private static AngleSharp.Dom.IElement StartRenaming(IRenderedComponent<PDStudioDocumentTabs> component)
	{
		TabOf(component, "u").QuerySelector(".pd-studio-doc-tab-title")!.DoubleClick();
		return component.Find(".pd-studio-doc-tab-rename");
	}

	/// <summary>A double-click on an untitled title opens a box holding it, ready to type over; Enter keeps the new
	/// title, trimmed.</summary>
	[Fact]
	public void Double_clicking_an_untitled_title_renames_it_on_Enter_with_the_title_trimmed()
	{
		var (component, renames) = RenderRenamable();

		var box = StartRenaming(component);
		box.GetAttribute("value").Should().Be("Untitled 1");
		ArgumentsOf("edit").Should().ContainSingle();
		TabOf(component, "u").GetAttribute("draggable").Should().Be("false");
		box.Input("  Ticket Summary  ");
		component.Find(".pd-studio-doc-tab-rename").KeyDown(new KeyboardEventArgs { Key = "Enter" });

		renames.Should().Equal(new PDStudioDocumentRenamedEventArgs("u", "Ticket Summary"));
		component.FindAll(".pd-studio-doc-tab-rename").Should().BeEmpty();
	}

	/// <summary>Escape, or a title left blank, closes the box and renames nothing.</summary>
	[Theory]
	[InlineData("Ticket Summary", "Escape")]
	[InlineData("   ", "Enter")]
	public void Escape_or_a_blank_title_renames_nothing(string typed, string key)
	{
		var (component, renames) = RenderRenamable();

		StartRenaming(component).Input(typed);
		component.Find(".pd-studio-doc-tab-rename").KeyDown(new KeyboardEventArgs { Key = key });

		renames.Should().BeEmpty();
		component.FindAll(".pd-studio-doc-tab-rename").Should().BeEmpty();
	}

	/// <summary>Leaving the box keeps the new title, as Enter does.</summary>
	[Fact]
	public void Leaving_the_box_keeps_the_new_title()
	{
		var (component, renames) = RenderRenamable();

		StartRenaming(component).Input("Device Summary");
		component.Find(".pd-studio-doc-tab-rename").Blur();

		renames.Should().Equal(new PDStudioDocumentRenamedEventArgs("u", "Device Summary"));
	}

	/// <summary>A saved document's title is its file name, so a double-click on it opens nothing.</summary>
	[Fact]
	public void Double_clicking_a_saved_title_does_nothing()
	{
		var (component, renames) = RenderRenamable();

		TabOf(component, "s").QuerySelector(".pd-studio-doc-tab-title")!.DoubleClick();

		component.FindAll(".pd-studio-doc-tab-rename").Should().BeEmpty();
		ArgumentsOf("edit").Should().BeEmpty();
		renames.Should().BeEmpty();
	}
}

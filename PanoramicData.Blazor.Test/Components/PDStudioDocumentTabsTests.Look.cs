using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// The strip's look is the host's choice: Underline, as it always was, unless the options ask for Filled; and a document
/// can give its own tab classes, such as one that colours its bar.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private static PDStudioOptions FilledOptions() => new() { DocumentTabStyle = PDStudioDocumentTabStyle.Filled };

	/// <summary>The tabs are underlined unless the host asks otherwise, and the strip carries no class for it.</summary>
	[Fact]
	public void Underline_IsTheDefault_AndAddsNoClass()
	{
		var component = RenderStrip(_three);

		new PDStudioOptions().DocumentTabStyle.Should().Be(PDStudioDocumentTabStyle.Underline);
		component.Find(".pd-studio-doc-tabs").GetAttribute("class").Should().Be("pd-studio-doc-tabs");
	}

	/// <summary>Filled adds its class to the strip, beside the host's own.</summary>
	[Fact]
	public void Filled_AddsTheFilledClassToTheStrip()
	{
		var component = RenderStrip(_three, p => p.Add(x => x.Options, FilledOptions()).Add(x => x.CssClass, "host-strip"));

		component.Find(".pd-studio-doc-tabs").ClassList.Should()
			.Contain("pd-studio-doc-tabs-filled").And.Contain("host-strip");
	}

	/// <summary>A document's own class is added to its tab, after the strip's.</summary>
	[Fact]
	public void ADocumentsCssClass_IsAddedToItsTab()
	{
		var component = RenderStrip([new("a", "Run.rmscript") { CssClass = "kind-run" }, new("b", "Plain.rmscript")], p => p.Add(x => x.ChosenKey, "a"));

		TabOf(component, "a").GetAttribute("class").Should().Be("pd-studio-doc-tab active kind-run");
		TabOf(component, "b").GetAttribute("class").Should().Be("pd-studio-doc-tab");
	}

	/// <summary>A class that is null, empty or only spaces adds nothing, so the tab's class is as it always was.</summary>
	/// <param name="cssClass">The document's class.</param>
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void ABlankCssClass_AddsNothing(string? cssClass)
	{
		var component = RenderStrip(
		[
			new("a", "Untitled 1") { IsUntitled = true, IsUnsaved = true, CssClass = cssClass },
			new("b", "Untitled 2") { IsUntitled = true, IsUnsaved = true }
		]);

		TabOf(component, "a").GetAttribute("class").Should().Be("pd-studio-doc-tab pd-studio-doc-tab-untitled pd-studio-doc-tab-unsaved")
			.And.Be(TabOf(component, "b").GetAttribute("class"));
	}

	/// <summary>A tab with no tooltip of its own has its whole title as its tooltip, however long, so a title cut short by
	/// the tab's width can still be read.</summary>
	[Fact]
	public void ATabsToolTip_HoldsItsWholeTitle()
	{
		var title = string.Concat(Enumerable.Repeat("Quarterly", 12)) + "Overview.sql";
		var component = RenderStrip([new("a", title) { IsReadOnly = true }]);

		title.Should().HaveLength(120);
		TabOf(component, "a").GetAttribute("title").Should().Be(title);
		TabOf(component, "a").QuerySelector(".pd-studio-doc-tab-title")!.TextContent.Should().Be(title);
	}

	/// <summary>A class with spaces around or between its names is added name by name, with no empty ones.</summary>
	/// <param name="cssClass">The document's class.</param>
	/// <param name="added">The names added, one space apart.</param>
	[Theory]
	[InlineData("  a  b ", "a b")]
	[InlineData(" kind-run ", "kind-run")]
	[InlineData("a\tb\nc", "a b c")]
	public void ACssClassWithSpaces_IsAddedTrimmed(string cssClass, string added)
	{
		var component = RenderStrip([new("a", "Alpha.rmscript") { CssClass = cssClass }]);

		TabOf(component, "a").GetAttribute("class").Should().Be($"pd-studio-doc-tab {added}");
	}
}

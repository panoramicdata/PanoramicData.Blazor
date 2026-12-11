using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// A read-only document's tab shows a lock after its title, hidden from screen readers, which hear the option's text
/// instead; every other tab is as it was.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private static string[] ChildClassesOf(AngleSharp.Dom.IElement element)
		=> [.. element.Children.Select(child => child.ClassList[0] ?? string.Empty)];

	/// <summary>A strip whose documents are not read-only shows no lock and reads as before.</summary>
	[Fact]
	public void No_tab_shows_a_lock_by_default()
	{
		var component = RenderStrip(_three);

		component.FindAll(".pd-studio-doc-tab-lock").Should().BeEmpty();
		component.FindAll(".pd-studio-doc-tab-lock-text").Should().BeEmpty();
		component.FindAll("[role=tab]").Select(tab => tab.TextContent).Should().Equal("Alpha.rmscript", "Beta.rmscript", "Gamma.rmscript");
		new PDStudioDocument("a", "Alpha.rmscript").IsReadOnly.Should().BeFalse();
	}

	/// <summary>A read-only document's tab shows the lock straight after its title; another document's does not.</summary>
	[Fact]
	public void A_read_only_documents_tab_shows_a_lock_after_its_title()
	{
		var component = RenderStrip([new("r", "Locked.rmscript") { IsReadOnly = true }, new("w", "Open.rmscript")]);

		var locked = TabOf(component, "r");
		locked.QuerySelectorAll(".pd-studio-doc-tab-lock").Should().ContainSingle();
		locked.QuerySelector(".pd-studio-doc-tab-title")!.NextElementSibling!.ClassList.Should().Contain("pd-studio-doc-tab-lock");
		TabOf(component, "w").QuerySelector(".pd-studio-doc-tab-lock").Should().BeNull();
	}

	/// <summary>The lock carries its stable class, and its icon is the option's, by default a Font Awesome lock.</summary>
	[Fact]
	public void The_lock_has_its_stable_class_and_the_options_icon()
	{
		var documents = new PDStudioDocument[] { new("r", "Locked.rmscript") { IsReadOnly = true } };
		var plain = RenderStrip(documents);
		var custom = RenderStrip(documents, p => p.Add(x => x.Options, new PDStudioOptions { ReadOnlyDocumentIconCssClass = "fas fa-user-lock" }));

		plain.Find(".pd-studio-doc-tab-lock > i.pd-studio-doc-tab-lock-icon.fas.fa-lock").Should().NotBeNull();
		var icon = custom.Find(".pd-studio-doc-tab-lock > i.pd-studio-doc-tab-lock-icon");
		icon.ClassList.Should().Contain("fas").And.Contain("fa-user-lock").And.NotContain("fa-lock");
	}

	/// <summary>
	/// The icon is hidden from screen readers; the option's text, after the title, says the document is read-only, and the
	/// tab's tooltip stays the host's own.
	/// </summary>
	[Fact]
	public void The_icon_is_hidden_from_screen_readers_which_hear_the_options_text()
	{
		var documents = new PDStudioDocument[] { new("r", "Locked.rmscript") { IsReadOnly = true, ToolTip = "/Library/Locked.rmscript" } };
		var plain = RenderStrip(documents);
		var custom = RenderStrip(documents, p => p.Add(x => x.Options, new PDStudioOptions { ReadOnlyDocumentText = "Locked for editing" }));

		plain.Find("i.pd-studio-doc-tab-lock-icon").GetAttribute("aria-hidden").Should().Be("true");
		plain.Find(".pd-studio-doc-tab-lock").HasAttribute("aria-hidden").Should().BeFalse();
		plain.Find(".pd-studio-doc-tab-lock-text").TextContent.Trim().Should().Be("Read-only");
		TabOf(plain, "r").TextContent.Should().Be("Locked.rmscript Read-only");
		TabOf(plain, "r").GetAttribute("title").Should().Be("/Library/Locked.rmscript");
		TabOf(custom, "r").TextContent.Should().Be("Locked.rmscript Locked for editing");
	}

	/// <summary>The lock comes after the title and any folder hint, and before the close slot with its dot and ×.</summary>
	[Fact]
	public void The_lock_comes_after_the_title_and_folder_and_before_the_dot_and_close()
	{
		var component = RenderStrip(
		[
			new("a", "Settings.rmscript") { Folder = "Ticket Summary", IsReadOnly = true, IsUnsaved = true, IconCssClass = "fas fa-file-code" },
			new("b", "Settings.rmscript") { Folder = "Device Summary" },
			new("c", "Main.rmscript") { IsReadOnly = true, IsUnsaved = true }
		]);

		ChildClassesOf(TabOf(component, "a")).Should().Equal(
			"pd-studio-doc-tab-icon", "pd-studio-doc-tab-title", "pd-studio-doc-tab-folder", "pd-studio-doc-tab-lock", "pd-studio-doc-tab-close-slot");
		ChildClassesOf(TabOf(component, "c")).Should().Equal("pd-studio-doc-tab-title", "pd-studio-doc-tab-lock", "pd-studio-doc-tab-close-slot");
		ChildClassesOf(TabOf(component, "c").QuerySelector(".pd-studio-doc-tab-close-slot")!)
			.Should().Equal("pd-studio-doc-tab-unsaved-dot", "pd-studio-doc-tab-close");
	}
}

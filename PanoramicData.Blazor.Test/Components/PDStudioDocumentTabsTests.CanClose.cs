using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// A document the host says cannot be closed has no ×, chosen or not, and a middle-click on its tab asks nothing; every
/// other tab is as it was.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private static readonly PDStudioDocument[] _oneFixed =
	[
		new("fixed", "Untitled 1") { IsUntitled = true, CanClose = false },
		new("changed", "Untitled 2") { IsUntitled = true, IsUnsaved = true, CanClose = false },
		new("c", "Gamma.rmscript")
	];

	/// <summary>A tab that cannot be closed has no ×, chosen or not, and keeps its unsaved dot; others keep theirs.</summary>
	[Fact]
	public void A_tab_that_cannot_be_closed_has_no_close_button_and_keeps_its_unsaved_dot()
	{
		var component = RenderStrip(_oneFixed, p => p.Add(x => x.ChosenKey, "fixed"));

		var chosen = TabOf(component, "fixed");
		chosen.QuerySelector(".pd-studio-doc-tab-close").Should().BeNull();
		chosen.ClassList.Should().Contain("pd-studio-doc-tab-no-close");
		var changed = TabOf(component, "changed");
		changed.QuerySelector(".pd-studio-doc-tab-close").Should().BeNull();
		changed.QuerySelector(".pd-studio-doc-tab-close-slot .pd-studio-doc-tab-unsaved-dot").Should().NotBeNull();
		var other = TabOf(component, "c");
		other.QuerySelector(".pd-studio-doc-tab-close-slot .pd-studio-doc-tab-close").Should().NotBeNull();
		other.ClassList.Should().NotContain("pd-studio-doc-tab-no-close");
	}

	/// <summary>Neither a click nor a middle-click on a tab that cannot be closed asks to close it; the click still
	/// chooses it, and a tab that can be closed still asks.</summary>
	[Fact]
	public async Task A_tab_that_cannot_be_closed_never_asks_to_close()
	{
		var chosen = new List<string>();
		var closing = new List<string>();
		var component = RenderStrip(_oneFixed, p => p
			.Add(x => x.Chosen, key => chosen.Add(key))
			.Add(x => x.CloseRequested, key => closing.Add(key)));

		TabOf(component, "changed").Click();
		await component.InvokeAsync(() => component.Instance.OnMiddleClickAsync("fixed"));
		await component.InvokeAsync(() => component.Instance.OnMiddleClickAsync("changed"));

		closing.Should().BeEmpty();
		chosen.Should().Equal("changed");

		await component.InvokeAsync(() => component.Instance.OnMiddleClickAsync("c"));
		TabOf(component, "c").QuerySelector(".pd-studio-doc-tab-close")!.Click();

		closing.Should().Equal("c", "c");
	}

	/// <summary>Delete on a tab that can be closed asks to close it, and on one that cannot, asks nothing.</summary>
	[Fact]
	public void Delete_closes_a_tab_that_can_be_closed()
	{
		var closing = new List<string>();
		var component = RenderStrip(_oneFixed, p => p.Add(x => x.CloseRequested, key => closing.Add(key)));

		TabOf(component, "c").KeyDown(new KeyboardEventArgs { Key = "Delete" });
		TabOf(component, "fixed").KeyDown(new KeyboardEventArgs { Key = "Delete" });

		closing.Should().Equal("c");
	}

	/// <summary>The × is not a button, which would be interactive content inside a tab, and is hidden from assistive technology.</summary>
	[Fact]
	public void The_close_mark_is_not_a_button_inside_the_tab()
	{
		var component = RenderStrip(_oneFixed);

		var mark = TabOf(component, "c").QuerySelector(".pd-studio-doc-tab-close")!;

		mark.LocalName.Should().NotBe("button");
		mark.GetAttribute("aria-hidden").Should().Be("true");
		TabOf(component, "c").GetAttribute("aria-keyshortcuts").Should().Be("Delete");
		TabOf(component, "fixed").HasAttribute("aria-keyshortcuts").Should().BeFalse();
		TabOf(component, "c").QuerySelectorAll("button, a, input, [tabindex]:not([role=tab])").Should().BeEmpty();
	}

	/// <summary>A document can be closed unless its host says otherwise.</summary>
	[Fact]
	public void A_document_can_be_closed_by_default()
		=> new PDStudioDocument("a", "Alpha.rmscript").CanClose.Should().BeTrue();
}

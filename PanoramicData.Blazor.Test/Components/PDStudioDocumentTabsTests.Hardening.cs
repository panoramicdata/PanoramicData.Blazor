using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// What a host gives the strip that breaks its contract never ends the circuit: documents with repeated or missing keys
/// or titles, no documents at all, and option texts that are not valid formats.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	/// <summary>Documents with a repeated or missing key show one tab, or none, rather than ending the circuit as the tabs
	/// are put in their new order.</summary>
	[Fact]
	public void Documents_with_repeated_or_missing_keys_show_one_tab_each()
	{
		var component = RenderStrip(_three);

		component.Render(p => p.Add(x => x.Documents, [_three[2], _three[0], _three[0] with { Title = "Copy" }, new PDStudioDocument(null!, "No key")]));

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("repeated keys must not end the circuit");
		component.FindAll("[role=tab]").Select(tab => tab.GetAttribute("data-key")).Should().Equal("c", "a");
	}

	/// <summary>No documents at all, given as null, is an empty strip.</summary>
	[Fact]
	public void Documents_given_as_null_are_an_empty_strip()
	{
		var component = RenderStrip(null!);

		component.FindAll("[role=tab]").Should().BeEmpty();
		Renderer.UnhandledException.IsCompleted.Should().BeFalse();
	}

	/// <summary>An option text that is not a valid format is shown as it is, rather than throwing as the strip renders.</summary>
	[Theory]
	[InlineData("{doc} is running")]
	[InlineData("{1} is running")]
	[InlineData(null)]
	public void A_running_tooltip_that_is_not_a_valid_format_is_shown_as_it_is(string? toolTip)
	{
		var component = RenderStrip(_three, p => p
			.Add(x => x.RunningKey, "a")
			.Add(x => x.Options, new PDStudioOptions { RunningElsewhereToolTip = toolTip! }));

		TabOf(component, "a").QuerySelector(".pd-studio-doc-tab-dot-running")!.GetAttribute("title").Should().Be(toolTip ?? string.Empty);
	}

	/// <summary>An untitled document with no title renames from an empty box, and Enter with nothing typed changes nothing.</summary>
	[Fact]
	public void An_untitled_document_with_no_title_renames_from_an_empty_box()
	{
		var renames = new List<PDStudioDocumentRenamedEventArgs>();
		var component = RenderStrip([new PDStudioDocument("u", null!) { IsUntitled = true }], p => p.Add(x => x.Renamed, rename => renames.Add(rename)));

		TabOf(component, "u").QuerySelector(".pd-studio-doc-tab-title")!.DoubleClick();
		component.Find(".pd-studio-doc-tab-rename").KeyDown(new KeyboardEventArgs { Key = "Enter" });

		renames.Should().BeEmpty();
		Renderer.UnhandledException.IsCompleted.Should().BeFalse();
	}
}

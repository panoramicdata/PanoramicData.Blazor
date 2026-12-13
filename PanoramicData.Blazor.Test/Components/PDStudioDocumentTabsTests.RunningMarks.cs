using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// With ShowRunningOnArrowsAndList, the running document is marked beyond its own tab: the overflow arrow on the side it
/// is hidden pulses and names it, and its entry in the open tabs list pulses and says it is running. Off, nothing changes.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private const string RunningArrow = "pd-studio-doc-tabs-arrow-running";

	private static PDStudioOptions RunningMarksOptions() => new() { ShowRunningOnArrowsAndList = true, ShowDocumentList = true };

	private IRenderedComponent<PDStudioDocumentTabs> RenderRunning(string? runningKey, PDStudioOptions options)
		=> RenderStrip(_five, p => p
			.Add(x => x.Options, options)
			.Add(x => x.ChosenKey, "c")
			.Add(x => x.RunningKey, runningKey));

	private static bool[] RunningArrowsOf(IRenderedComponent<PDStudioDocumentTabs> component)
		=> [.. component.FindAll(".pd-studio-doc-tabs-arrow").Select(arrow => arrow.ClassList.Contains(RunningArrow))];

	private static string?[] ArrowToolTipsOf(IRenderedComponent<PDStudioDocumentTabs> component)
		=> [.. component.FindAll(".pd-studio-doc-tabs-arrow").Select(arrow => arrow.GetAttribute("title"))];

	/// <summary>Off by default: the arrows and the list's entries are exactly as they were, a running tab hidden or not.</summary>
	[Fact]
	public async Task RunningMarks_AreOffByDefault()
	{
		new PDStudioOptions().ShowRunningOnArrowsAndList.Should().BeFalse();
		var component = RenderRunning("e", new PDStudioOptions { ShowDocumentList = true });

		await ReportHiddenAsync(component, ["a"], ["d", "e"]);

		var arrows = component.FindAll(".pd-studio-doc-tabs-arrow");
		arrows.Select(arrow => arrow.GetAttribute("class")).Should()
			.Equal("pd-studio-doc-tabs-arrow pd-studio-doc-tabs-arrow-unsaved", "pd-studio-doc-tabs-arrow");
		arrows.Select(arrow => arrow.GetAttribute("title")).Should().Equal("Earlier tabs", "Later tabs");
		arrows.Select(arrow => arrow.GetAttribute("aria-label")).Should().Equal("Earlier tabs", "Later tabs");

		OpenList(component);
		var entry = EntryOf(component, "e");
		entry.GetAttribute("class").Should().Be("pd-studio-doc-tabs-list-entry");
		entry.HasAttribute("title").Should().BeFalse();
		entry.Children.Select(child => child.ClassName).Should().Equal("pd-studio-doc-tabs-list-title", "pd-studio-doc-tabs-list-marks");
		component.FindAll(".pd-studio-doc-tabs-list-menu .pd-studio-doc-tab-dot").Should().BeEmpty();
	}

	/// <summary>The arrow on the side hiding the running document pulses, and its tooltip and label name that document; the
	/// mark moves with the document as the strip scrolls.</summary>
	[Fact]
	public async Task TheArrowHidingTheRunningDocument_PulsesAndNamesIt()
	{
		var component = RenderRunning("e", RunningMarksOptions());

		await ReportHiddenAsync(component, ["b"], ["d", "e"]);

		RunningArrowsOf(component).Should().Equal(false, true);
		ArrowToolTipsOf(component).Should().Equal("Earlier tabs", "Later tabs. Running: Epsilon.rmscript");
		component.FindAll(".pd-studio-doc-tabs-arrow").Select(arrow => arrow.GetAttribute("aria-label")).Should()
			.Equal("Earlier tabs", "Later tabs. Running: Epsilon.rmscript");

		await ReportHiddenAsync(component, ["d", "e"], []);

		RunningArrowsOf(component).Should().Equal(true, false);
		ArrowToolTipsOf(component).Should().Equal("Earlier tabs. Running: Epsilon.rmscript", "Later tabs");
	}

	/// <summary>No arrow pulses while the running document's tab is in sight, or while nothing runs.</summary>
	[Fact]
	public async Task NoArrowPulses_WhileTheRunningTabIsInSight_OrNothingRuns()
	{
		var component = RenderRunning("c", RunningMarksOptions());

		await ReportHiddenAsync(component, ["a", "b"], ["d", "e"]);

		RunningArrowsOf(component).Should().Equal(false, false);
		ArrowToolTipsOf(component).Should().Equal("Earlier tabs", "Later tabs");

		component.Render(p => p.Add(x => x.RunningKey, (string?)null));
		await ReportHiddenAsync(component, ["a", "b"], ["c", "d", "e"]);

		RunningArrowsOf(component).Should().Equal(false, false);
		ArrowToolTipsOf(component).Should().Equal("Earlier tabs", "Later tabs");
	}

	/// <summary>An unsaved tab and the running tab hidden on the same side mark their arrow with both.</summary>
	[Fact]
	public async Task AnUnsavedAndTheRunningTab_HiddenOnOneSide_MarkTheArrowWithBoth()
	{
		var component = RenderRunning("b", RunningMarksOptions());

		await ReportHiddenAsync(component, ["a", "b"], []);

		component.FindAll(".pd-studio-doc-tabs-arrow")[0].ClassList.Should().Contain(["pd-studio-doc-tabs-arrow-unsaved", RunningArrow]);
	}

	/// <summary>The arrow's tooltip follows the host's format, given the arrow's own tooltip and the running document's
	/// title; a format that does not fit is shown as written.</summary>
	[Fact]
	public async Task TheArrowsRunningToolTip_TakesTheOptionsFormat()
	{
		new PDStudioOptions().HiddenRunningDocumentToolTip.Should().Be("{0}. Running: {1}");
		var options = RunningMarksOptions();
		options.HiddenRunningDocumentToolTip = "{1} is running ({0})";
		var component = RenderRunning("e", options);

		await ReportHiddenAsync(component, [], ["e"]);

		ArrowToolTipsOf(component)[1].Should().Be("Epsilon.rmscript is running (Later tabs)");

		options.HiddenRunningDocumentToolTip = "Running: {2}";
		component.Render(p => p.Add(x => x.Options, options));

		ArrowToolTipsOf(component)[1].Should().Be("Running: {2}");
	}

	/// <summary>
	/// In the open tabs list the running document's entry pulses at its left, as its tab does, and says it is running in its
	/// tooltip and to a screen reader; every entry keeps the pulse's slot, so the titles line up.
	/// </summary>
	[Fact]
	public void TheRunningDocumentsEntry_InTheList_PulsesAndSaysRunning()
	{
		new PDStudioOptions().RunningDocumentText.Should().Be("Running");
		var component = RenderRunning("b", RunningMarksOptions());

		OpenList(component);

		var running = EntryOf(component, "b");
		running.ClassList.Should().Contain("pd-studio-doc-tabs-list-entry-running");
		running.GetAttribute("title").Should().Be("Running");
		var slot = running.FirstElementChild!;
		slot.ClassName.Should().Be("pd-studio-doc-tabs-list-running-slot");
		var pulse = slot.QuerySelector(".pd-studio-doc-tab-dot")!;
		pulse.ClassList.Should().Contain("pd-studio-doc-tab-dot-running");
		pulse.GetAttribute("aria-hidden").Should().Be("true");
		running.QuerySelector(".pd-studio-doc-tabs-list-title + .pd-studio-doc-tabs-list-running-text")!.TextContent.Should().Be(" Running");

		foreach (var key in new[] { "a", "c", "d", "e" })
		{
			var entry = EntryOf(component, key);
			entry.FirstElementChild!.ClassName.Should().Be("pd-studio-doc-tabs-list-running-slot");
			entry.FirstElementChild!.ChildElementCount.Should().Be(0);
			entry.HasAttribute("title").Should().BeFalse();
			entry.ClassList.Should().NotContain("pd-studio-doc-tabs-list-entry-running");
			entry.QuerySelector(".pd-studio-doc-tabs-list-running-text").Should().BeNull();
		}
	}

	/// <summary>The entry says the host's own text; with nothing running every entry has an empty slot and no tooltip.</summary>
	[Fact]
	public void TheRunningEntry_TakesTheOptionsText_AndNoEntryIsMarkedWhileNothingRuns()
	{
		var options = RunningMarksOptions();
		options.RunningDocumentText = "In progress";
		var component = RenderRunning("d", options);

		OpenList(component);

		EntryOf(component, "d").GetAttribute("title").Should().Be("In progress");
		EntryOf(component, "d").QuerySelector(".pd-studio-doc-tabs-list-running-text")!.TextContent.Should().Be(" In progress");

		component.Render(p => p.Add(x => x.RunningKey, (string?)null));

		component.FindAll(".pd-studio-doc-tabs-list-running-slot").Should().HaveCount(5).And.OnlyContain(slot => slot.ChildElementCount == 0);
		component.FindAll(".pd-studio-doc-tabs-list-entry[title], .pd-studio-doc-tabs-list-running-text").Should().BeEmpty();
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// With more tabs than fit, ‹ and › show and scroll the strip, each with a dot while an unsaved tab is hidden on its
/// side; the chosen tab is brought into view. Nothing the browser or the host does wrong ends the circuit.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private static readonly PDStudioDocument[] _five =
	[
		new("a", "Alpha.rmscript") { IsUnsaved = true },
		new("b", "Beta.rmscript"),
		new("c", "Gamma.rmscript"),
		new("d", "Delta.rmscript"),
		new("e", "Epsilon.rmscript")
	];

	private static Task ReportHiddenAsync(IRenderedComponent<PDStudioDocumentTabs> component, string[] before, string[] after)
		=> component.InvokeAsync(() => component.Instance.OnOverflowChanged(before, after));

	/// <summary>The strip starts watching its tabs once it is shown, and no arrows show while every tab fits.</summary>
	[Fact]
	public void No_arrows_show_while_every_tab_fits()
	{
		var component = RenderStrip(_five);

		ArgumentsOf("observe").Should().ContainSingle();
		component.FindAll(".pd-studio-doc-tabs-arrow").Should().BeEmpty();
		component.Find(".pd-studio-doc-tabs").ClassList.Should().NotContain("pd-studio-doc-tabs-overflowing");
	}

	/// <summary>Tabs out of sight show both arrows, each greyed while nothing is hidden on its side and carrying a dot
	/// while an unsaved tab is.</summary>
	[Fact]
	public async Task Hidden_tabs_show_the_arrows_with_a_dot_on_the_side_hiding_an_unsaved_tab()
	{
		var component = RenderStrip(_five, p => p.Add(x => x.ChosenKey, "c"));

		await ReportHiddenAsync(component, ["a"], ["e"]);

		var arrows = component.FindAll(".pd-studio-doc-tabs-arrow");
		arrows.Select(arrow => arrow.GetAttribute("title")).Should().Equal("Earlier tabs", "Later tabs");
		arrows.Select(arrow => arrow.ClassList.Contains("pd-studio-doc-tabs-arrow-unsaved")).Should().Equal(true, false);
		component.Find(".pd-studio-doc-tabs").ClassList.Should().Contain("pd-studio-doc-tabs-overflowing");

		await ReportHiddenAsync(component, [], ["d", "e"]);

		arrows = component.FindAll(".pd-studio-doc-tabs-arrow");
		arrows.Select(arrow => arrow.HasAttribute("disabled")).Should().Equal(true, false);
		arrows.Select(arrow => arrow.ClassList.Contains("pd-studio-doc-tabs-arrow-unsaved")).Should().Equal(false, false);

		await ReportHiddenAsync(component, [], []);

		component.FindAll(".pd-studio-doc-tabs-arrow").Should().BeEmpty();
	}

	/// <summary>‹ scrolls back and › forward; + stays after ›, pinned at the end.</summary>
	[Fact]
	public async Task The_arrows_scroll_the_strip_and_plus_stays_after_them()
	{
		var component = RenderStrip(_five, p => p.Add(x => x.ChosenKey, "c"));
		await ReportHiddenAsync(component, ["b"], ["e"]);

		component.FindAll(".pd-studio-doc-tabs-arrow")[0].Click();
		component.FindAll(".pd-studio-doc-tabs-arrow")[1].Click();

		ArgumentsOf("scrollBy").Select(arguments => arguments[1]).Should().Equal(-1, 1);
		component.Find(".pd-studio-doc-tabs").Children.Select(child => child.ClassName)
			.Should().Equal("pd-studio-doc-tabs-arrow", "pd-studio-doc-tabs-scroller", "pd-studio-doc-tabs-arrow", "pd-studio-doc-tabs-add", "pd-studio-doc-tabs-space");
	}

	/// <summary>The chosen tab is brought into view when the strip is shown and whenever another is chosen.</summary>
	[Fact]
	public void Choosing_a_tab_reveals_it()
	{
		var component = RenderStrip(_five, p => p.Add(x => x.ChosenKey, "b"));

		component.Render(p => p.Add(x => x.ChosenKey, "e"));
		component.Render(p => p.Add(x => x.ChosenKey, "e"));

		ArgumentsOf("reveal").Select(arguments => arguments[1]).Should().Equal("b", "e");
	}

	/// <summary>A host handler that throws is logged, and the strip and the circuit carry on.</summary>
	[Fact]
	public async Task A_host_handler_that_throws_leaves_the_circuit_running()
	{
		var component = RenderStrip(_untitled, p => p
			.Add(x => x.Chosen, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.CloseRequested, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.AddRequested, () => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.Renamed, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.Moved, _ => throw new InvalidDataException("The host's handler failed."))
			.Add(x => x.ContextMenu, _ => throw new InvalidDataException("The host's handler failed.")));

		TabOf(component, "s").Click();
		TabOf(component, "s").QuerySelector(".pd-studio-doc-tab-close")!.Click();
		await component.InvokeAsync(() => component.Instance.OnMiddleClickAsync("s"));
		component.Find(".pd-studio-doc-tabs-add").Click();
		TabOf(component, "s").ContextMenu();
		TabOf(component, "s").DragStart();
		TabOf(component, "u").Drop();
		TabOf(component, "s").KeyDown(new KeyboardEventArgs { Key = "Home" });
		StartRenaming(component).Input("Renamed");
		component.Find(".pd-studio-doc-tab-rename").KeyDown(new KeyboardEventArgs { Key = "Enter" });

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing handler must not end the circuit");
		component.FindAll("[role=tab]").Should().HaveCount(2);
	}

	/// <summary>Every call to the strip's script failing, or the page having gone, leaves the circuit running.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Script_calls_that_fail_in_the_browser_leave_the_circuit_running(bool browserGone)
	{
		Exception failure = browserGone ? new JSDisconnectedException("The circuit has gone.") : new JSException("tabs is not defined");
		foreach (var identifier in new[] { "observe", "reveal", "scrollBy", "edit", "dispose" })
		{
			_module.SetupVoid(identifier, _ => true).SetException(failure);
		}

		var component = RenderStrip(_untitled, p => p.Add(x => x.ChosenKey, "u"));
		await ReportHiddenAsync(component, [], ["s"]);
		component.FindAll(".pd-studio-doc-tabs-arrow")[1].Click();
		StartRenaming(component);
		component.Render(p => p.Add(x => x.ChosenKey, "s"));
		var dispose = async () => await component.Instance.DisposeAsync();

		await dispose.Should().NotThrowAsync();
		ArgumentsOf("observe").Should().ContainSingle();
		ArgumentsOf("scrollBy").Should().ContainSingle();
		ArgumentsOf("edit").Should().ContainSingle();
		ArgumentsOf("reveal").Should().HaveCount(2);
		ArgumentsOf("dispose").Should().ContainSingle();
		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a failure in the browser must not end the circuit");
	}

	/// <summary>An overflow report or a middle-click from the browser that arrives after the strip has gone is ignored.</summary>
	[Fact]
	public async Task A_call_from_the_browser_after_the_strip_has_gone_is_ignored()
	{
		var closing = new List<string>();
		var component = RenderStrip(_five, p => p.Add(x => x.CloseRequested, key => closing.Add(key)));
		var strip = component.Instance;
		await component.InvokeAsync(() => strip.DisposeAsync().AsTask());

		var late = async () =>
		{
			await component.InvokeAsync(() => strip.OnOverflowChanged(["a"], ["e"]));
			await component.InvokeAsync(() => strip.OnMiddleClickAsync("a"));
		};

		await late.Should().NotThrowAsync();
		closing.Should().BeEmpty();
		Renderer.UnhandledException.IsCompleted.Should().BeFalse();
	}
}

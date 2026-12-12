using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// With the option on, a button at the strip's end lists every open tab, to jump to one: a click, Enter or Space chooses
/// it, Escape, Tab or a click elsewhere closes the list, and the list keeps up with the tabs while it is open.
/// </summary>
public partial class PDStudioDocumentTabsTests
{
	private const string FocusIdentifier = "Blazor._internal.domWrapper.focus";

	private static readonly PDStudioDocument[] _listed =
	[
		new("a", "Alpha.rmscript") { IconCssClass = "fas fa-file-code" },
		new("u", "Untitled 2") { IsUntitled = true, IsUnsaved = true, IconCssClass = "fas fa-file" },
		new("r", "Template.docx") { IsReadOnly = true, IconCssClass = "fas fa-file-word" },
		new("c", "Gamma.rmscript")
	];

	private IRenderedComponent<PDStudioDocumentTabs> RenderListed(string? chosenKey, List<string> chosen)
		=> RenderStrip(_listed, p => p
			.Add(x => x.Options, new PDStudioOptions { ShowDocumentList = true })
			.Add(x => x.ChosenKey, chosenKey)
			.Add(x => x.Chosen, key => chosen.Add(key)));

	private static IElement ListButtonOf(IRenderedComponent<PDStudioDocumentTabs> component) => component.Find(".pd-studio-doc-tabs-list");

	private static IElement OpenList(IRenderedComponent<PDStudioDocumentTabs> component)
	{
		ListButtonOf(component).Click();
		return component.Find(".pd-studio-doc-tabs-list-menu");
	}

	private static IElement EntryOf(IRenderedComponent<PDStudioDocumentTabs> component, string key)
		=> component.Find($".pd-studio-doc-tabs-list-entry[data-key='{key}']");

	private static string[] EntryKeysOf(IRenderedComponent<PDStudioDocumentTabs> component)
		=> [.. component.FindAll(".pd-studio-doc-tabs-list-entry").Select(entry => entry.GetAttribute("data-key") ?? string.Empty)];

	private static void Press(IRenderedComponent<PDStudioDocumentTabs> component, string key)
		=> component.Find(".pd-studio-doc-tabs-list-menu").KeyDown(new KeyboardEventArgs { Key = key });

	// The element given focus last, as its reference's id
	private string? LastFocused()
		=> JSInterop.Invocations[FocusIdentifier].LastOrDefault() is { } focus && focus.Arguments[0] is ElementReference element ? element.Id : null;

	// bUnit writes an element's reference id only on the render that creates the element, so read it straight after
	private static string ReferenceOf(IElement element)
	{
		var id = element.GetAttribute("blazor:elementReference");
		id.Should().NotBeNullOrEmpty("the element's reference is read on the render that created it");
		return id!;
	}

	private static Dictionary<string, string> EntryReferencesOf(IRenderedComponent<PDStudioDocumentTabs> component)
		=> component.FindAll(".pd-studio-doc-tabs-list-entry").ToDictionary(entry => entry.GetAttribute("data-key")!, ReferenceOf);

	/// <summary>The list is off by default: no button, and the strip's markup is as it always was.</summary>
	[Fact]
	public void TheList_IsOffByDefault()
	{
		var component = RenderStrip(_three);

		new PDStudioOptions().ShowDocumentList.Should().BeFalse();
		component.FindAll(".pd-studio-doc-tabs-list").Should().BeEmpty();
		var strip = component.Find(".pd-studio-doc-tabs");
		strip.GetAttribute("class").Should().Be("pd-studio-doc-tabs");
		strip.Children.Select(child => child.ClassName).Should()
			.Equal("pd-studio-doc-tabs-scroller", "pd-studio-doc-tabs-add", "pd-studio-doc-tabs-space");
	}

	/// <summary>
	/// The list's button is the strip's last child, after its empty space, with the option's tooltip and label, whether the
	/// tabs overflow or the list is open; so it never moves.
	/// </summary>
	[Fact]
	public async Task TheListButton_SitsAtTheStripsEnd()
	{
		var component = RenderListed("a", []);
		var strip = component.Find(".pd-studio-doc-tabs");

		new PDStudioOptions().DocumentListToolTip.Should().Be("All open tabs");
		strip.ClassList.Should().Contain("pd-studio-doc-tabs-with-list");
		strip.Children.Select(child => child.ClassName).Should()
			.Equal("pd-studio-doc-tabs-scroller", "pd-studio-doc-tabs-add", "pd-studio-doc-tabs-space", "pd-studio-doc-tabs-list");
		var button = ListButtonOf(component);
		button.GetAttribute("title").Should().Be("All open tabs");
		button.GetAttribute("aria-label").Should().Be("All open tabs");
		button.GetAttribute("aria-haspopup").Should().Be("listbox");
		button.GetAttribute("aria-expanded").Should().Be("false");

		await ReportHiddenAsync(component, ["a"], []);
		component.Find(".pd-studio-doc-tabs").Children.Select(child => child.ClassName).Should().Equal(
			"pd-studio-doc-tabs-arrow", "pd-studio-doc-tabs-scroller", "pd-studio-doc-tabs-arrow", "pd-studio-doc-tabs-add",
			"pd-studio-doc-tabs-space", "pd-studio-doc-tabs-list");

		var list = OpenList(component);
		component.Find(".pd-studio-doc-tabs").LastElementChild!.ClassName.Should().Be("pd-studio-doc-tabs-list");
		ListButtonOf(component).GetAttribute("aria-expanded").Should().Be("true");
		ListButtonOf(component).GetAttribute("aria-controls").Should().Be(list.Id);
	}

	/// <summary>A host's own text is the button's tooltip and the list's label.</summary>
	[Fact]
	public void TheListButton_TakesTheOptionsText()
	{
		var component = RenderStrip(_three, p => p.Add(x => x.Options, new PDStudioOptions { ShowDocumentList = true, DocumentListToolTip = "Every tab" }));

		ListButtonOf(component).GetAttribute("title").Should().Be("Every tab");
		OpenList(component).GetAttribute("aria-label").Should().Be("Every tab");
	}

	/// <summary>The list names every tab, in the strip's order, each with its icon.</summary>
	[Fact]
	public void TheList_ListsEveryTab_InTabOrder()
	{
		var component = RenderListed("a", []);

		var list = OpenList(component);

		list.GetAttribute("role").Should().Be("listbox");
		list.GetAttribute("aria-label").Should().Be("All open tabs");
		EntryKeysOf(component).Should().Equal("a", "u", "r", "c");
		component.FindAll(".pd-studio-doc-tabs-list-entry").Select(entry => entry.GetAttribute("role")).Should().AllBe("option");
		component.FindAll(".pd-studio-doc-tabs-list-title").Select(title => title.TextContent)
			.Should().Equal("Alpha.rmscript", "Untitled 2", "Template.docx", "Gamma.rmscript");
		EntryOf(component, "a").QuerySelector("i.pd-studio-doc-tab-icon.fas.fa-file-code")!.GetAttribute("aria-hidden").Should().Be("true");
		EntryOf(component, "r").QuerySelector("i.pd-studio-doc-tab-icon.fas.fa-file-word").Should().NotBeNull();
		EntryOf(component, "c").QuerySelector(".pd-studio-doc-tab-icon").Should().BeNull();
	}

	/// <summary>The chosen tab's entry is marked selected and current; an unsaved one shows its dot, a read-only one its
	/// lock, and an untitled one is in italics.</summary>
	[Fact]
	public void TheList_MarksTheChosen_Unsaved_AndReadOnlyTabs()
	{
		var component = RenderListed("r", []);

		OpenList(component);

		var entries = component.FindAll(".pd-studio-doc-tabs-list-entry");
		entries.Select(entry => entry.ClassList.Contains("active")).Should().Equal(false, false, true, false);
		entries.Select(entry => entry.GetAttribute("aria-selected")).Should().Equal("false", "false", "true", "false");
		entries.Select(entry => entry.GetAttribute("aria-current")).Should().Equal(null, null, "true", null);
		entries.Select(entry => entry.QuerySelector(".pd-studio-doc-tab-unsaved-dot") is not null).Should().Equal(false, true, false, false);
		entries.Select(entry => entry.QuerySelector(".pd-studio-doc-tab-lock") is not null).Should().Equal(false, false, true, false);
		entries.Select(entry => entry.ClassList.Contains("pd-studio-doc-tabs-list-entry-untitled")).Should().Equal(false, true, false, false);
		EntryOf(component, "r").QuerySelector(".pd-studio-doc-tab-lock > i.pd-studio-doc-tab-lock-icon.fas.fa-lock")!
			.GetAttribute("aria-hidden").Should().Be("true");
		EntryOf(component, "r").TextContent.Should().Be("Template.docx Read-only");
	}

	/// <summary>An entry shows its folder hint as its tab does, only while another tab has the same title, so the two can
	/// be told apart.</summary>
	[Fact]
	public void TheList_ShowsTheFolderHint_OfSameNamedTabs()
	{
		var component = RenderStrip(
			[
				new("a", "Settings.rmscript") { Folder = "Ticket Summary", IsReadOnly = true },
				new("b", "settings.RMSCRIPT") { Folder = "Device Summary" },
				new("c", "Main.rmscript") { Folder = "Ticket Summary" }
			],
			p => p.Add(x => x.Options, new PDStudioOptions { ShowDocumentList = true }));

		OpenList(component);

		EntryOf(component, "a").QuerySelector(".pd-studio-doc-tab-folder")!.TextContent.Should().Be("Ticket Summary");
		EntryOf(component, "b").QuerySelector(".pd-studio-doc-tab-folder")!.TextContent.Should().Be("Device Summary");
		EntryOf(component, "c").QuerySelector(".pd-studio-doc-tab-folder").Should().BeNull();
		ChildClassesOf(EntryOf(component, "a")).Should().Equal("pd-studio-doc-tabs-list-title", "pd-studio-doc-tab-folder", "pd-studio-doc-tabs-list-marks");
	}

	/// <summary>
	/// Every entry ends with the unsaved dot's slot, empty when the tab is saved, with any lock just before it, as a tab
	/// keeps its close slot; so every lock sits in one column whether or not its entry has a dot.
	/// </summary>
	[Fact]
	public void TheList_KeepsTheDotsSlot_SoEveryLockLinesUp()
	{
		var component = RenderStrip(
			[
				new("ru", "Locked.rmscript") { IsReadOnly = true, IsUnsaved = true },
				new("rs", "Template.docx") { IsReadOnly = true },
				new("wu", "Changed.rmscript") { IsUnsaved = true },
				new("ws", "Saved.rmscript")
			],
			p => p.Add(x => x.Options, new PDStudioOptions { ShowDocumentList = true }));

		OpenList(component);

		string[] Marks(string key) => ChildClassesOf(EntryOf(component, key).QuerySelector(".pd-studio-doc-tabs-list-marks")!);
		Marks("ru").Should().Equal("pd-studio-doc-tab-lock", "pd-studio-doc-tabs-list-dot-slot");
		Marks("rs").Should().Equal("pd-studio-doc-tab-lock", "pd-studio-doc-tabs-list-dot-slot");
		Marks("wu").Should().Equal("pd-studio-doc-tabs-list-dot-slot");
		Marks("ws").Should().Equal("pd-studio-doc-tabs-list-dot-slot");
		string[] Dots(string key) => ChildClassesOf(EntryOf(component, key).QuerySelector(".pd-studio-doc-tabs-list-dot-slot")!);
		Dots("ru").Should().Equal("pd-studio-doc-tab-unsaved-dot");
		Dots("rs").Should().BeEmpty();
		Dots("wu").Should().Equal("pd-studio-doc-tab-unsaved-dot");
		Dots("ws").Should().BeEmpty();
	}

	/// <summary>A click on an entry chooses its tab and closes the list; once chosen, the tab is brought into view as any
	/// chosen tab is, and keeps the focus where it was, as a click on a tab does.</summary>
	[Fact]
	public void ChoosingFromTheList_ChoosesThatTab_AndClosesIt()
	{
		var chosen = new List<string>();
		var component = RenderListed("a", chosen);
		OpenList(component);

		EntryOf(component, "c").Click();

		chosen.Should().Equal("c");
		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();
		component.FindAll(".pd-studio-doc-tabs-list-backdrop").Should().BeEmpty();
		ListButtonOf(component).GetAttribute("aria-expanded").Should().Be("false");

		component.Render(p => p.Add(x => x.ChosenKey, "c"));

		ArgumentsOf("reveal").Select(arguments => (arguments[1], arguments[2])).Should().Equal(("a", false), ("c", false));
	}

	/// <summary>Choosing the tab already chosen, which may be scrolled out of sight, brings it into view again.</summary>
	[Fact]
	public void ChoosingTheChosenTabFromTheList_RevealsItAgain()
	{
		var chosen = new List<string>();
		var component = RenderListed("a", chosen);
		OpenList(component);

		EntryOf(component, "a").Click();

		chosen.Should().Equal("a");
		ArgumentsOf("reveal").Select(arguments => arguments[1]).Should().Equal("a", "a");
	}

	/// <summary>Escape or Tab closes the list and gives the focus back to its button, choosing nothing.</summary>
	/// <param name="key">The key pressed in the list.</param>
	[Theory]
	[InlineData("Escape")]
	[InlineData("Tab")]
	public void Escape_ClosesTheList_ChoosingNothing(string key)
	{
		var chosen = new List<string>();
		var component = RenderListed("a", chosen);
		var button = ReferenceOf(ListButtonOf(component));
		OpenList(component);
		var entries = EntryReferencesOf(component);
		LastFocused().Should().Be(entries["a"]);

		Press(component, key);

		chosen.Should().BeEmpty();
		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();
		LastFocused().Should().Be(button);
	}

	/// <summary>A click anywhere but the list, which lands on the backdrop behind it, closes it, choosing nothing; so does
	/// a right-click, which shows no browser menu.</summary>
	[Fact]
	public void AClickElsewhere_ClosesTheList_ChoosingNothing()
	{
		var chosen = new List<string>();
		var component = RenderListed("a", chosen);

		OpenList(component);
		component.Find(".pd-studio-doc-tabs-list-backdrop").Click();
		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();

		OpenList(component);
		var backdrop = component.Find(".pd-studio-doc-tabs-list-backdrop");
		backdrop.HasAttribute("blazor:oncontextmenu:preventdefault").Should().BeTrue();
		backdrop.ContextMenu();
		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();

		chosen.Should().BeEmpty();
	}

	/// <summary>
	/// The list opens on the chosen tab's entry, with the focus; the arrow keys, Home and End move it, stopping at either
	/// end; Enter or Space chooses that entry's tab, which then takes the focus, as a tab chosen from the keyboard does.
	/// </summary>
	/// <param name="choose">The key that chooses.</param>
	[Theory]
	[InlineData("Enter")]
	[InlineData(" ")]
	public void TheKeyboard_MovesThroughTheList_AndEnterChooses(string choose)
	{
		var chosen = new List<string>();
		var component = RenderListed("u", chosen);
		var list = OpenList(component);
		var entries = EntryReferencesOf(component);

		list.HasAttribute("blazor:onkeydown:preventdefault").Should().BeTrue("the keys move through the list, not the page");
		ActiveEntryAfter(component, entries, null).Should().Be("u");
		ActiveEntryAfter(component, entries, "ArrowDown").Should().Be("r");
		ActiveEntryAfter(component, entries, "ArrowDown").Should().Be("c");
		ActiveEntryAfter(component, entries, "ArrowDown").Should().Be("c");
		ActiveEntryAfter(component, entries, "Home").Should().Be("a");
		ActiveEntryAfter(component, entries, "ArrowUp").Should().Be("a");
		ActiveEntryAfter(component, entries, "End").Should().Be("c");
		ActiveEntryAfter(component, entries, "ArrowUp").Should().Be("r");
		ActiveEntryAfter(component, entries, "x").Should().Be("r");

		Press(component, choose);

		chosen.Should().Equal("r");
		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();
		component.Render(p => p.Add(x => x.ChosenKey, "r"));
		ArgumentsOf("reveal").Select(arguments => (arguments[1], arguments[2])).Should().Equal(("u", false), ("r", true));
	}

	// Presses the key, if any, then checks the one entry in the tab order is the one with the focus, and gives its key
	private string ActiveEntryAfter(IRenderedComponent<PDStudioDocumentTabs> component, Dictionary<string, string> entries, string? key)
	{
		if (key is not null)
		{
			Press(component, key);
		}

		var active = component.FindAll(".pd-studio-doc-tabs-list-entry").Where(entry => entry.GetAttribute("tabindex") == "0").ToList();
		active.Should().ContainSingle();
		component.FindAll(".pd-studio-doc-tabs-list-entry").Where(entry => entry.GetAttribute("tabindex") != "0")
			.Select(entry => entry.GetAttribute("tabindex")).Should().AllBe("-1");
		var activeKey = active[0].GetAttribute("data-key")!;
		LastFocused().Should().Be(entries[activeKey]);
		return activeKey;
	}

	/// <summary>
	/// Tabs closed, renamed or added while the list is open show in it as they now are; the keyboard's entry, if it went,
	/// moves to the chosen tab's, with the focus. With no tabs left the list closes, and stays closed when tabs come back.
	/// Nothing throws.
	/// </summary>
	[Fact]
	public void ATabClosedWhileTheListIsOpen_LeavesTheList_AndNeverThrows()
	{
		var component = RenderListed("u", []);
		OpenList(component);
		var entries = EntryReferencesOf(component);
		Press(component, "ArrowDown");
		LastFocused().Should().Be(entries["r"]);

		component.Render(p => p.Add(x => x.Documents, [_listed[0], _listed[1], _listed[3]]));

		EntryKeysOf(component).Should().Equal("a", "u", "c");
		EntryOf(component, "u").GetAttribute("tabindex").Should().Be("0");
		LastFocused().Should().Be(entries["u"]);

		component.Render(p => p.Add(x => x.Documents, [_listed[0] with { Title = "Renamed.rmscript" }, _listed[1], _listed[3], new("d", "Delta.rmscript")]));

		EntryKeysOf(component).Should().Equal("a", "u", "c", "d");
		EntryOf(component, "a").TextContent.Should().Be("Renamed.rmscript");

		component.Render(p => p.Add(x => x.Documents, []));

		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();
		component.FindAll(".pd-studio-doc-tabs-list-backdrop").Should().BeEmpty();

		component.Render(p => p.Add(x => x.Documents, _listed));

		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();
		ListButtonOf(component).GetAttribute("aria-expanded").Should().Be("false");
		Renderer.UnhandledException.IsCompleted.Should().BeFalse("the list must keep up with the tabs without ending the circuit");
	}

	/// <summary>The focus failing to move, or the page having gone, leaves the circuit running.</summary>
	/// <param name="browserGone">Whether the page has gone, rather than the call failing.</param>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Focus_that_fails_in_the_browser_leaves_the_circuit_running(bool browserGone)
	{
		Exception failure = browserGone ? new Microsoft.JSInterop.JSDisconnectedException("The circuit has gone.") : new Microsoft.JSInterop.JSException("focus failed");
		JSInterop.SetupVoid(FocusIdentifier, _ => true).SetException(failure);
		var component = RenderListed("a", []);

		OpenList(component);
		Press(component, "ArrowDown");
		Press(component, "Escape");

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a failure in the browser must not end the circuit");
		component.FindAll(".pd-studio-doc-tabs-list-menu").Should().BeEmpty();
	}
}

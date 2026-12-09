using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests that <see cref="PDStudioDocumentTabs"/> shows a tab per document, with its icon, title, folder hint, dot and
/// close slot, and raises an event for every gesture without ever ending the circuit.
/// </summary>
public partial class PDStudioDocumentTabsTests : BunitContext
{
	private const string ModulePath = "./_content/PanoramicData.Blazor/PDStudioDocumentTabs.razor.js";

	private static readonly PDStudioDocument[] _three =
	[
		new("a", "Alpha.rmscript"),
		new("b", "Beta.rmscript"),
		new("c", "Gamma.rmscript")
	];

	private readonly BunitJSModuleInterop _module;

	/// <summary>Sets up the rendering context and the strip's module.</summary>
	public PDStudioDocumentTabsTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		_module = JSInterop.SetupModule(ModulePath);
	}

	private IRenderedComponent<PDStudioDocumentTabs> RenderStrip(
		IReadOnlyList<PDStudioDocument> documents,
		Action<ComponentParameterCollectionBuilder<PDStudioDocumentTabs>> parameters)
		=> Render<PDStudioDocumentTabs>(builder =>
		{
			builder.Add(p => p.Documents, documents);
			parameters(builder);
		});

	private IRenderedComponent<PDStudioDocumentTabs> RenderStrip(IReadOnlyList<PDStudioDocument> documents)
		=> RenderStrip(documents, _ => { });

	private static AngleSharp.Dom.IElement TabOf(IRenderedComponent<PDStudioDocumentTabs> component, string key)
		=> component.Find($".pd-studio-doc-tab[data-key='{key}']");

	private List<object?[]> ArgumentsOf(string identifier)
		=> [.. _module.Invocations.Where(i => i.Identifier == identifier).Select(i => i.Arguments.ToArray())];

	/// <summary>Each document has a tab, in order; only the chosen one is active, selected and in the tab order.</summary>
	[Fact]
	public void Each_document_has_a_tab_in_order_and_only_the_chosen_one_is_active_and_selected()
	{
		var component = RenderStrip(_three, p => p.Add(x => x.ChosenKey, "b"));

		var tabs = component.FindAll("[role=tab]");
		tabs.Select(tab => tab.GetAttribute("data-key")).Should().Equal("a", "b", "c");
		tabs.Select(tab => tab.TextContent.Trim()).Should().Equal("Alpha.rmscript", "Beta.rmscript", "Gamma.rmscript");
		tabs.Select(tab => tab.ClassList.Contains("active")).Should().Equal(false, true, false);
		tabs.Select(tab => tab.GetAttribute("aria-selected")).Should().Equal("false", "true", "false");
		tabs.Select(tab => tab.GetAttribute("tabindex")).Should().Equal("-1", "0", "-1");
		component.Find("[role=tablist]").Should().NotBeNull();
	}

	/// <summary>An untitled document's tab carries the class that sets it in italics; a saved one's does not.</summary>
	[Fact]
	public void An_untitled_documents_tab_has_the_untitled_class()
	{
		var component = RenderStrip([new("u", "Untitled 1") { IsUntitled = true }, new("s", "Saved.rmscript")]);

		TabOf(component, "u").ClassList.Should().Contain("pd-studio-doc-tab-untitled");
		TabOf(component, "s").ClassList.Should().NotContain("pd-studio-doc-tab-untitled");
	}

	/// <summary>An unsaved document shows its dot in the close slot, beside the × that replaces it on hover.</summary>
	[Fact]
	public void An_unsaved_document_shows_its_dot_in_the_close_slot()
	{
		var component = RenderStrip([new("u", "Changed.rmscript") { IsUnsaved = true }, new("s", "Saved.rmscript")]);

		var unsaved = TabOf(component, "u");
		unsaved.ClassList.Should().Contain("pd-studio-doc-tab-unsaved");
		unsaved.QuerySelector(".pd-studio-doc-tab-close-slot .pd-studio-doc-tab-unsaved-dot").Should().NotBeNull();
		unsaved.QuerySelector(".pd-studio-doc-tab-close-slot .pd-studio-doc-tab-close").Should().NotBeNull();
		TabOf(component, "s").QuerySelector(".pd-studio-doc-tab-unsaved-dot").Should().BeNull();
	}

	/// <summary>The folder hint shows only while another document has the same title, compared without case.</summary>
	[Fact]
	public void The_folder_hint_shows_only_while_another_document_has_the_same_title()
	{
		var component = RenderStrip(
		[
			new("a", "Settings.rmscript") { Folder = "Ticket Summary" },
			new("b", "settings.RMSCRIPT") { Folder = "Device Summary" },
			new("c", "Main.rmscript") { Folder = "Ticket Summary" }
		]);

		TabOf(component, "a").QuerySelector(".pd-studio-doc-tab-folder")!.TextContent.Should().Be("Ticket Summary");
		TabOf(component, "b").QuerySelector(".pd-studio-doc-tab-folder")!.TextContent.Should().Be("Device Summary");
		TabOf(component, "c").QuerySelector(".pd-studio-doc-tab-folder").Should().BeNull();
	}

	/// <summary>The file-type icon shows before the title when the document has one.</summary>
	[Fact]
	public void The_icon_shows_when_the_document_has_one()
	{
		var component = RenderStrip([new("a", "Main.rmscript") { IconCssClass = "fas fa-file-code" }, new("b", "Plain.txt")]);

		TabOf(component, "a").QuerySelector("i.pd-studio-doc-tab-icon.fas.fa-file-code").Should().NotBeNull();
		TabOf(component, "b").QuerySelector(".pd-studio-doc-tab-icon").Should().BeNull();
	}

	/// <summary>The running document's dot pulses, over its own badge and its last run's result.</summary>
	[Fact]
	public void The_running_document_pulses_over_its_own_badge_and_its_last_result()
	{
		var badge = new PDStudioTabBadge { Kind = PDStudioTabBadgeKind.Warning, ToolTip = "Own badge" };
		var component = RenderStrip([new("a", "Main.rmscript") { Badge = badge }, new("b", "Other.rmscript")], p => p
			.Add(x => x.RunningKey, "a")
			.Add(x => x.ResultBadges, new Dictionary<string, PDStudioTabBadge> { ["a"] = new() { Kind = PDStudioTabBadgeKind.Success } }));

		var dots = TabOf(component, "a").QuerySelectorAll(".pd-studio-doc-tab-dot");
		dots.Should().ContainSingle();
		dots[0].ClassList.Should().Contain("pd-studio-doc-tab-dot-running");
		dots[0].GetAttribute("title").Should().Be("Main.rmscript is running");
		TabOf(component, "b").QuerySelector(".pd-studio-doc-tab-dot").Should().BeNull();
	}

	/// <summary>A document's own badge replaces its last run's result; with neither it has no dot.</summary>
	[Fact]
	public void A_documents_own_badge_replaces_its_last_result()
	{
		var results = new Dictionary<string, PDStudioTabBadge>
		{
			["a"] = new() { Kind = PDStudioTabBadgeKind.Success, ToolTip = "Last run succeeded" },
			["b"] = new() { Kind = PDStudioTabBadgeKind.Error, ToolTip = "Last run failed" }
		};
		var component = RenderStrip(
			[
				new("a", "Ran.rmscript"),
				new("b", "Own.rmscript") { Badge = new() { Kind = PDStudioTabBadgeKind.Info, ToolTip = "Own", CssClass = "pd-studio-doc-tab-dot-hollow" } },
				new("c", "Never.rmscript")
			],
			p => p.Add(x => x.ResultBadges, results));

		var ran = TabOf(component, "a").QuerySelector(".pd-studio-doc-tab-dot")!;
		ran.ClassList.Should().Contain("pd-studio-doc-tab-dot-success");
		ran.GetAttribute("title").Should().Be("Last run succeeded");
		var own = TabOf(component, "b").QuerySelector(".pd-studio-doc-tab-dot")!;
		own.ClassList.Should().Contain("pd-studio-doc-tab-dot-info").And.Contain("pd-studio-doc-tab-dot-hollow").And.NotContain("pd-studio-doc-tab-dot-error");
		own.GetAttribute("title").Should().Be("Own");
		TabOf(component, "c").QuerySelector(".pd-studio-doc-tab-dot").Should().BeNull();
	}

	/// <summary>A tab's tooltip is the document's own, else its title, then says when it is unsaved and renamable.</summary>
	[Fact]
	public void The_tooltip_names_the_document_and_says_when_it_is_unsaved_and_renamable()
	{
		var component = RenderStrip(
		[
			new("a", "Main.rmscript") { ToolTip = "/Library/Ticket Summary/Main.rmscript" },
			new("u", "Untitled 1") { IsUntitled = true, IsUnsaved = true }
		]);

		TabOf(component, "a").GetAttribute("title").Should().Be("/Library/Ticket Summary/Main.rmscript");
		TabOf(component, "u").GetAttribute("title").Should().Be("Untitled 1\nUnsaved changes\nDouble-click to rename");
		TabOf(component, "u").QuerySelector(".pd-studio-doc-tab-close")!.GetAttribute("aria-label").Should().Be("Close Untitled 1");
	}
}

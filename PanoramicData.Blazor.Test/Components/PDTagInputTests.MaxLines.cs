using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// MaxLines: the count of the tags that do not fit, and the list of every tag it opens. What fits is measured by the
/// script, in a browser, by tests/pdtaginput-max-lines.spec.ts.
/// </summary>
public partial class PDTagInputTests
{
	private const string More = ".pd-taginput-more";

	private const string ListedTag = ".pd-taginput-all li";

	private const string ScriptPath = "./_content/PanoramicData.Blazor/PDTagInput.razor.js";

	private BunitJSModuleInterop SetupScript()
	{
		var script = JSInterop.SetupModule(ScriptPath);
		script.Mode = JSRuntimeMode.Loose;
		return script;
	}

	private IRenderedComponent<PDTagInput> RenderLimited(Action<ComponentParameterCollectionBuilder<PDTagInput>> more)
		=> RenderInput(p =>
		{
			p.Add(x => x.Values, ["alpha", "beta", "gamma"]).Add(x => x.MaxLines, 1);
			more(p);
		});

	private IRenderedComponent<PDTagInput> RenderLimited() => RenderLimited(_ => { });

	private static List<string> ListedTags(IRenderedComponent<PDTagInput> component)
		=> [.. component.FindAll(ListedTag).Select(li => li.TextContent.Trim())];

	private static Task RemoveListedAsync(IRenderedComponent<PDTagInput> component, int index)
		=> component.FindAll($"{ListedTag} .pd-taginput-remove")[index].ClickAsync(new MouseEventArgs());

	private static List<object?> LastArgumentsOf(BunitJSModuleInterop script, string function)
		=> [.. script.Invocations[function].Select(call => call.Arguments[^1])];

	private int InputFocusCount => JSInterop.Invocations.Count(i => i.Identifier.EndsWith("focus", StringComparison.Ordinal));

	/// <summary>By default the box has no count, and the script is asked for nothing.</summary>
	[Fact]
	public void Without_MaxLines_nothing_is_counted()
	{
		var script = SetupScript();

		var component = RenderInput(p => p.Add(x => x.Values, ["alpha", "beta"]).Add(x => x.MaxTags, 2));

		component.Instance.MaxLines.Should().Be(0);
		component.FindAll(More).Should().BeEmpty();
		component.Find(".pd-taginput-control").GetAttribute("class").Should().Be("pd-taginput-control");
		component.Find("input").GetAttribute("class").Should().Be("pd-taginput-input");
		script.VerifyNotInvoke("limitLines");
	}

	/// <summary>The script is told the most lines, again when that changes, and only then.</summary>
	[Fact]
	public void The_script_is_told_the_most_lines_as_they_change()
	{
		var script = SetupScript();
		var component = RenderLimited();

		component.Find(".pd-taginput-control").ClassList.Should().Contain(["pd-taginput--limited", "pd-taginput--one-line"]);
		component.Render(p => p.Add(x => x.CssClass, "wide"));
		component.Render(p => p.Add(x => x.MaxLines, 2));

		component.Find(".pd-taginput-control").ClassList.Should().Contain("pd-taginput--limited").And.NotContain("pd-taginput--one-line");
		component.Render(p => p.Add(x => x.MaxLines, -1));

		component.FindAll(More).Should().BeEmpty();
		component.Find(".pd-taginput-control").ClassList.Should().NotContain("pd-taginput--limited");
		LastArgumentsOf(script, "limitLines").Should().Equal(1, 2, 0);
	}

	/// <summary>The count says how many tags its list shows, in the host's words if it gives any.</summary>
	[Theory]
	[InlineData(null, "Show all 3 tags")]
	[InlineData("Show all {0} columns", "Show all 3 columns")]
	[InlineData("Every {column", "Every {column")]
	public void The_count_names_what_it_shows(string? toolTip, string expected)
	{
		var component = RenderLimited(p =>
		{
			if (toolTip is not null)
			{
				p.Add(x => x.MoreButtonToolTip, toolTip);
			}
		});

		component.Find(More).GetAttribute("title").Should().Be(expected);
		component.Find(More).GetAttribute("aria-label").Should().Be(expected);
	}

	/// <summary>The count has a look of its own until a class gives it another.</summary>
	[Theory]
	[InlineData("", "pd-taginput-more pd-taginput-more-plain")]
	[InlineData("btn-secondary", "pd-taginput-more btn btn-secondary")]
	public async Task MoreButtonCssClass_replaces_the_counts_own_look(string cssClass, string expected)
	{
		var component = RenderLimited(p => p.Add(x => x.MoreButtonCssClass, cssClass));

		component.Find(More).GetAttribute("class").Should().Be(expected);
		await component.Find(More).ClickAsync(new MouseEventArgs());

		component.Find(More).GetAttribute("class").Should().Be($"{expected} active");
	}

	/// <summary>Pressing the count opens a list of every tag with the focus on the first, and pressing it again closes it.</summary>
	[Fact]
	public async Task The_count_opens_and_closes_the_list_of_every_tag()
	{
		var script = SetupScript();
		var component = RenderLimited();
		component.Find(More).GetAttribute("aria-expanded").Should().Be("false");

		await component.Find(More).ClickAsync(new MouseEventArgs());

		ListedTags(component).Should().Equal("alpha", "beta", "gamma");
		component.Find(More).GetAttribute("aria-expanded").Should().Be("true");
		component.Find(".pd-taginput-all").GetAttribute("aria-labelledby").Should().Be(component.Find(More).Id);
		LastArgumentsOf(script, "focusTag").Should().Equal(0);
		InputFocusCount.Should().Be(0, "the click is not one on the box, which focuses the typing space");

		await component.Find(More).ClickAsync(new MouseEventArgs());

		component.FindAll(ListedTag).Should().BeEmpty();
		component.Find(More).GetAttribute("aria-expanded").Should().Be("false");
	}

	/// <summary>Removing a tag in the list moves the focus to the next, or to the new last one, so several can go in a row.</summary>
	[Fact]
	public async Task Removing_listed_tags_moves_the_focus_to_the_next_until_none_is_left()
	{
		var script = SetupScript();
		var component = RenderLimited();
		await component.Find(More).ClickAsync(new MouseEventArgs());

		await RemoveListedAsync(component, 1);
		ListedTags(component).Should().Equal("alpha", "gamma");
		await RemoveListedAsync(component, 1);
		ListedTags(component).Should().Equal("alpha");
		LastArgumentsOf(script, "focusTag").Should().Equal(0, 1, 0);
		InputFocusCount.Should().Be(0);

		await RemoveListedAsync(component, 0);

		_removed.Should().Equal("beta", "gamma", "alpha");
		_emitted.Should().HaveCount(3);
		component.FindAll(".pd-taginput-all").Should().BeEmpty();
		InputFocusCount.Should().Be(1);
	}

	/// <summary>A box that cannot be changed still lists its tags, with no way to remove them.</summary>
	[Theory]
	[InlineData(false, false)]
	[InlineData(true, true)]
	public async Task A_box_that_cannot_be_changed_still_lists_its_tags(bool isEnabled, bool isReadOnly)
	{
		var component = RenderLimited(p => p.Add(x => x.IsEnabled, isEnabled).Add(x => x.IsReadOnly, isReadOnly));

		await component.Find(More).ClickAsync(new MouseEventArgs());

		ListedTags(component).Should().Equal("alpha", "beta", "gamma");
		component.FindAll(".pd-taginput-remove").Should().BeEmpty();
	}

	/// <summary>The list draws each tag with the host's template, as the box does.</summary>
	[Fact]
	public async Task The_list_uses_the_tag_template()
	{
		var component = RenderLimited(p => p.Add(x => x.TagTemplate, tag => $"<b>#{tag}</b>"));

		await component.Find(More).ClickAsync(new MouseEventArgs());

		component.FindAll($"{ListedTag} b").Select(b => b.TextContent).Should().Equal("#alpha", "#beta", "#gamma");
	}

	/// <summary>Backspace shows the last tag when it is hidden, for a second press to remove, and otherwise removes it.</summary>
	[Theory]
	[InlineData(0, 2)]
	[InlineData(2, 3)]
	public async Task Backspace_shows_a_hidden_last_tag_rather_than_removing_it(int hidden, int expectedTags)
	{
		var script = SetupScript();
		var component = RenderLimited();
		await component.InvokeAsync(() => component.Instance.SetHiddenTagCount(hidden));

		await PressAsync(component, "Backspace");

		Tags(component).Should().HaveCount(expectedTags);
		component.FindAll(".pd-taginput-all").Should().HaveCount(hidden > 0 ? 1 : 0);
		LastArgumentsOf(script, "focusTag").Should().Equal(hidden > 0 ? [2] : []);
	}

	/// <summary>Backspace with text typed is ordinary typing, whatever is hidden.</summary>
	[Fact]
	public async Task Backspace_with_text_typed_opens_nothing()
	{
		var component = RenderLimited();
		await component.InvokeAsync(() => component.Instance.SetHiddenTagCount(2));
		await TypeAsync(component, "de");

		await PressAsync(component, "Backspace");

		component.FindAll(".pd-taginput-all").Should().BeEmpty();
		Tags(component).Should().HaveCount(3);
	}

	/// <summary>The list and the suggestions are never open together: opening either closes the other.</summary>
	[Fact]
	public async Task The_list_and_the_suggestions_replace_each_other()
	{
		var component = RenderLimited(p => p.Add(x => x.Suggestions, ["delta"]));
		await component.Find("input").FocusAsync(new FocusEventArgs());
		Suggestions(component).Should().Equal("delta");

		await component.Find(More).ClickAsync(new MouseEventArgs());
		Suggestions(component).Should().BeEmpty();
		component.FindAll(".pd-taginput-all").Should().ContainSingle();

		await component.Find("input").FocusAsync(new FocusEventArgs());
		Suggestions(component).Should().Equal("delta");
		component.FindAll(".pd-taginput-all").Should().BeEmpty();
	}

	/// <summary>The script closes the list; only when it then gives the typing space the focus do its suggestions stay
	/// closed, and only that once.</summary>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task CloseAllTags_closes_the_list(bool returnsToInput)
	{
		var component = RenderLimited(p => p.Add(x => x.Suggestions, ["delta"]));
		await component.Find(More).ClickAsync(new MouseEventArgs());

		await component.InvokeAsync(() => component.Instance.CloseAllTags(returnsToInput));

		component.FindAll(".pd-taginput-all").Should().BeEmpty();
		await component.Find("input").FocusAsync(new FocusEventArgs());
		Suggestions(component).Should().HaveCount(returnsToInput ? 0 : 1);
		await component.Find("input").FocusAsync(new FocusEventArgs());
		Suggestions(component).Should().ContainSingle();
	}

	/// <summary>Tags supplied by the parent close a list of the ones they replace.</summary>
	[Fact]
	public async Task New_values_close_the_list()
	{
		var component = RenderLimited();
		await component.Find(More).ClickAsync(new MouseEventArgs());

		component.Render(p => p.Add(x => x.Values, ["delta"]));

		component.FindAll(".pd-taginput-all").Should().BeEmpty();
	}

	/// <summary>Once nothing more can be added, a limited box keeps no typing space.</summary>
	[Theory]
	[InlineData(1, 3, true, true)]
	[InlineData(1, 4, true, false)]
	[InlineData(1, 0, false, true)]
	[InlineData(1, 0, true, false)]
	[InlineData(0, 3, false, false)]
	public void A_full_box_keeps_no_typing_space(int maxLines, int maxTags, bool allowFreeText, bool isFull)
	{
		var component = RenderInput(p => p
			.Add(x => x.Values, ["alpha", "beta", "gamma"])
			.Add(x => x.MaxLines, maxLines)
			.Add(x => x.MaxTags, maxTags)
			.Add(x => x.AllowFreeText, allowFreeText)
			.Add(x => x.Suggestions, ["Alpha", "Beta", "Gamma"]));

		component.Find("input").ClassList.Contains("pd-taginput-input-full").Should().Be(isFull);
	}

	/// <summary>With a suggestion still to add, the typing space is kept.</summary>
	[Fact]
	public void A_box_with_a_suggestion_left_keeps_its_typing_space()
	{
		var component = RenderLimited(p => p.Add(x => x.AllowFreeText, false).Add(x => x.Suggestions, ["alpha", "delta"]));

		component.Find("input").ClassList.Should().NotContain("pd-taginput-input-full");
	}

	/// <summary>Without its script the box cannot be measured, so it grows with its tags rather than hiding any.</summary>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Without_its_script_the_box_shows_every_tag(bool isScriptLoaded)
	{
		if (isScriptLoaded)
		{
			SetupScript().SetupVoid("limitLines", _ => true).SetException(new JSException("No observers"));
		}
		else
		{
			Services.AddSingleton<IJSRuntime>(new OfflineJsRuntime());
		}

		var component = RenderLimited();

		component.WaitForAssertion(() => component.FindAll(More).Should().BeEmpty(), Patience);
		component.Find(".pd-taginput-control").ClassList.Should().NotContain("pd-taginput--limited");
		Tags(component).Should().Equal("alpha", "beta", "gamma");
	}
}

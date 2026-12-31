using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Enums;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Models;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for <see cref="PDCalendar{TItem}.Options"/>: the look of each button, and every word the calendar shows.
/// </summary>
public partial class PDCalendarTests
{
	private static readonly PropertyInfo[] _wording =
		[.. typeof(PDCalendarOptions).GetProperties().Where(property => property.Name.EndsWith("Text", StringComparison.Ordinal) || property.Name.EndsWith("Label", StringComparison.Ordinal))];

	[GeneratedRegex(@"«\w+|[»|]")]
	private static partial Regex Markers();

	[GeneratedRegex(@"\p{L}+")]
	private static partial Regex Words();

	private static PDCalendarOptions With(string property, string? value)
	{
		var options = new PDCalendarOptions();
		typeof(PDCalendarOptions).GetProperty(property)!.SetValue(options, value);
		return options;
	}

	private IRenderedComponent<PDCalendar<Show>> RenderWith(PDCalendarOptions? options, CalendarView view = CalendarView.Month)
		=> RenderCalendar(p => p.Add(x => x.Options, options), view: view);

	/// <summary>Verifies that each button takes a CSS class of its own in place of its built-in look, and keeps the class that names it.</summary>
	[Theory]
	[InlineData(nameof(PDCalendarOptions.PreviousCssClass), ".pdcal-previous", 1)]
	[InlineData(nameof(PDCalendarOptions.NextCssClass), ".pdcal-next", 1)]
	[InlineData(nameof(PDCalendarOptions.TodayCssClass), ".pdcal-today-button", 1)]
	[InlineData(nameof(PDCalendarOptions.ViewCssClass), ".pdcal-view-button[aria-pressed=false]", 2)]
	[InlineData(nameof(PDCalendarOptions.SelectedViewCssClass), ".pdcal-view-button[aria-pressed=true]", 1)]
	[InlineData(nameof(PDCalendarOptions.MoreCssClass), ".pdcal-day-items button:not(.pdcal-item)", 1)]
	public void Options_CssClass_ReplacesTheLookOfItsButton(string property, string selector, int buttons)
	{
		var calendar = RenderCalendar(p => p.Add(x => x.Options, With(property, "own-look")).Add(x => x.MaxItemsPerDay, 2));

		calendar.FindAll(selector).Should().HaveCount(buttons).And.OnlyContain(button => button.ClassList.Contains("own-look"));
		calendar.FindAll(".own-look").Should().HaveCount(buttons).And.OnlyContain(button => !button.ClassName!.Contains("secondary") && !button.ClassList.Contains("pdcal-more"));
	}

	/// <summary>Verifies that each button takes an icon of its own, beside its text when it has one.</summary>
	[Theory]
	[InlineData(nameof(PDCalendarOptions.PreviousIconCssClass), ".pdcal-previous", "")]
	[InlineData(nameof(PDCalendarOptions.NextIconCssClass), ".pdcal-next", "")]
	[InlineData(nameof(PDCalendarOptions.TodayIconCssClass), ".pdcal-today-button", "Today")]
	[InlineData(nameof(PDCalendarOptions.MonthIconCssClass), ".pdcal-view-button:nth-child(1)", "Month")]
	[InlineData(nameof(PDCalendarOptions.WeekIconCssClass), ".pdcal-view-button:nth-child(2)", "Week")]
	[InlineData(nameof(PDCalendarOptions.AgendaIconCssClass), ".pdcal-view-button:nth-child(3)", "Agenda")]
	[InlineData(nameof(PDCalendarOptions.MoreIconCssClass), ".pdcal-more", "+1 more")]
	public void Options_IconCssClass_IsDrawnInItsButton(string property, string selector, string text)
	{
		var calendar = RenderCalendar(p => p.Add(x => x.Options, With(property, "fas own-icon")).Add(x => x.MaxItemsPerDay, 2));

		calendar.FindAll(".own-icon").Should().ContainSingle().Which.GetAttribute("aria-hidden").Should().Be("true");
		calendar.FindAll($"{selector} > .own-icon").Should().ContainSingle();
		calendar.Find(selector).TextContent.Trim().Should().Be(text);
	}

	/// <summary>Verifies that the text beside an icon can be hidden, leaving it as the hover text and for a screen reader.</summary>
	[Fact]
	public void Options_ButtonTextCssClass_HidesTheTextOfAButtonWithAnIcon()
	{
		var calendar = RenderWith(new() { WeekIconCssClass = "fas fa-calendar-week", ButtonTextCssClass = "visually-hidden" });

		var buttons = calendar.FindAll(".pdcal-view-button");
		buttons[1].QuerySelector("span")!.ClassName.Should().Be("visually-hidden");
		buttons[1].TextContent.Trim().Should().Be("Week");
		buttons[1].GetAttribute("title").Should().Be("Week");
		buttons[0].Children.Should().BeEmpty("a button with no icon has nothing but its text to show");
	}

	/// <summary>Verifies that the buttons that go back and forward show their wording when they have no icon, so they are never blank.</summary>
	[Theory]
	[InlineData("")]
	[InlineData(null)]
	public void Options_WithNoIcon_PreviousAndNextShowTheirWording(string? icon)
	{
		var calendar = RenderWith(new() { PreviousIconCssClass = icon!, NextIconCssClass = icon! }, CalendarView.Week);

		calendar.Find(".pdcal-previous").TextContent.Trim().Should().Be("Previous week");
		calendar.Find(".pdcal-next").TextContent.Trim().Should().Be("Next week");
	}

	/// <summary>
	/// Verifies that every word can be replaced: with each set to a marker, nothing else is left in any view but the items'
	/// own titles and the names of days and months, whether shown, hovered over or read out.
	/// </summary>
	[Fact]
	public void Options_EveryWord_CanBeReplaced()
	{
		var defaults = new PDCalendarOptions();
		var options = new PDCalendarOptions();
		foreach (var property in _wording)
		{
			var placeholders = new[] { "{0}", "{1}" }.Where(((string)property.GetValue(defaults)!).Contains);
			property.SetValue(options, $"«{property.Name}|{string.Join('|', placeholders)}»");
		}

		options.PreviousIconCssClass = string.Empty;
		Show clocksBack = new(5, "Clocks", new(2026, 10, 24, 22, 0, 0, _bst), new(2026, 10, 25, 3, 0, 0, TimeSpan.Zero));
		Show[] shows = [_morning, _news, _lateShow, _festival, clocksBack];
		(CalendarView View, DateOnly Date, Show[] Shows)[] drawn =
		[
			(CalendarView.Month, _oct15, shows),
			(CalendarView.Week, _oct15, shows),
			(CalendarView.Week, new(2026, 10, 25), shows),
			(CalendarView.Week, new(2027, 3, 28), shows),
			(CalendarView.Agenda, _oct15, shows),
			(CalendarView.Agenda, _oct15, [])
		];

		var found = string.Join('\n', drawn.SelectMany(d => WordsIn(RenderCalendar(
			p => p.Add(x => x.Options, options).Add(x => x.MaxItemsPerDay, 1).Add(x => x.MaxItemsSideBySide, 1).Add(x => x.IsDisabledSelector, s => s.Id == _news.Id),
			d.Shows, d.Date, d.View))));

		_wording.Should().OnlyContain(property => found.Contains($"«{property.Name}|"));
		var culture = CultureInfo.CurrentCulture.DateTimeFormat;
		string[] known = [.. shows.Select(s => s.Title), .. culture.DayNames, .. culture.AbbreviatedDayNames, .. culture.MonthNames, .. culture.AbbreviatedMonthNames, "UTC"];
		var words = known.SelectMany(name => Words().Matches(name).Select(match => match.Value)).ToHashSet();
		Words().Matches(Markers().Replace(found, " ")).Select(match => match.Value).Distinct().Except(words).Should().BeEmpty();
	}

	private static IEnumerable<string> WordsIn(IRenderedComponent<PDCalendar<Show>> calendar)
	{
		return calendar.FindAll("*").SelectMany(element => new[] { element.GetAttribute("title"), element.GetAttribute("aria-label") }
			.Concat(element.ChildNodes.OfType<IText>().Select(text => text.Data))
			.OfType<string>());
	}

	/// <summary>Verifies that wording whose placeholders cannot be filled in is shown as the default, rather than ending the page.</summary>
	[Theory]
	[InlineData("{0")]
	[InlineData("{5} more")]
	[InlineData(null)]
	public void Options_UnusableWording_IsShownAsTheDefault(string? wording)
	{
		var options = new PDCalendarOptions { MoreText = wording!, RangeText = wording! };

		var calendar = RenderCalendar(p => p.Add(x => x.Options, options).Add(x => x.MaxItemsPerDay, 2));
		var week = RenderWith(options, CalendarView.Week);

		calendar.Find(".pdcal-more").TextContent.Trim().Should().Be("+1 more");
		week.Instance.Title.Should().Be(RenderWith(null, CalendarView.Week).Instance.Title);
	}

	/// <summary>Verifies that text with no placeholder is shown as it is written, braces and all.</summary>
	[Fact]
	public void Options_TextWithNoPlaceholder_IsShownAsWritten()
		=> RenderWith(new() { TodayText = "{Now}" }).Find(".pdcal-today-button").TextContent.Trim().Should().Be("{Now}");

	/// <summary>Verifies that the app's options are used by a calendar with none of its own, and replaced by those it has.</summary>
	[Fact]
	public void Options_AreTheAppsUnlessTheCalendarHasItsOwn()
	{
		Services.AddPanoramicDataBlazor(options =>
		{
			options.Calendar.TodayText = "App today";
			options.Calendar.WeekText = "App week";
		});

		var apps = RenderWith(null);
		var own = RenderWith(new() { TodayText = "Own today" });

		apps.Find(".pdcal-today-button").TextContent.Trim().Should().Be("App today");
		own.Find(".pdcal-today-button").TextContent.Trim().Should().Be("Own today");
		own.FindAll(".pdcal-view-button")[1].TextContent.Trim().Should().Be("Week");
	}

	/// <summary>Verifies that a calendar's own EmptyText and AriaLabel win over the options, even when they are the same as the default.</summary>
	[Theory]
	[InlineData("Nothing on", "Radio")]
	[InlineData("No items", "Calendar")]
	public void Options_EmptyTextAndAriaLabelOfTheCalendar_Win(string emptyText, string ariaLabel)
	{
		var options = new PDCalendarOptions { NoItemsText = "Option empty", CalendarLabel = "Option label" };

		var given = RenderCalendar(p => p.Add(x => x.Options, options).Add(x => x.EmptyText, emptyText).Add(x => x.AriaLabel, ariaLabel), [], view: CalendarView.Agenda);
		var unset = RenderCalendar(p => p.Add(x => x.Options, options), [], view: CalendarView.Agenda);

		given.Find(".pdcal-empty").TextContent.Should().Be(emptyText);
		given.Find(".pdcal-toolbar").GetAttribute("aria-label").Should().Be($"{ariaLabel} navigation");
		unset.Find(".pdcal-empty").TextContent.Should().Be("Option empty");
		unset.Find(".pdcal-toolbar").GetAttribute("aria-label").Should().Be("Option label navigation");
	}

	/// <summary>Verifies that a change to the options is shown when the calendar is next drawn.</summary>
	[Fact]
	public void Options_Changed_AreShownWhenNextDrawn()
	{
		var options = new PDCalendarOptions();
		var calendar = RenderWith(options);

		options.TodayText = "Now";
		calendar.Render(p => p.Add(x => x.Options, options));

		calendar.Find(".pdcal-today-button").TextContent.Trim().Should().Be("Now");
	}

	/// <summary>Verifies that a calendar with no options draws its buttons exactly as it did before there were any.</summary>
	[Fact]
	public void Options_NotSet_ButtonsAreDrawnAsBefore()
	{
		var calendar = RenderCalendar(p => p.Add(x => x.MaxItemsPerDay, 2));

		calendar.Find(".pdcal-previous").MarkupMatches("""
			<button type="button" class="btn btn-outline-secondary pdcal-previous" title="Previous month" aria-label="Previous month"><i class="fas fa-chevron-left" aria-hidden="true"></i></button>
			""");
		calendar.Find(".pdcal-today-button").MarkupMatches("""<button type="button" class="btn btn-sm btn-outline-secondary pdcal-today-button">Today</button>""");
		calendar.Find(".pdcal-views").MarkupMatches("""
			<div class="btn-group btn-group-sm pdcal-views" role="group" aria-label="View">
				<button type="button" class="btn btn-secondary active pdcal-view-button" aria-pressed="true">Month</button>
				<button type="button" class="btn btn-outline-secondary pdcal-view-button" aria-pressed="false">Week</button>
				<button type="button" class="btn btn-outline-secondary pdcal-view-button" aria-pressed="false">Agenda</button>
			</div>
			""");
		calendar.Find(".pdcal-more").MarkupMatches($"""
			<button type="button" class="pdcal-more" aria-label="Show all 3 items on {Long(_oct15)}">+1 more</button>
			""");
	}
}

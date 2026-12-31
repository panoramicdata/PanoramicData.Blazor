using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Enums;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for <see cref="PDCalendar{TItem}.AllDaySelector"/>: the items it chooses are bars above the hours of the week view.
/// </summary>
public partial class PDCalendarTests
{
	// Tuesday 12:00 to Thursday 09:00, and one that covers the whole week and more.
	private readonly Show _appeal = new(8, "Appeal", At(13, 12), At(15, 9));
	private readonly Show _poll = new(9, "Poll", At(1, 0), At(30, 0));

	private static bool LastsADay(Show show) => show.End - show.Start >= TimeSpan.FromDays(1);

	private IRenderedComponent<PDCalendar<Show>> RenderWithStrip(
		Action<ComponentParameterCollectionBuilder<PDCalendar<Show>>>? configure = null,
		CalendarView view = CalendarView.Week)
		=> RenderCalendar(
			p =>
			{
				p.Add(x => x.AllDaySelector, LastsADay);
				configure?.Invoke(p);
			},
			[_morning, _appeal, _poll],
			view: view);

	/// <summary>Verifies that each chosen item is one bar across its days, named and labelled, and is not in the hours as well.</summary>
	[Fact]
	public void AllDay_ChosenItems_AreBarsAboveTheHours()
	{
		var calendar = RenderWithStrip();

		var bars = calendar.FindAll(".pdcal-all-day .pdcal-item");
		bars.Select(bar => (Clean(bar), bar.GetAttribute("style"))).Should().Equal(
			("Poll", "grid-area:1 / 1 / auto / span 7"),
			("Appeal", "grid-area:2 / 2 / auto / span 3"));
		bars[0].ClassList.Should().Contain("pdcal-item-continues-before").And.Contain("pdcal-item-continues-after");
		bars[1].ClassList.Should().NotContain("pdcal-item-continues-before").And.NotContain("pdcal-item-continues-after");
		bars[1].GetAttribute("aria-label").Should().Be($"Appeal, {Long(new(2026, 10, 13))} to {Long(_oct15)}");
		bars[1].GetAttribute("title").Should().Be("Appeal, 13 Oct 12:00 to 15 Oct 09:00");
		calendar.Find(".pdcal-all-day [role=rowheader]").TextContent.Trim().Should().Be("All day");
		calendar.FindAll(".pdcal-week-items .pdcal-item-title").Select(title => title.TextContent).Should().Equal("Morning show");
		calendar.Find(".pdcal-week-scroll").GetAttribute("style").Should().Be("max-height:36rem;--pdcal-all-day-rows:2");
	}

	/// <summary>Verifies that a bar for one day gives that day, and the calendar's own details of an item apply to it.</summary>
	[Fact]
	public void AllDay_Bar_UsesTheItemsOwnDetails()
	{
		var calendar = RenderWeek(
			p => p
				.Add(x => x.AllDaySelector, _ => true)
				.Add(x => x.CssClassSelector, _ => "mine")
				.Add(x => x.TooltipSelector, _ => "My tip")
				.Add(x => x.IsDisabledSelector, _ => true),
			[_morning]);

		var bar = calendar.Find(".pdcal-all-day .pdcal-item");
		bar.ClassList.Should().Contain("mine").And.Contain("pdcal-item-disabled");
		bar.GetAttribute("title").Should().Be("My tip");
		bar.GetAttribute("aria-label").Should().Be($"Morning show, {Long(_oct15)}, unavailable");
		bar.HasAttribute("disabled").Should().BeTrue();
	}

	/// <summary>Verifies that there is no strip with nothing to put in it.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void AllDay_WithNothingChosen_HasNoStrip(bool hasSelector)
	{
		var calendar = RenderWeek(p => p.Add(x => x.AllDaySelector, hasSelector ? _ => false : null));

		calendar.FindAll(".pdcal-all-day").Should().BeEmpty();
		calendar.Find(".pdcal-week-scroll").ClassName.Should().Be("pdcal-week-scroll");
		calendar.Find(".pdcal-week-scroll").GetAttribute("style").Should().Be("max-height:36rem");
	}

	/// <summary>Verifies that the month and agenda views show the chosen items as they do any other.</summary>
	[Theory]
	[InlineData(CalendarView.Month)]
	[InlineData(CalendarView.Agenda)]
	public void AllDay_InOtherViews_ChangesNothing(CalendarView view)
	{
		var calendar = RenderWithStrip(view: view);

		calendar.FindAll(".pdcal-all-day").Should().BeEmpty();
		Titles(calendar).Should().Contain("Poll").And.Contain("Appeal");
	}

	/// <summary>Verifies that a bar is chosen like any other item, and outlined.</summary>
	[Fact]
	public async Task AllDay_Bar_CanBeSelected()
	{
		var (selected, opened) = (new List<Show>(), new List<Show>());
		var calendar = RenderWithStrip(p => p.Add(x => x.OnItemSelected, selected.Add).Add(x => x.OnItemDoubleClick, opened.Add));

		await calendar.FindAll(".pdcal-all-day .pdcal-item")[1].ClickAsync(new MouseEventArgs());
		await calendar.FindAll(".pdcal-all-day .pdcal-item")[1].DoubleClickAsync(new MouseEventArgs());

		selected.Should().Equal(_appeal);
		opened.Should().Equal(_appeal);
		var bar = calendar.FindAll(".pdcal-item-selected").Should().ContainSingle().Subject;
		Clean(bar).Should().Be("Appeal");
		bar.GetAttribute("aria-pressed").Should().Be("true");
	}

	/// <summary>Verifies that the items in the strip do not count towards the limit on items side by side.</summary>
	[Fact]
	public void AllDay_Items_AreNotFoldedWithTheHours()
	{
		var calendar = RenderWithStrip(p => p.Add(x => x.MaxItemsSideBySide, 1));

		calendar.FindAll(".pdcal-overlap").Should().BeEmpty();
	}

	/// <summary>Verifies that the host draws a bar, given its days, and can add to the calendar's own.</summary>
	[Fact]
	public void AllDayTemplate_DrawsTheBar()
	{
		var calendar = RenderWithStrip(p => p.Add(x => x.AllDayTemplate, part => builder =>
		{
			builder.AddContent(0, part.DefaultContent);
			builder.AddMarkupContent(1, $" <b>{part.Item.Id}: {part.Bar.DayCount} days</b>");
		}));

		calendar.FindAll(".pdcal-all-day .pdcal-item").Select(Clean).Should().Equal("Poll 9: 7 days", "Appeal 8: 3 days");
	}

	/// <summary>Verifies that a bar whose template fails is drawn as the calendar draws it.</summary>
	[Fact]
	public void AllDayTemplate_ThatFails_LeavesTheBarAsItWas()
	{
		var calendar = RenderHandled(p => p.Add(x => x.AllDaySelector, _ => true).Add(x => x.AllDayTemplate, _ => Broken<RenderFragment>()));

		calendar.FindAll(".pdcal-all-day .pdcal-item").Select(Clean).Should().Equal("Morning show", "News");
		ShouldHaveFailedOnce();
	}

	/// <summary>Verifies that an item is left in the hours when asking whether it belongs in the strip fails.</summary>
	[Fact]
	public void AllDaySelector_ThatFails_LeavesTheItemInTheHours()
	{
		var calendar = RenderHandled(p => p.Add(x => x.AllDaySelector, show => show == _news ? Broken<bool>() : true));

		calendar.FindAll(".pdcal-all-day .pdcal-item").Select(Clean).Should().Equal("Morning show");
		calendar.FindAll(".pdcal-week-items .pdcal-item-title").Select(title => title.TextContent).Should().Equal("News");
		ShouldHaveFailedOnce();
	}
}

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Enums;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for the host's own content in the calendar: its day headings, the parts of its items, and its hours.
/// </summary>
public partial class PDCalendarTests
{
	private static RenderFragment Say(string text) => builder => builder.AddContent(0, text);

	private static string Clean(AngleSharp.Dom.INode node) => string.Join(' ', node.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

	/// <summary>Verifies that the host draws each day's heading, given the day and whether it is today.</summary>
	[Fact]
	public void DayHeaderTemplate_DrawsTheHeadingOfEachDay()
	{
		var days = new List<CalendarDayContext>();

		var calendar = RenderWeek(p => p.Add(x => x.DayHeaderTemplate, day =>
		{
			days.Add(day);
			return Say($"{day.Date.Day}!");
		}));

		days.Select(day => day.Date).Distinct().Should().Equal(Enumerable.Range(12, 7).Select(day => new DateOnly(2026, 10, day)));
		days.Where(day => day.IsToday).Select(day => day.Date).Distinct().Should().Equal(_oct15);
		calendar.FindAll(".pdcal-week-day-header")[3].TextContent.Should().EndWith("15!");
		calendar.FindAll(".pdcal-weekday-name").Should().BeEmpty();
	}

	/// <summary>Verifies that a heading can add to the calendar's own, which is read out once, in full, before what the host adds.</summary>
	[Fact]
	public void DayHeaderTemplate_CanAddToTheHeading()
	{
		var plain = RenderWeek(date: new DateOnly(2026, 10, 25)).FindAll(".pdcal-week-day-header")[6];

		var calendar = RenderWeek(
			p => p.Add(x => x.DayHeaderTemplate, day => builder =>
			{
				builder.AddContent(0, day.DefaultContent);
				builder.AddMarkupContent(1, "<b>12 runs</b>");
			}),
			date: new DateOnly(2026, 10, 25));

		var heading = calendar.FindAll(".pdcal-week-day-header")[6];
		heading.QuerySelectorAll("[aria-hidden=true]").Select(Clean).Should().Equal(plain.Children.Select(Clean)).And.HaveCount(3);
		heading.HasAttribute("aria-label").Should().BeFalse("a label would be read out instead of what the host adds");
		heading.QuerySelector(".visually-hidden")!.TextContent.Should().Be(plain.GetAttribute("aria-label"));
		heading.QuerySelector("b")!.TextContent.Should().Be("12 runs");
	}

	/// <summary>Verifies that the host can say something above the hours, and that they are still named for a screen reader.</summary>
	[Fact]
	public void CornerTemplate_IsShownAboveTheHours()
	{
		var corner = RenderWeek(p => p.Add(x => x.CornerTemplate, Say("UTC"))).Find(".pdcal-axis-corner");

		Clean(corner).Should().Be("TimeUTC");
		corner.QuerySelector(".visually-hidden")!.TextContent.Should().Be("Time");
		Clean(RenderWeek().Find(".pdcal-axis-corner")).Should().Be("Time");
	}

	/// <summary>Verifies that the corner is left empty when what the host shows there fails.</summary>
	[Fact]
	public void CornerTemplate_ThatFails_LeavesTheCornerEmpty()
	{
		var calendar = RenderHandled(p => p.Add(x => x.CornerTemplate, _ => Broken<bool>()));

		Clean(calendar.Find(".pdcal-axis-corner")).Should().Be("Time");
		ShouldHaveFailedOnce();
	}

	/// <summary>Verifies that an item crossing midnight is drawn as two parts, each knowing its own times and where the item carries on.</summary>
	[Fact]
	public void SegmentTemplate_IsGivenThePartOfTheItemOnEachDay()
	{
		var parts = new Dictionary<DateOnly, CalendarItemContext<Show>>();

		var calendar = RenderWeek(
			p => p.Add(x => x.SegmentTemplate, part =>
			{
				parts[part.Segment.Date] = part;
				return Say($"{part.Item.Title}, {part.TimeText}");
			}),
			[_lateShow]);

		calendar.FindAll(".pdcal-item").Select(Clean).Should().Equal("Late show, From 22:00", "Late show, Until 02:00");
		var (before, after) = (parts[new(2026, 10, 14)].Segment, parts[_oct15].Segment);
		(before.Start, before.End, before.ContinuesBefore, before.ContinuesAfter).Should().Be((At(14, 22), At(15, 0), false, true));
		(after.Start, after.End, after.ContinuesBefore, after.ContinuesAfter).Should().Be((At(15, 0), At(15, 2), true, false));
	}

	/// <summary>Verifies that every view uses the template and says which view it is, and that the item is still a button with its own name.</summary>
	[Theory]
	[InlineData(CalendarView.Month)]
	[InlineData(CalendarView.Week)]
	[InlineData(CalendarView.Agenda)]
	public void SegmentTemplate_IsUsedInEveryView(CalendarView view)
	{
		var calendar = RenderCalendar(p => p.Add(x => x.SegmentTemplate, part => Say($"{part.View}: {part.Item.Title}")), [_morning], view: view);

		var item = calendar.FindAll(".pdcal-item").Should().ContainSingle().Subject;
		Clean(item).Should().Be($"{view}: Morning show");
		item.GetAttribute("aria-label").Should().Be($"Morning show, {Long(_oct15)}, 09:00 to 10:00");
	}

	/// <summary>Verifies that a template can add to the item as the calendar draws it, and is used rather than ItemTemplate.</summary>
	[Fact]
	public void SegmentTemplate_CanAddToTheItem_AndWinsOverItemTemplate()
	{
		var plain = RenderWeek(items: [_morning]).Find(".pdcal-item");

		var item = RenderWeek(
			p => p
				.Add(x => x.ItemTemplate, _ => Say("item template"))
				.Add(x => x.SegmentTemplate, part => builder =>
				{
					builder.AddContent(0, part.DefaultContent);
					builder.AddMarkupContent(1, "<b>OK</b>");
				}),
			[_morning]).Find(".pdcal-item");

		item.QuerySelectorAll("span").Select(span => span.OuterHtml).Should().Equal(plain.QuerySelectorAll("span").Select(span => span.OuterHtml));
		item.QuerySelector("b")!.TextContent.Should().Be("OK");
		item.TextContent.Should().NotContain("item template");
	}

	/// <summary>Verifies that each hour of each day takes the host's classes beside its own, and that an hour the clocks skip is not asked about.</summary>
	[Fact]
	public void SlotCssClassSelector_AddsToTheClassOfEachHour()
	{
		var asked = new HashSet<DateTimeOffset>();

		var calendar = RenderWeek(
			p => p.Add(x => x.SlotCssClassSelector, slot =>
			{
				asked.Add(slot.Start);
				return slot.Hour == 9 ? "busy" : null;
			}),
			date: new DateOnly(2027, 3, 28));

		calendar.FindAll(".busy").Should().HaveCount(7).And.OnlyContain(slot => slot.ClassList.Contains("pdcal-slot") && slot.GetAttribute("aria-label")!.EndsWith("09:00"));
		asked.Should().HaveCount((7 * 24) - 1);
		calendar.FindAll(".pdcal-slot-none").Should().ContainSingle();
	}

	/// <summary>Verifies that the host draws each hour of each day, that the hour's name is read out before it, and that a click on it chooses the hour.</summary>
	[Fact]
	public async Task SlotTemplate_DrawsEachHour()
	{
		var chosen = new List<DateTimeOffset>();
		var calendar = RenderWeek(p => p
			.Add(x => x.SlotTemplate, slot => builder => builder.AddMarkupContent(0, $"<b>{slot.LocalStart:ddd HH}</b>"))
			.Add(x => x.OnSlotSelected, chosen.Add));

		var slot = calendar.Find($"#{calendar.Instance.Id}-20261015-9");
		slot.QuerySelector("b")!.TextContent.Should().Be($"{At(15, 9):ddd HH}");
		slot.HasAttribute("aria-label").Should().BeFalse("a label would be read out instead of what the host draws");
		slot.QuerySelector(".visually-hidden")!.TextContent.Should().Be($"{Long(_oct15)}, 09:00");
		await slot.QuerySelector("b")!.ClickAsync(new MouseEventArgs());

		chosen.Should().Equal(At(15, 9));
	}

	/// <summary>Verifies that an hour the clocks skip keeps its own description and has nothing drawn in it.</summary>
	[Fact]
	public void SlotTemplate_IsNotUsedForAnHourTheClocksSkip()
	{
		var calendar = RenderWeek(p => p.Add(x => x.SlotTemplate, _ => Say("x")), date: new DateOnly(2027, 3, 28));

		var skipped = calendar.Find(".pdcal-slot-none");
		skipped.TextContent.Should().BeEmpty();
		skipped.GetAttribute("aria-label").Should().EndWith("this hour does not occur on this day");
	}

	/// <summary>Verifies that where a template fails, that one place is drawn as it would be without it and the host is told once.</summary>
	[Fact]
	public void DayHeaderTemplate_ThatFailsForADay_LeavesThatDaysOwnHeading()
	{
		var calendar = RenderHandled(p => p.Add(x => x.DayHeaderTemplate, day => day.IsToday ? Broken<RenderFragment>() : Say("mine")));

		var headings = calendar.FindAll(".pdcal-week-day-header");
		headings[3].QuerySelector(".pdcal-day-number")!.TextContent.Should().Be("15");
		headings.Where(heading => heading.TextContent.EndsWith("mine")).Should().HaveCount(6);
		ShouldHaveFailedOnce();
	}

	/// <summary>Verifies the same of the parts of the items.</summary>
	[Fact]
	public void SegmentTemplate_ThatFailsForAnItem_LeavesThatItemAsItWas()
	{
		var calendar = RenderHandled(p => p.Add(x => x.SegmentTemplate, part => part.Item == _news ? Broken<RenderFragment>() : Say("mine")));

		var items = calendar.FindAll(".pdcal-item").Select(Clean).ToList();
		items.Should().HaveCount(2).And.Contain("mine").And.Contain(text => text.Contains("News") && text.Contains("09:30 to 10:30"));
		ShouldHaveFailedOnce();
	}

	/// <summary>Verifies the same of the hours, whose name is still read out.</summary>
	[Fact]
	public void SlotTemplate_ThatFailsForAnHour_LeavesThatHourEmpty()
	{
		var calendar = RenderHandled(p => p.Add(x => x.SlotTemplate, slot => slot.Start == At(15, 9) ? Broken<RenderFragment>() : Say("mine")));

		Clean(calendar.Find($"#{calendar.Instance.Id}-20261015-9")).Should().Be($"{Long(_oct15)}, 09:00");
		calendar.FindAll(".pdcal-slot").Count(slot => Clean(slot).EndsWith(" mine")).Should().Be((7 * 24) - 1);
		ShouldHaveFailedOnce();
	}

	/// <summary>Verifies that a failing class selector leaves the hours without the host's classes.</summary>
	[Fact]
	public void SlotCssClassSelector_ThatFails_LeavesTheHoursAsTheyWere()
	{
		var calendar = RenderHandled(p => p.Add(x => x.SlotCssClassSelector, _ => Broken<string>()));

		calendar.FindAll(".pdcal-slot").Should().HaveCount(7 * 24);
		ShouldHaveFailedOnce();
	}

	/// <summary>Verifies that a template that fails is thrown when the host asks for no failures, as its other code is.</summary>
	[Theory]
	[InlineData(nameof(PDCalendar<Show>.DayHeaderTemplate))]
	[InlineData(nameof(PDCalendar<Show>.SegmentTemplate))]
	[InlineData(nameof(PDCalendar<Show>.SlotTemplate))]
	[InlineData(nameof(PDCalendar<Show>.SlotCssClassSelector))]
	public void Templates_ThatFail_AreThrownWithNoExceptionHandler(string parameter)
	{
		var draw = () => RenderWeek(p => _ = parameter switch
		{
			nameof(PDCalendar<Show>.DayHeaderTemplate) => p.Add(x => x.DayHeaderTemplate, _ => Broken<RenderFragment>()),
			nameof(PDCalendar<Show>.SegmentTemplate) => p.Add(x => x.SegmentTemplate, _ => Broken<RenderFragment>()),
			nameof(PDCalendar<Show>.SlotTemplate) => p.Add(x => x.SlotTemplate, _ => Broken<RenderFragment>()),
			_ => p.Add(x => x.SlotCssClassSelector, _ => Broken<string>())
		});

		draw.Should().Throw<InvalidOperationException>().WithMessage("Host failed");
	}
}

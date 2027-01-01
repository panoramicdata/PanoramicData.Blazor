using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Enums;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// How <see cref="PDCalendar{TItem}.MonthOrderSelector"/> chooses what a day of the month view lists first.
/// </summary>
public partial class PDCalendarTests
{
	private static IEnumerable<string> TitlesOn15th(IRenderedComponent<PDCalendar<Show>> calendar)
		=> Day(calendar, _oct15).QuerySelectorAll(".pdcal-item-title").Select(title => title.TextContent);

	/// <summary>The items that come first are the ones listed, and each still says its real time.</summary>
	[Fact]
	public void MonthOrder_ListsWhatComesFirst_WithItsRealTime()
	{
		var label = Day(RenderCalendar(), _oct15).QuerySelectorAll(".pdcal-item").Single(item => item.TextContent.Contains("News", StringComparison.Ordinal)).GetAttribute("aria-label");

		var calendar = RenderCalendar(p => p.Add(x => x.MaxItemsPerDay, 1).Add(x => x.MonthOrderSelector, show => show.Id == 2 ? -1 : 0));

		TitlesOn15th(calendar).Should().Equal("News");
		Day(calendar, _oct15).QuerySelector(".pdcal-item")!.GetAttribute("aria-label").Should().Be(label).And.Contain("09:30");
		Day(calendar, _oct15).QuerySelector(".pdcal-more")!.TextContent.Trim().Should().Be("+2 more");
	}

	/// <summary>The lowest comes first, and items in the same place stay as they are with no order.</summary>
	[Fact]
	public void MonthOrder_LeavesItemsInTheSamePlaceAsTheyWere()
	{
		TitlesOn15th(RenderCalendar()).Should().Equal("Late show", "Morning show", "News");
		TitlesOn15th(RenderCalendar(p => p.Add(x => x.MonthOrderSelector, _ => 5))).Should().Equal("Late show", "Morning show", "News");
		TitlesOn15th(RenderCalendar(p => p.Add(x => x.MonthOrderSelector, show => show.Id == 3 ? 1 : 0))).Should().Equal("Morning show", "News", "Late show");
		TitlesOn15th(RenderCalendar(p => p.Add(x => x.MonthOrderSelector, show => show.Id == 1 ? int.MaxValue : int.MinValue))).Should().Equal("Late show", "News", "Morning show");
	}

	/// <summary>The other views are always in time order.</summary>
	/// <param name="view">The view.</param>
	[Theory]
	[InlineData(CalendarView.Week)]
	[InlineData(CalendarView.Agenda)]
	public void MonthOrder_LeavesTheOtherViewsInTimeOrder(CalendarView view)
		=> Titles(RenderCalendar(p => p.Add(x => x.MonthOrderSelector, show => -show.Id), view: view))
			.Should().Equal(Titles(RenderCalendar(view: view)));

	/// <summary>A new order takes effect when the host draws again.</summary>
	[Fact]
	public void MonthOrder_FollowsTheHost()
	{
		var calendar = RenderCalendar(p => p.Add(x => x.MonthOrderSelector, show => show.Id));
		TitlesOn15th(calendar).Should().Equal("Morning show", "News", "Late show");

		calendar.Render(p => p.Add(x => x.MonthOrderSelector, show => -show.Id));

		TitlesOn15th(calendar).Should().Equal("Late show", "News", "Morning show");
	}

	/// <summary>An order that fails leaves every day in time order, and is passed on once.</summary>
	[Fact]
	public void MonthOrder_ThatFails_LeavesTimeOrder_AndIsPassedOnOnce()
	{
		var calendar = RenderCalendar(p => p
			.Add(x => x.ExceptionHandler, _failures.Add)
			.Add(x => x.MonthOrderSelector, show => show.Id == 2 ? Broken<int>() : -show.Id));

		TitlesOn15th(calendar).Should().Equal("Late show", "Morning show", "News");
		calendar.Render();
		ShouldHaveFailedOnce();

		var unhandled = () => RenderCalendar(p => p.Add(x => x.MonthOrderSelector, _ => Broken<int>()));
		unhandled.Should().Throw<InvalidOperationException>().WithMessage("Host failed");
	}
}

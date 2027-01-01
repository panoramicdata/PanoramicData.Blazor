using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Enums;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// How <see cref="PDCalendar{TItem}.OnMoreSelected"/> gives "+n more" to the host, rather than opening the day's agenda.
/// </summary>
public partial class PDCalendarTests
{
	private readonly List<CalendarDayItems<Show>> _chosenDays = [];

	private static Task ClickMoreAsync(IRenderedComponent<PDCalendar<Show>> calendar, DateOnly date)
		=> Day(calendar, date).QuerySelector(".pdcal-more")!.ClickAsync(new MouseEventArgs());

	/// <summary>A host that handles it is given every item of the day, as the day lists them, and the month stays shown.</summary>
	[Fact]
	public async Task More_Handled_GivesTheHostTheDay_AndLeavesTheMonth()
	{
		var dates = new List<DateOnly?>();
		var calendar = RenderCalendar(p => p
			.Add(x => x.MaxItemsPerDay, 1)
			.Add(x => x.MonthOrderSelector, show => show.Id == 2 ? 0 : 1)
			.Add(x => x.OnMoreSelected, _chosenDays.Add)
			.Add(x => x.DateChanged, dates.Add));

		await ClickMoreAsync(calendar, _oct15);

		var day = _chosenDays.Should().ContainSingle().Subject;
		day.Date.Should().Be(_oct15);
		day.Segments.Select(segment => segment.Item).Should().Equal(_news, _lateShow, _morning);
		(calendar.Instance.CurrentView, calendar.Instance.CurrentDate).Should().Be((CalendarView.Month, _oct15));
		dates.Should().BeEmpty();
	}

	/// <summary>A day of the month before or after does not move the calendar to that month.</summary>
	[Fact]
	public async Task More_OnADayOutsideTheMonth_StaysInTheMonth()
	{
		Show[] shows = [new(8, "First", new(2026, 9, 28, 9, 0, 0, _bst), new(2026, 9, 28, 10, 0, 0, _bst)), new(9, "Second", new(2026, 9, 28, 11, 0, 0, _bst), new(2026, 9, 28, 12, 0, 0, _bst))];
		var calendar = RenderCalendar(p => p.Add(x => x.MaxItemsPerDay, 1).Add(x => x.OnMoreSelected, _chosenDays.Add), shows);

		await ClickMoreAsync(calendar, new DateOnly(2026, 9, 28));

		_chosenDays.Should().ContainSingle().Which.Segments.Should().HaveCount(2);
		calendar.Instance.CurrentDate.Should().Be(_oct15);
	}

	/// <summary>It takes the selection from an item, as a block of the week view does.</summary>
	[Fact]
	public async Task More_Handled_TakesTheSelectionFromAnItem()
	{
		var changes = new List<Show?>();
		var calendar = RenderCalendar(p => p
			.Add(x => x.MaxItemsPerDay, 1)
			.Add(x => x.OnMoreSelected, _chosenDays.Add)
			.Add(x => x.SelectedItem, _lateShow)
			.Add(x => x.SelectedItemChanged, changes.Add));
		calendar.FindAll(".pdcal-item-selected").Should().NotBeEmpty();

		await ClickMoreAsync(calendar, _oct15);

		changes.Should().Equal((Show?)null);
		calendar.FindAll(".pdcal-item-selected").Should().BeEmpty();
	}

	/// <summary>A day that cannot be chosen gives the host nothing.</summary>
	[Fact]
	public async Task More_OnADisabledDay_DoesNothing()
	{
		var calendar = RenderCalendar(p => p
			.Add(x => x.MaxItemsPerDay, 1)
			.Add(x => x.MaxDate, new DateOnly(2026, 10, 14))
			.Add(x => x.OnMoreSelected, _chosenDays.Add));

		await ClickMoreAsync(calendar, _oct15);

		_chosenDays.Should().BeEmpty();
	}
}

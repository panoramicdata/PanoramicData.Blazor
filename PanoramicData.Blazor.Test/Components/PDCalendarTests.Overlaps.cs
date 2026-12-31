using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Enums;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for <see cref="PDCalendar{TItem}.MaxItemsSideBySide"/>: past it, items under way at once are one block that can be selected.
/// </summary>
public partial class PDCalendarTests
{
	private readonly Show _sport = new(6, "Sport", At(15, 9, 45), At(15, 11));
	private readonly List<CalendarOverlap<Show>> _chosenOverlaps = [];

	private IRenderedComponent<PDCalendar<Show>> RenderCrowded(
		Action<ComponentParameterCollectionBuilder<PDCalendar<Show>>>? configure = null,
		int limit = 2,
		CalendarView view = CalendarView.Week)
		=> RenderCalendar(
			p =>
			{
				p.Add(x => x.MaxItemsSideBySide, limit);
				configure?.Invoke(p);
			},
			[_morning, _news, _sport, _festival],
			view: view);

	/// <summary>Verifies that items past the limit are one block, saying how many it holds and when, with their names as hover text.</summary>
	[Fact]
	public void Overlap_PastTheLimit_IsOneBlock()
	{
		var calendar = RenderCrowded();

		var block = Column(calendar, "2026-10-15").QuerySelectorAll(".pdcal-item").Should().ContainSingle().Subject;
		block.ClassList.Should().Contain("pdcal-overlap");
		block.QuerySelector(".pdcal-item-title")!.TextContent.Should().Be("3 items");
		block.QuerySelector(".pdcal-item-time")!.TextContent.Should().Be("09:00 to 11:00");
		block.GetAttribute("aria-label").Should().Be($"3 items, {Long(_oct15)}, 09:00 to 11:00");
		block.GetAttribute("title").Should().Be("Morning show, News, Sport");
		block.GetAttribute("style").Should().Be("top:432px;height:96px;left:0%;width:100%");
	}

	/// <summary>Verifies that nothing is folded with no limit, within it, or in the views that do not draw items side by side.</summary>
	[Theory]
	[InlineData(0, CalendarView.Week)]
	[InlineData(3, CalendarView.Week)]
	[InlineData(1, CalendarView.Month)]
	[InlineData(1, CalendarView.Agenda)]
	public void Overlap_WithinTheLimit_IsNotFolded(int limit, CalendarView view)
	{
		var calendar = RenderCrowded(limit: limit, view: view);

		calendar.FindAll(".pdcal-overlap").Should().BeEmpty();
		calendar.FindAll(".pdcal-item").Select(item => item.GetAttribute("aria-label")).Where(label => label!.Contains(Long(_oct15))).Should().HaveCount(3);
	}

	/// <summary>Verifies that the hover text names the first ten items and counts the rest.</summary>
	[Fact]
	public void Overlap_OfManyItems_NamesTheFirstTen()
	{
		var shows = Enumerable.Range(1, 14).Select(id => new Show(id, $"S{id}", At(15, 9), At(15, 10)));

		var calendar = RenderWeek(p => p.Add(x => x.MaxItemsSideBySide, 2), shows);

		calendar.Find(".pdcal-overlap").GetAttribute("title").Should().Be("S1, S2, S3, S4, S5, S6, S7, S8, S9, S10, +4 more");
	}

	/// <summary>Verifies that selecting a block tells the host what is in it, outlines it, and takes the selection from an item.</summary>
	[Fact]
	public async Task Overlap_Selected_TellsTheHostAndIsOutlined()
	{
		var changes = new List<Show?>();
		var calendar = RenderCrowded(p => p
			.Add(x => x.OnOverlapSelected, _chosenOverlaps.Add)
			.Add(x => x.SelectedItem, _festival)
			.Add(x => x.SelectedItemChanged, changes.Add));

		await calendar.Find(".pdcal-overlap").ClickAsync(new MouseEventArgs());

		var chosen = _chosenOverlaps.Should().ContainSingle().Subject;
		chosen.Segments.Select(segment => segment.Item).Should().Equal(_morning, _news, _sport);
		(chosen.Date, chosen.Start, chosen.End, chosen.MostAtOnce).Should().Be((_oct15, At(15, 9), At(15, 11), 3));
		changes.Should().Equal((Show?)null);
		calendar.FindAll(".pdcal-item-selected").Should().ContainSingle().Which.ClassList.Should().Contain("pdcal-overlap");
		calendar.Find(".pdcal-overlap").GetAttribute("aria-pressed").Should().Be("true");
		calendar.Instance.CurrentView.Should().Be(CalendarView.Week);
	}

	/// <summary>Verifies that a block stays outlined while the host shows an item in it as selected, and not for an item elsewhere.</summary>
	[Fact]
	public async Task Overlap_WithTheSelectedItemInIt_IsOutlined()
	{
		var calendar = RenderCrowded(p => p.Add(x => x.OnOverlapSelected, _chosenOverlaps.Add));
		await calendar.Find(".pdcal-overlap").ClickAsync(new MouseEventArgs());

		calendar.Render(p => p.Add(x => x.SelectedItem, _news));
		calendar.Find(".pdcal-overlap").ClassList.Should().Contain("pdcal-item-selected");

		calendar.Render(p => p.Add(x => x.SelectedItem, _festival));
		calendar.Find(".pdcal-overlap").ClassList.Should().NotContain("pdcal-item-selected");
	}

	/// <summary>Verifies that choosing an item takes the outline from a block.</summary>
	[Fact]
	public async Task Overlap_WhenAnItemIsChosen_IsNoLongerOutlined()
	{
		Show evening = new(7, "Evening", At(15, 19), At(15, 20));
		var calendar = RenderWeek(p => p.Add(x => x.MaxItemsSideBySide, 2).Add(x => x.OnOverlapSelected, _chosenOverlaps.Add), [_morning, _news, _sport, evening]);
		await calendar.Find(".pdcal-overlap").ClickAsync(new MouseEventArgs());

		await calendar.Find(".pdcal-item:not(.pdcal-overlap)").ClickAsync(new MouseEventArgs());

		calendar.FindAll(".pdcal-item-selected").Should().ContainSingle().Which.ClassList.Should().NotContain("pdcal-overlap");
	}

	/// <summary>Verifies that a host that does not handle a block still lets the user see what is in it, where it offers the agenda.</summary>
	[Theory]
	[InlineData(true, CalendarView.Agenda)]
	[InlineData(false, CalendarView.Week)]
	public async Task Overlap_NotHandled_OpensTheAgendaOfTheDay(bool hasAgenda, CalendarView expected)
	{
		var calendar = RenderCrowded(p => p.Add(x => x.AvailableViews, hasAgenda ? [CalendarView.Week, CalendarView.Agenda] : [CalendarView.Week]));

		await calendar.Find(".pdcal-overlap").ClickAsync(new MouseEventArgs());

		(calendar.Instance.CurrentView, calendar.Instance.CurrentDate).Should().Be((expected, _oct15));
	}

	/// <summary>Verifies that the host draws a block, given what is in it, and can add to the calendar's own.</summary>
	[Fact]
	public void OverlapTemplate_DrawsTheBlock()
	{
		var calendar = RenderCrowded(p => p.Add(x => x.OverlapTemplate, block => builder =>
		{
			builder.AddMarkupContent(0, $"<b>{block.Overlap.MostAtOnce} at once, {block.TimeText}</b>");
			builder.AddContent(1, block.DefaultContent);
		}));

		var button = calendar.Find(".pdcal-overlap");
		button.QuerySelector("b")!.TextContent.Should().Be("3 at once, 09:00 to 11:00");
		button.QuerySelector(".pdcal-item-title")!.TextContent.Should().Be("3 items");
	}

	/// <summary>Verifies that a block whose template fails is drawn as the calendar draws it.</summary>
	[Fact]
	public void OverlapTemplate_ThatFails_LeavesTheBlockAsItWas()
	{
		var calendar = RenderHandled(p => p.Add(x => x.MaxItemsSideBySide, 1).Add(x => x.OverlapTemplate, _ => Broken<RenderFragment>()));

		calendar.Find(".pdcal-overlap .pdcal-item-title").TextContent.Should().Be("2 items");
		ShouldHaveFailedOnce();
	}
}

using AwesomeAssertions;
using PanoramicData.Blazor.Helpers;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Helpers;

/// <summary>Tests for <see cref="CalendarLayoutEngine"/>.</summary>
public class CalendarLayoutEngineTests
{
	private static readonly TimeSpan _bst = TimeSpan.FromHours(1);
	private static readonly DateOnly _oct14 = new(2026, 10, 14);
	private static readonly DateOnly _oct15 = new(2026, 10, 15);
	private static readonly DateOnly _oct16 = new(2026, 10, 16);

	private sealed record Item(string Name, DateTimeOffset Start, DateTimeOffset End);

	private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2026, 10, day, hour, minute, 0, _bst);

	private static IReadOnlyList<CalendarSegment<Item>> Split(IEnumerable<Item>? items, params DateOnly[] dates)
		=> CalendarLayoutEngine.SplitByDay(items, i => i.Start, i => i.End, dates, CalendarTestZones.London);

	/// <summary>An item within one day produces one whole segment.</summary>
	[Fact]
	public void SplitByDay_ItemWithinADay_IsOneSegment()
	{
		var item = new Item("A", At(15, 9), At(15, 10));

		var segments = Split([item], _oct14, _oct15, _oct16);

		segments.Should().ContainSingle();
		segments[0].Should().Be(new CalendarSegment<Item>(item, _oct15, item.Start, item.End, false, false));
		segments[0].IsMultiDay.Should().BeFalse();
		segments[0].Column.Should().Be(0);
		segments[0].ColumnCount.Should().Be(1);
	}

	/// <summary>An item spanning midnight is split at midnight.</summary>
	[Fact]
	public void SplitByDay_ItemSpanningMidnight_IsSplitAtMidnight()
	{
		var item = new Item("Late show", At(14, 22), At(15, 2));

		var segments = Split([item], _oct14, _oct15, _oct16);

		segments.Should().HaveCount(2);
		segments[0].Date.Should().Be(_oct14);
		segments[0].End.Should().Be(At(15, 0));
		segments[0].ContinuesAfter.Should().BeTrue();
		segments[0].ContinuesBefore.Should().BeFalse();
		segments[1].Date.Should().Be(_oct15);
		segments[1].Start.Should().Be(At(15, 0));
		segments[1].ContinuesBefore.Should().BeTrue();
		segments[1].ContinuesAfter.Should().BeFalse();
		segments.Should().OnlyContain(segment => segment.IsMultiDay);
	}

	/// <summary>An item spanning several days covers each whole day in between.</summary>
	[Fact]
	public void SplitByDay_ItemSpanningDays_CoversEachDay()
	{
		var item = new Item("Festival", At(14, 12), At(16, 12));

		var segments = Split([item], _oct14, _oct15, _oct16);

		segments.Select(segment => segment.Date).Should().Equal(_oct14, _oct15, _oct16);
		segments[1].Start.Should().Be(At(15, 0));
		segments[1].End.Should().Be(At(16, 0));
		segments[1].ContinuesBefore.Should().BeTrue();
		segments[1].ContinuesAfter.Should().BeTrue();
	}

	/// <summary>An item ending exactly at midnight does not appear on the next day; one starting at midnight does.</summary>
	[Fact]
	public void SplitByDay_MidnightBoundaries_BelongToTheLaterDay()
	{
		var endsAtMidnight = new Item("Ends", At(14, 23), At(15, 0));
		var startsAtMidnight = new Item("Starts", At(15, 0), At(15, 1));
		var instantAtMidnight = new Item("Instant", At(15, 0), At(15, 0));

		var segments = Split([endsAtMidnight, startsAtMidnight, instantAtMidnight], _oct14, _oct15);

		segments.Where(segment => segment.Item == endsAtMidnight).Select(segment => segment.Date).Should().Equal(_oct14);
		segments.Where(segment => segment.Item == startsAtMidnight).Select(segment => segment.Date).Should().Equal(_oct15);
		segments.Where(segment => segment.Item == instantAtMidnight).Select(segment => segment.Date).Should().Equal(_oct15);
	}

	/// <summary>Items outside the days, or ending at their start, are left out.</summary>
	[Fact]
	public void SplitByDay_ItemsOutsideTheRange_AreLeftOut()
	{
		var before = new Item("Before", At(13, 9), At(13, 10));
		var endsAtStart = new Item("Ends at start", At(13, 22), At(15, 0));
		var after = new Item("After", At(16, 0), At(16, 1));
		var instantAtStart = new Item("Instant at start", At(15, 0), At(15, 0));

		var segments = Split([before, endsAtStart, after, instantAtStart], _oct15);

		segments.Select(segment => segment.Item).Should().Equal(instantAtStart);
	}

	/// <summary>An end before the start is treated as the start.</summary>
	[Fact]
	public void SplitByDay_EndBeforeStart_IsTreatedAsAnInstant()
	{
		var item = new Item("Backwards", At(15, 10), At(15, 8));

		var segment = Split([item], _oct15).Should().ContainSingle().Subject;

		segment.Start.Should().Be(At(15, 10));
		segment.End.Should().Be(At(15, 10));
	}

	/// <summary>Within a day segments are ordered by start, longer first when they start together.</summary>
	[Fact]
	public void SplitByDay_OrdersSegmentsByStartThenLongestFirst()
	{
		var late = new Item("Late", At(15, 18), At(15, 19));
		var shortEarly = new Item("Short", At(15, 9), At(15, 10));
		var longEarly = new Item("Long", At(15, 9), At(15, 12));

		Split([late, shortEarly, longEarly], _oct15).Select(segment => segment.Item).Should().Equal(longEarly, shortEarly, late);
	}

	/// <summary>No items, or no days, give no segments.</summary>
	[Fact]
	public void SplitByDay_NothingToSplit_GivesNothing()
	{
		Split(null, _oct15).Should().BeEmpty();
		Split([new Item("A", At(15, 9), At(15, 10))]).Should().BeEmpty();
	}

	/// <summary>The time zone decides which day an item falls on.</summary>
	[Fact]
	public void SplitByDay_TheTimeZoneDecidesTheDay()
	{
		var item = new Item("Midnight in London", new DateTimeOffset(2026, 10, 14, 23, 30, 0, TimeSpan.Zero), new DateTimeOffset(2026, 10, 14, 23, 45, 0, TimeSpan.Zero));
		DateOnly[] dates = [_oct14, _oct15];

		CalendarLayoutEngine.SplitByDay([item], i => i.Start, i => i.End, dates, TimeZoneInfo.Utc).Single().Date.Should().Be(_oct14);
		CalendarLayoutEngine.SplitByDay([item], i => i.Start, i => i.End, dates, CalendarTestZones.London).Single().Date.Should().Be(_oct15);
	}

	/// <summary>Arguments that cannot be defaulted are required.</summary>
	[Fact]
	public void SplitByDay_RequiresSelectorsDatesAndTimeZone()
	{
		Item[] items = [];
		DateOnly[] dates = [_oct15];

		FluentActions.Invoking(() => CalendarLayoutEngine.SplitByDay(items, null!, i => i.End, dates, TimeZoneInfo.Utc)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => CalendarLayoutEngine.SplitByDay(items, i => i.Start, null!, dates, TimeZoneInfo.Utc)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => CalendarLayoutEngine.SplitByDay(items, i => i.Start, i => i.End, null!, TimeZoneInfo.Utc)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => CalendarLayoutEngine.SplitByDay(items, i => i.Start, i => i.End, dates, null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => CalendarLayoutEngine.PackColumns<Item>(null!, TimeSpan.Zero)).Should().Throw<ArgumentNullException>();
	}

	/// <summary>A lone item fills the column.</summary>
	[Fact]
	public void PackColumns_OneItem_FillsTheColumn()
	{
		var packed = Pack(("A", 9, 0, 10, 0));

		Columns(packed).Should().Equal(("A", 0, 1));
	}

	/// <summary>Two overlapping items sit side by side.</summary>
	[Fact]
	public void PackColumns_TwoOverlapping_SitSideBySide()
	{
		var packed = Pack(("A", 9, 0, 10, 0), ("B", 9, 30, 10, 30));

		Columns(packed).Should().Equal(("A", 0, 2), ("B", 1, 2));
	}

	/// <summary>Three mutually overlapping items take three columns.</summary>
	[Fact]
	public void PackColumns_ThreeOverlapping_TakeThreeColumns()
	{
		var packed = Pack(("A", 9, 0, 12, 0), ("B", 9, 30, 11, 0), ("C", 10, 0, 10, 30));

		Columns(packed).Should().Equal(("A", 0, 3), ("B", 1, 3), ("C", 2, 3));
	}

	/// <summary>In a chain of overlaps a column freed by an earlier item is reused, and the whole chain shares one column count.</summary>
	[Fact]
	public void PackColumns_ChainedOverlaps_ReuseFreedColumns()
	{
		var packed = Pack(("A", 9, 0, 10, 0), ("B", 9, 30, 10, 30), ("C", 10, 0, 11, 0), ("D", 10, 45, 11, 30));

		Columns(packed).Should().Equal(("A", 0, 2), ("B", 1, 2), ("C", 0, 2), ("D", 1, 2));
	}

	/// <summary>Items that only touch, and separate groups, each get the full width.</summary>
	[Fact]
	public void PackColumns_TouchingAndSeparateItems_AreNotNarrowed()
	{
		var packed = Pack(("A", 9, 0, 10, 0), ("B", 10, 0, 11, 0), ("C", 13, 0, 14, 0), ("D", 13, 30, 14, 30));

		Columns(packed).Should().Equal(("A", 0, 1), ("B", 0, 1), ("C", 0, 2), ("D", 1, 2));
	}

	/// <summary>Short items are treated as lasting the minimum duration, so they do not draw over one another.</summary>
	[Fact]
	public void PackColumns_ShortItems_UseTheMinimumDuration()
	{
		var instants = Pack(TimeSpan.FromMinutes(30), ("A", 10, 0, 10, 0), ("B", 10, 15, 10, 20));
		Columns(instants).Should().Equal(("A", 0, 2), ("B", 1, 2));

		var noMinimum = Pack(TimeSpan.FromMinutes(-5), ("A", 10, 0, 10, 0), ("B", 10, 15, 10, 20));
		Columns(noMinimum).Should().Equal(("A", 0, 1), ("B", 0, 1));
	}

	/// <summary>Nothing to pack gives nothing.</summary>
	[Fact]
	public void PackColumns_Empty_GivesNothing()
	{
		CalendarLayoutEngine.PackColumns(Array.Empty<CalendarSegment<Item>>(), TimeSpan.Zero).Should().BeEmpty();
	}

	/// <summary>With no more at once than the limit allows, or with no limit, everything is drawn as it is packed.</summary>
	[Theory]
	[InlineData(3)]
	[InlineData(0)]
	[InlineData(-1)]
	public void FoldOverlaps_WithinTheLimit_FoldsNothing(int limit)
	{
		var layout = Fold(limit, ("A", 9, 0, 12, 0), ("B", 9, 30, 11, 0), ("C", 10, 0, 10, 30));

		Columns(layout.Segments).Should().Equal(("A", 0, 3), ("B", 1, 3), ("C", 2, 3));
		layout.Overlaps.Should().BeEmpty();
	}

	/// <summary>Everything under way at once past the limit is one block, the width of the day, from the first start to the last end.</summary>
	[Fact]
	public void FoldOverlaps_ManyAtOnce_AreOneBlock()
	{
		var layout = Fold(2, ("A", 2, 0, 3, 35), ("B", 2, 0, 2, 50), ("C", 2, 0, 2, 45), ("D", 2, 0, 2, 40), ("E", 2, 15, 3, 25), ("F", 2, 30, 3, 30));

		layout.Segments.Should().BeEmpty();
		var block = layout.Overlaps.Should().ContainSingle().Subject;
		Names(block).Should().Be("ABCDEF");
		(block.Date, block.Start, block.End, block.Column, block.ColumnCount).Should().Be((_oct15, At(15, 2), At(15, 3, 35), 0, 1));
		block.MostAtOnce.Should().Be(6);
	}

	/// <summary>An item that overlaps only the end of a crowded time is drawn beside the block, not lost in it.</summary>
	[Fact]
	public void FoldOverlaps_AnItemThatOnlyTouchesTheCrowd_StaysBesideTheBlock()
	{
		var layout = Fold(2, ("Lunchtime", 12, 0, 13, 0), ("News", 12, 0, 12, 30), ("Phone-in", 12, 15, 13, 15), ("Afternoons", 13, 0, 16, 0));

		Columns(layout.Segments).Should().Equal(("Afternoons", 1, 2));
		var block = layout.Overlaps.Should().ContainSingle().Subject;
		Names(block).Should().Be("LunchtimeNewsPhone-in");
		(block.End, block.Column, block.ColumnCount).Should().Be((At(15, 13, 15), 0, 2));
	}

	/// <summary>One long item in a crowd makes a long block, and what starts later in the day is still drawn beside it.</summary>
	[Fact]
	public void FoldOverlaps_ALongItem_DoesNotTakeTheRestOfTheDayWithIt()
	{
		var layout = Fold(2, ("L", 0, 0, 23, 0), ("A", 2, 0, 3, 0), ("B", 2, 30, 3, 30), ("C", 8, 0, 9, 0), ("D", 12, 0, 13, 0));

		Names(layout.Overlaps.Should().ContainSingle().Subject).Should().Be("LAB");
		Columns(layout.Segments).Should().Equal(("C", 1, 2), ("D", 1, 2));
	}

	/// <summary>With a limit of one, items that overlap are never side by side, and those that do not are left alone.</summary>
	[Fact]
	public void FoldOverlaps_ALimitOfOne_FoldsEveryOverlap()
	{
		var layout = Fold(1, ("A", 9, 0, 10, 0), ("B", 9, 30, 10, 30), ("C", 10, 30, 11, 0));

		Names(layout.Overlaps.Should().ContainSingle().Subject).Should().Be("AB");
		Columns(layout.Segments).Should().Equal(("C", 0, 1));
	}

	/// <summary>Items too short to be drawn apart are folded as if they overlapped, and are not said to be under way at once.</summary>
	[Fact]
	public void FoldOverlaps_ShortItems_UseTheMinimumDuration()
	{
		var segments = Pack(("A", 9, 0, 9, 5), ("B", 9, 10, 9, 15), ("C", 9, 20, 9, 20));

		var layout = CalendarLayoutEngine.FoldOverlaps(segments, TimeSpan.FromMinutes(30), 2);

		var block = layout.Overlaps.Should().ContainSingle().Subject;
		Names(block).Should().Be("ABC");
		block.MostAtOnce.Should().Be(1);
	}

	/// <summary>Whatever the day holds, nothing is lost or drawn twice, nothing is drawn over anything else, and the limit is kept.</summary>
	[Fact]
	public void FoldOverlaps_AnyDay_KeepsEveryItemWithinTheLimit()
	{
		var numbers = new Numbers(99);
		for (var day = 0; day < 300; day++)
		{
			var limit = numbers.Pick(1, 5);
			var segments = Enumerable.Range(0, numbers.Pick(1, 40))
				.Select(index => (Name: $"{index}", Start: At(15, 0).AddMinutes(numbers.Pick(0, 1300)), Minutes: numbers.Pick(0, 20) == 0 ? 700 : numbers.Pick(0, 120)))
				.Select(i => new CalendarSegment<Item>(new Item(i.Name, i.Start, i.Start), _oct15, i.Start, i.Start.AddMinutes(i.Minutes), false, false))
				.ToList();

			var layout = CalendarLayoutEngine.FoldOverlaps(segments, TimeSpan.FromMinutes(27), limit);

			layout.Segments.Concat(layout.Overlaps.SelectMany(block => block.Segments)).Select(segment => segment.Item.Name)
				.Should().BeEquivalentTo(segments.Select(segment => segment.Item.Name));
			layout.Overlaps.Should().OnlyContain(block => block.Segments.Count > limit);
			var drawn = layout.Segments.Select(s => (s.Start, s.End, s.Column, s.ColumnCount))
				.Concat(layout.Overlaps.Select(o => (o.Start, o.End, o.Column, o.ColumnCount))).ToList();
			drawn.Should().OnlyContain(d => d.ColumnCount <= limit && d.Column < d.ColumnCount);
			drawn.SelectMany((a, i) => drawn.Skip(i + 1).Where(b => a.Column == b.Column && a.Start < b.End && b.Start < a.End)).Should().BeEmpty();
		}
	}

	/// <summary>An item is one bar across the days it covers, however its times fall within them.</summary>
	[Fact]
	public void ArrangeBars_AnItemOverSeveralDays_IsOneBar()
	{
		var bar = Bars(new Item("A", At(14, 18), At(16, 9))).Should().ContainSingle().Subject;

		(bar.Item.Name, bar.FirstDate, bar.LastDate, bar.DayCount, bar.Row).Should().Be(("A", _oct14, _oct16, 3, 0));
		(bar.ContinuesBefore, bar.ContinuesAfter).Should().Be((false, false));
	}

	/// <summary>An item that carries on past the days shown is cut at them, and says so.</summary>
	[Fact]
	public void ArrangeBars_AnItemPastTheDaysShown_IsCutAtThem()
	{
		var bar = Bars(new Item("A", At(1, 0), At(30, 0))).Should().ContainSingle().Subject;

		(bar.FirstDate, bar.LastDate, bar.ContinuesBefore, bar.ContinuesAfter).Should().Be((_oct14, _oct16, true, true));
	}

	/// <summary>Bars that share a day are in different rows, the longer first, and a row is used again when it is free.</summary>
	[Fact]
	public void ArrangeBars_SharesRowsWhereItCan()
	{
		var bars = Bars(
			new Item("Short", At(14, 9), At(14, 10)),
			new Item("Long", At(14, 12), At(15, 12)),
			new Item("Later", At(15, 9), At(15, 10)),
			new Item("Last", At(16, 9), At(16, 10)));

		bars.Select(bar => (bar.Item.Name, bar.Row)).Should().Equal(("Long", 0), ("Short", 1), ("Later", 1), ("Last", 0));
	}

	/// <summary>Two items that are equal are still two bars.</summary>
	[Fact]
	public void ArrangeBars_EqualItems_AreEachABar()
	{
		var item = new Item("A", At(14, 9), At(15, 10));

		Bars(item, item with { }).Select(bar => (bar.DayCount, bar.Row)).Should().Equal((2, 0), (2, 1));
	}

	/// <summary>Whatever the days hold, every item is one bar and none is drawn over another.</summary>
	[Fact]
	public void ArrangeBars_AnyDays_KeepsEveryItemApart()
	{
		var numbers = new Numbers(7);
		for (var week = 0; week < 200; week++)
		{
			var items = Enumerable.Range(0, numbers.Pick(1, 30))
				.Select(index => (Name: $"{index}", Start: At(12, 0).AddHours(numbers.Pick(0, 168)), Hours: numbers.Pick(1, 100)))
				.Select(i => new Item(i.Name, i.Start, i.Start.AddHours(i.Hours)))
				.ToArray();
			var dates = Enumerable.Range(12, 7).Select(day => new DateOnly(2026, 10, day)).ToArray();

			var bars = CalendarLayoutEngine.ArrangeBars(Split(items, dates));

			bars.Select(bar => bar.Item).Should().BeEquivalentTo(items);
			bars.SelectMany((a, i) => bars.Skip(i + 1).Where(b => a.Row == b.Row && a.FirstDate <= b.LastDate && b.FirstDate <= a.LastDate)).Should().BeEmpty();
		}
	}

	/// <summary>Picks numbers that look random and are the same on every run, for days made up by the tests.</summary>
	private sealed class Numbers(uint seed)
	{
		private uint _state = seed;

		public int Pick(int from, int before)
		{
			_state = unchecked((_state * 1664525) + 1013904223);
			return from + (int)((_state >> 8) % (uint)(before - from));
		}
	}

	private static IReadOnlyList<CalendarBar<Item>> Bars(params Item[] items)
		=> CalendarLayoutEngine.ArrangeBars(Split(items, _oct14, _oct15, _oct16));

	private static string Names(CalendarOverlap<Item> block) => string.Concat(block.Segments.Select(segment => segment.Item.Name));

	private static CalendarDayLayout<Item> Fold(int limit, params (string Name, int StartHour, int StartMinute, int EndHour, int EndMinute)[] items)
		=> CalendarLayoutEngine.FoldOverlaps(Pack(items), TimeSpan.Zero, limit);

	private static IReadOnlyList<CalendarSegment<Item>> Pack(params (string Name, int StartHour, int StartMinute, int EndHour, int EndMinute)[] items)
		=> Pack(TimeSpan.Zero, items);

	private static IReadOnlyList<CalendarSegment<Item>> Pack(TimeSpan minimum, params (string Name, int StartHour, int StartMinute, int EndHour, int EndMinute)[] items)
	{
		// supply the segments in reverse to show the packer does its own ordering
		var segments = items
			.Reverse()
			.Select(i => new Item(i.Name, At(15, i.StartHour, i.StartMinute), At(15, i.EndHour, i.EndMinute)))
			.Select(i => new CalendarSegment<Item>(i, _oct15, i.Start, i.End, false, false));

		return CalendarLayoutEngine.PackColumns(segments, minimum);
	}

	private static IEnumerable<(string, int, int)> Columns(IEnumerable<CalendarSegment<Item>> segments)
		=> segments.Select(segment => (segment.Item.Name, segment.Column, segment.ColumnCount));
}

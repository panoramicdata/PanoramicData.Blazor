using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using PanoramicData.Blazor.Enums;
using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Test.Helpers;
using System.Reflection;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// How <see cref="PDCalendar{TItem}"/> contains failures: a lost script, a late click or an unusable value never ends the
/// Blazor circuit, and a failure in the host's own code goes to its ExceptionHandler, or is thrown when it gives none.
/// </summary>
public partial class PDCalendarTests
{
	private readonly List<Exception> _failures = [];

	/// <summary>Each view with each end of the calendar.</summary>
	public static TheoryData<CalendarView, bool> EndsOfTime { get; } = new()
	{
		{ CalendarView.Month, false },
		{ CalendarView.Month, true },
		{ CalendarView.Week, false },
		{ CalendarView.Week, true },
		{ CalendarView.Agenda, false },
		{ CalendarView.Agenda, true }
	};

	private static IEnumerable<string> Titles(IRenderedComponent<PDCalendar<Show>> calendar)
		=> calendar.FindAll(".pdcal-item-title").Select(title => title.TextContent);

	private static T Broken<T>() => throw new InvalidOperationException("Host failed");

	private IRenderedComponent<PDCalendar<Show>> RenderHandled(
		Action<ComponentParameterCollectionBuilder<PDCalendar<Show>>>? configure = null,
		IEnumerable<Show>? items = null)
		=> RenderWeek(
			parameters =>
			{
				parameters.Add(p => p.ExceptionHandler, _failures.Add);
				configure?.Invoke(parameters);
			},
			items ?? [_morning, _news]);

	private void ShouldHaveFailedOnce()
		=> _failures.Should().ContainSingle().Which.Message.Should().Be("Host failed");

	/// <summary>A script that fails to load or to run costs the scroll position, not the page.</summary>
	/// <param name="failingCall">The script call that fails.</param>
	[Theory]
	[InlineData("import")]
	[InlineData("setProperty")]
	public void AFailingScrollScript_LeavesTheWeekShown(string failingCall)
	{
		Services.AddSingleton<IJSRuntime>(new BrokenScriptRuntime(failingCall));

		var calendar = RenderWeek(p => p.Add(x => x.ScrollToHour, 8));

		calendar.FindAll(".pdcal-week").Should().ContainSingle();
	}

	/// <summary>A failing script is passed to the host that asks for failures.</summary>
	[Fact]
	public void AFailingScrollScript_IsPassedToTheExceptionHandler()
	{
		Services.AddSingleton<IJSRuntime>(new BrokenScriptRuntime("import"));

		RenderHandled(p => p.Add(x => x.ScrollToHour, 8));

		_failures.Should().ContainSingle().Which.Should().BeOfType<JSException>();
	}

	/// <summary>A script that fails to clean up, or takes too long, does not fail the page being left.</summary>
	/// <param name="timesOut">Whether the script takes too long rather than failing.</param>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task AScriptThatCannotCleanUp_IsIgnored(bool timesOut)
	{
		Services.AddSingleton<IJSRuntime>(new BrokenScriptRuntime(timesOut ? "timeout" : "dispose"));
		var calendar = RenderWeek(p => p.Add(x => x.ScrollToHour, 8));

		var act = () => calendar.Instance.DisposeAsync().AsTask();

		await act.Should().NotThrowAsync();
	}

	/// <summary>A click on an hour that arrives after the view has changed still selects the hour that was clicked.</summary>
	/// <param name="view">The view shown by the time the click arrives.</param>
	[Theory]
	[InlineData(CalendarView.Month)]
	[InlineData(CalendarView.Agenda)]
	public async Task ALateHourClick_SelectsTheHourThatWasClicked(CalendarView view)
	{
		var slots = new List<DateTimeOffset>();
		var calendar = RenderWeek(p => p.Add(x => x.OnSlotSelected, slots.Add));
		var click = HourClick(calendar, dayIndex: 3, hour: 9);
		await calendar.InvokeAsync(() => calendar.Instance.SetViewAsync(view));

		await calendar.InvokeAsync(click);

		slots.Should().Equal(At(15, 9));
	}

	/// <summary>An item that is null is left out, and the others are shown.</summary>
	/// <param name="view">The view.</param>
	[Theory]
	[InlineData(CalendarView.Month)]
	[InlineData(CalendarView.Week)]
	[InlineData(CalendarView.Agenda)]
	public void ANullItem_IsLeftOut(CalendarView view)
	{
		var calendar = RenderCalendar(items: [_morning, null!, _news], view: view);

		Titles(calendar).Should().Equal("Morning show", "News");
	}

	/// <summary>The first and last dates there are can be shown, wherever the host is and whichever day its week starts.</summary>
	/// <param name="view">The view.</param>
	/// <param name="last">Whether to show the last date rather than the first.</param>
	[Theory]
	[MemberData(nameof(EndsOfTime))]
	public void ADateAtTheEndOfTime_IsShown(CalendarView view, bool last)
	{
		foreach (var zone in new[] { "Asia/Tokyo", "Europe/London", "America/Los_Angeles" })
		{
			foreach (var firstDay in Enum.GetValues<DayOfWeek>())
			{
				var calendar = RenderCalendar(date: last ? DateOnly.MaxValue : DateOnly.MinValue, view: view, zone: zone, firstDay: firstDay);

				calendar.FindAll($".pdcal-view-{view.ToString().ToLowerInvariant()}").Should().ContainSingle();
				calendar.Instance.CurrentDate.Year.Should().Be(last ? 9998 : 2);
			}
		}
	}

	/// <summary>Moving past the last date there is, by any route, stays where it is.</summary>
	/// <param name="view">The view.</param>
	[Theory]
	[InlineData(CalendarView.Month)]
	[InlineData(CalendarView.Week)]
	[InlineData(CalendarView.Agenda)]
	public async Task MovingPastTheEndOfTime_StaysPut(CalendarView view)
	{
		var calendar = RenderCalendar(date: DateOnly.MaxValue, view: view);
		var last = calendar.Instance.CurrentDate;

		await calendar.InvokeAsync(() => calendar.Instance.NavigateAsync(1));
		await calendar.InvokeAsync(() => calendar.Instance.NavigateAsync(int.MaxValue));
		await calendar.InvokeAsync(() => calendar.Instance.GoToDateAsync(DateOnly.MaxValue));
		await calendar.Find($".pdcal-{view.ToString().ToLowerInvariant()}").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });

		calendar.Instance.CurrentDate.Should().Be(last);
	}

	/// <summary>A jump longer than there are days goes to the first date.</summary>
	[Fact]
	public async Task AJumpPastTheStartOfTime_GoesToTheFirstDate()
	{
		var calendar = RenderWeek();

		await calendar.InvokeAsync(() => calendar.Instance.NavigateAsync(int.MinValue));

		calendar.Instance.CurrentDate.Year.Should().Be(2);
	}

	/// <summary>Settings that are null, as an unset one from the host is, fall back to the defaults.</summary>
	[Fact]
	public void SettingsThatAreNull_FallBackToTheDefaults()
	{
		var calendar = RenderWeek();

		calendar.Render(p => p
			.Add(x => x.TimeZone, null!)
			.Add(x => x.Clock, null!)
			.Add(x => x.WeekendDays, null!)
			.Add(x => x.AvailableViews, null!));

		calendar.FindAll(".pdcal-week-header .pdcal-weekend").Should().HaveCount(2);
		calendar.FindAll(".pdcal-view-button").Should().HaveCount(3);
	}

	/// <summary>A time format .NET cannot use alone, or at all, still gives a time.</summary>
	/// <param name="format">The format.</param>
	/// <param name="expected">The time shown for nine to ten in the morning.</param>
	[Theory]
	[InlineData("H", "9 to 10")]
	[InlineData("%", "09:00 to 10:00")]
	[InlineData("", "09:00 to 10:00")]
	[InlineData(null, "09:00 to 10:00")]
	public void ATimeFormatThatCannotBeUsed_StillGivesATime(string? format, string expected)
	{
		var calendar = RenderWeek(p => p.Add(x => x.TimeFormat, format!), [_morning]);

		calendar.Find(".pdcal-item-time").TextContent.Should().Be(expected);
	}

	/// <summary>A height that is not a usable number still draws the items.</summary>
	/// <param name="slotHeight">The height of an hour.</param>
	/// <param name="minItemHeight">The least height of an item.</param>
	[Theory]
	[InlineData(1e-12, 22)]
	[InlineData(double.NaN, 22)]
	[InlineData(double.PositiveInfinity, 22)]
	[InlineData(-5, 22)]
	[InlineData(48, double.NaN)]
	[InlineData(48, double.PositiveInfinity)]
	public void AHeightThatCannotBeUsed_StillDrawsTheItems(double slotHeight, double minItemHeight)
	{
		var calendar = RenderWeek(p => p.Add(x => x.SlotHeight, slotHeight).Add(x => x.MinItemHeight, minItemHeight), [_morning]);

		var style = calendar.Find(".pdcal-item").GetAttribute("style");
		style.Should().NotContain("NaN").And.NotContain("∞").And.NotContain(":-");
	}

	/// <summary>An agenda longer than anyone can read is cut short rather than drawn or refused.</summary>
	/// <param name="agendaDays">The days asked for.</param>
	[Theory]
	[InlineData(3_000_000)]
	[InlineData(int.MaxValue)]
	public void AnEndlessAgenda_IsCutShort(int agendaDays)
	{
		var calendar = RenderCalendar(p => p.Add(x => x.AgendaDays, agendaDays), view: CalendarView.Agenda);

		var (from, to) = calendar.Instance.VisibleRange;
		(to - from).TotalDays.Should().BeInRange(3650, 3661);
		Titles(calendar).Should().Contain("Morning show");
	}

	/// <summary>A selector that fails is passed to the host once, however often the calendar is drawn, and the items are still shown.</summary>
	/// <param name="selector">The selector that fails.</param>
	[Theory]
	[InlineData(nameof(PDCalendar<Show>.TitleSelector))]
	[InlineData(nameof(PDCalendar<Show>.TooltipSelector))]
	[InlineData(nameof(PDCalendar<Show>.CssClassSelector))]
	[InlineData(nameof(PDCalendar<Show>.IsDisabledSelector))]
	[InlineData(nameof(PDCalendar<Show>.KeySelector))]
	[InlineData(nameof(PDCalendar<Show>.DayCssClassSelector))]
	public void AFailingSelector_IsPassedOnOnce(string selector)
	{
		var calendar = RenderHandled(p => p.Add(x => x.SelectedItem, _morning));

		calendar.Render(p => BreakSelector(p, selector));
		calendar.Render();
		calendar.Render();

		calendar.FindAll(".pdcal-item").Should().HaveCount(2);
		ShouldHaveFailedOnce();
	}

	/// <summary>The same failure in another period is passed on again, as the host may show each period's failures.</summary>
	[Fact]
	public async Task AFailureInAnotherPeriod_IsPassedOnAgain()
	{
		var calendar = RenderHandled(p => p.Add(x => x.DayCssClassSelector, _ => Broken<string>()));
		ShouldHaveFailedOnce();

		await calendar.InvokeAsync(() => calendar.Instance.NavigateAsync(1));
		calendar.Render();

		_failures.Should().HaveCount(2);
	}

	/// <summary>A host that draws the calendar again whenever it is told of a failure is told once, not for ever.</summary>
	[Fact]
	public void AHostThatDrawsAgainWhenTold_IsToldOnce()
	{
		IRenderedComponent<PDCalendar<Show>>? calendar = null;
		calendar = RenderWeek(p => p.Add(x => x.ExceptionHandler, failure =>
		{
			_failures.Add(failure);
			calendar!.Render();
		}));

		calendar.Render(p => p.Add(x => x.TooltipSelector, _ => Broken<string>()));

		ShouldHaveFailedOnce();
	}

	/// <summary>A template that works again, once its data has arrived for one, is used again.</summary>
	[Fact]
	public void ATemplateThatWorksAgain_IsUsedAgain()
	{
		var isReady = false;
		var calendar = RenderHandled(p => p.Add(x => x.ItemTemplate, show => builder => builder.AddContent(0, isReady ? $"* {show.Title}" : Broken<string>())));
		calendar.FindAll(".pdcal-item-title").Should().HaveCount(2);

		isReady = true;
		calendar.Render();

		calendar.FindAll(".pdcal-item").Select(item => item.TextContent.Trim()).Should().Equal("* Morning show", "* News");
	}

	/// <summary>An item whose time cannot be read is left out, and the others are shown.</summary>
	/// <param name="start">Whether the start fails rather than the end.</param>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void AnItemWhoseTimeFails_IsLeftOut(bool start)
	{
		var calendar = RenderHandled();

		calendar.Render(p => _ = start
			? p.Add(x => x.StartSelector, s => s.Id == 2 ? Broken<DateTimeOffset>() : s.Start)
			: p.Add(x => x.EndSelector, s => s.Id == 2 ? Broken<DateTimeOffset>() : s.End));

		Titles(calendar).Should().Equal("Morning show");
		ShouldHaveFailedOnce();
	}

	/// <summary>An item whose time fails once it is laid out, as one changed since can, is still shown when the minute passes.</summary>
	[Fact]
	public void AnItemWhoseTimeFailsLater_IsStillShown()
	{
		var hasChanged = false;
		var calendar = RenderHandled(items: [_morning, _lateShow]);
		calendar.Render(p => p.Add(x => x.StartSelector, s => hasChanged ? Broken<DateTimeOffset>() : s.Start));

		hasChanged = true;
		_clock.Timers.Last().Fire();

		calendar.WaitForAssertion(ShouldHaveFailedOnce);
		calendar.FindAll(".pdcal-item").Select(item => item.GetAttribute("title")).Should()
			.Equal("Late show, From 22:00", "Late show, Until 02:00", "Morning show, 09:00 to 10:00");
	}

	/// <summary>Items that cannot be read, such as a list changed as it is drawn, leave an empty calendar.</summary>
	[Fact]
	public void ItemsThatCannotBeRead_LeaveTheCalendarShown()
	{
		var calendar = RenderHandled(items: Enumerable.Range(0, 1).Select(_ => Broken<Show>()));

		calendar.FindAll(".pdcal-week").Should().ContainSingle();
		calendar.FindAll(".pdcal-item").Should().BeEmpty();
		ShouldHaveFailedOnce();
	}

	/// <summary>An item whose template fails is shown as it would be with no template, beside the others.</summary>
	[Fact]
	public void AnItemWhoseTemplateFails_IsShownWithoutIt()
	{
		var calendar = RenderHandled(p => p.Add(x => x.ItemTemplate, FailForNews));
		calendar.Render();

		calendar.FindAll(".pdcal-item").Select(item => item.TextContent.Trim()).Should().HaveCount(2)
			.And.Contain("* Morning show")
			.And.Contain(text => text.Contains("News") && text.Contains("09:30 to 10:30"));
		ShouldHaveFailedOnce();
	}

	/// <summary>A failure loading what a new period shows is passed on, whether a button or a parameter moved the calendar.</summary>
	/// <param name="byParameter">Whether the host moves the calendar.</param>
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task AFailureLoadingAPeriod_IsPassedToTheExceptionHandler(bool byParameter)
	{
		var calendar = RenderHandled();
		calendar.Render(p => p.Add(x => x.OnVisibleRangeChanged, () => Broken<bool>()));

		if (byParameter)
		{
			calendar.Render(p => p.Add(x => x.Date, _oct15.AddDays(7)));
		}
		else
		{
			await calendar.Find(".pdcal-next").ClickAsync(new MouseEventArgs());
		}

		calendar.Instance.CurrentDate.Should().Be(_oct15.AddDays(7));
		ShouldHaveFailedOnce();
	}

	/// <summary>A failure in what the host does with a click is passed on.</summary>
	[Fact]
	public async Task AFailureHandlingAClick_IsPassedToTheExceptionHandler()
	{
		var calendar = RenderHandled(p => p.Add(x => x.OnItemSelected, () => Broken<bool>()));

		await calendar.Find(".pdcal-item").ClickAsync(new MouseEventArgs());

		ShouldHaveFailedOnce();
	}

	/// <summary>With no ExceptionHandler the host's own failures are thrown, as they always were.</summary>
	[Fact]
	public async Task WithoutAnExceptionHandler_HostFailuresAreThrownAsBefore()
	{
		var tooltip = () => RenderWeek(p => p.Add(x => x.TooltipSelector, _ => Broken<string>()));
		tooltip.Should().Throw<InvalidOperationException>().WithMessage("Host failed");

		var template = () => RenderWeek(p => p.Add(x => x.ItemTemplate, FailForNews));
		template.Should().Throw<InvalidOperationException>().WithMessage("Host failed");

		var calendar = RenderWeek(p => p.Add(x => x.OnItemSelected, () => Broken<bool>()));
		var click = () => calendar.Find(".pdcal-item").ClickAsync(new MouseEventArgs());
		await click.Should().ThrowAsync<InvalidOperationException>().WithMessage("Host failed");
	}

	private static RenderFragment FailForNews(Show show)
		=> builder => builder.AddContent(0, show.Id == 2 ? Broken<string>() : $"* {show.Title}");

	private static void BreakSelector(ComponentParameterCollectionBuilder<PDCalendar<Show>> parameters, string selector)
	{
		_ = selector switch
		{
			nameof(PDCalendar<Show>.TitleSelector) => parameters.Add(p => p.TitleSelector, _ => Broken<string>()),
			nameof(PDCalendar<Show>.TooltipSelector) => parameters.Add(p => p.TooltipSelector, _ => Broken<string>()),
			nameof(PDCalendar<Show>.CssClassSelector) => parameters.Add(p => p.CssClassSelector, _ => Broken<string>()),
			nameof(PDCalendar<Show>.IsDisabledSelector) => parameters.Add(p => p.IsDisabledSelector, _ => Broken<bool>()),
			nameof(PDCalendar<Show>.KeySelector) => parameters.Add(p => p.KeySelector, _ => Broken<object>()),
			_ => parameters.Add(p => p.DayCssClassSelector, _ => Broken<string>())
		};
	}

	/// <summary>Gets the click on an hour as the browser holds it, so that it can arrive after the view has changed.</summary>
	private static Func<Task> HourClick(IRenderedComponent<PDCalendar<Show>> calendar, int dayIndex, int hour)
	{
		var method = typeof(PDCalendar<Show>).GetMethod("OnSlotClickAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
		return () => (Task)method.Invoke(calendar.Instance, BindingFlags.DoNotWrapExceptions, null, [_oct15.AddDays(dayIndex - 3), new CalendarHourSlot(At(12 + dayIndex, hour), At(12 + dayIndex, hour + 1), At(12 + dayIndex, hour), 0), hour], null)!;
	}

	/// <summary>A runtime on which one script call fails, as one does when a deployment removes the script.</summary>
	/// <param name="failingCall">The call that fails.</param>
	private sealed class BrokenScriptRuntime(string failingCall) : FakeJsRuntime
	{
		public override object? Resolve(string identifier, object?[] args)
		{
			ArgumentNullException.ThrowIfNull(args);
			return failingCall == identifier ? throw new JSException("Script failed") : new BrokenScriptModule(failingCall);
		}
	}

	/// <summary>A module on which one call, or being disposed, fails.</summary>
	/// <param name="failingCall">The call that fails.</param>
	private sealed class BrokenScriptModule(string failingCall) : FakeJsObject
	{
		public override object? Resolve(string identifier, object?[] args)
		{
			ArgumentNullException.ThrowIfNull(args);
			return failingCall == identifier ? throw new JSException("Script failed") : null;
		}

		public override ValueTask DisposeAsync() => failingCall switch
		{
			"dispose" => throw new JSException("Script failed"),
			"timeout" => throw new TaskCanceledException(),
			_ => ValueTask.CompletedTask
		};
	}
}

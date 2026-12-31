using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for the look of the calendar that is not a matter of CSS alone: the space between items, and what is shown while loading.
/// </summary>
public partial class PDCalendarTests
{
	/// <summary>Verifies that the space is taken from each side of an item and from below it, and that none is taken unless it is asked for.</summary>
	[Theory]
	[InlineData(0, "top:432px;height:48px;left:0%;width:50%", "top:456px;height:48px;left:50%;width:50%")]
	[InlineData(-3, "top:432px;height:48px;left:0%;width:50%", "top:456px;height:48px;left:50%;width:50%")]
	[InlineData(double.NaN, "top:432px;height:48px;left:0%;width:50%", "top:456px;height:48px;left:50%;width:50%")]
	[InlineData(5, "top:432px;height:43px;left:calc(0% + 2.5px);width:calc(50% - 5px)", "top:456px;height:43px;left:calc(50% + 2.5px);width:calc(50% - 5px)")]
	public void ItemGap_IsLeftAroundItems(double gap, string first, string second)
	{
		var calendar = RenderWeek(p => p.Add(x => x.ItemGap, gap), [_morning, _news]);

		calendar.FindAll(".pdcal-week-items .pdcal-item").Select(item => item.GetAttribute("style")).Should().Equal(first, second);
	}

	/// <summary>Verifies that the space is not taken from the least height of an item, which its name needs.</summary>
	[Theory]
	[InlineData(6, 25)]
	[InlineData(500, 60)]
	public void ItemGap_LeavesAnItemItsLeastHeight(double gap, int minutes)
	{
		Show brief = new(10, "Brief", At(15, 9), At(15, 9).AddMinutes(minutes));

		var calendar = RenderWeek(p => p.Add(x => x.ItemGap, gap), [brief]);

		calendar.Find(".pdcal-week-items .pdcal-item").GetAttribute("style").Should().StartWith("top:432px;height:22px;");
	}

	/// <summary>Verifies that the spinner is the host's icon, or the usual one.</summary>
	[Theory]
	[InlineData(null, "fas fa-4x fa-spin fa-circle-notch")]
	[InlineData("fas fa-cog fa-spin", "fas fa-cog fa-spin")]
	public void Loading_ShowsTheIcon(string? icon, string expected)
	{
		var options = icon is null ? null : new PDCalendarOptions { LoadingIconCssClass = icon };

		var calendar = RenderCalendar(p => p.Add(x => x.IsLoading, true).Add(x => x.Options, options));

		calendar.Find(".overlay-content i").ClassName.Should().Be(expected);
	}

	/// <summary>Verifies that the host's own content is shown in place of the spinner, and only while loading.</summary>
	[Fact]
	public void LoadingTemplate_ReplacesTheSpinner()
	{
		var calendar = RenderCalendar(p => p.Add(x => x.IsLoading, true).Add(x => x.LoadingTemplate, Say("Fetching runs")));

		Clean(calendar.Find(".overlay-content")).Should().Be("Fetching runs");
		calendar.FindAll(".overlay-content i").Should().BeEmpty();

		calendar.Render(p => p.Add(x => x.IsLoading, false));
		calendar.Markup.Should().NotContain("Fetching runs");
	}

	/// <summary>Verifies that the spinner is shown when the host's own content fails.</summary>
	[Fact]
	public void LoadingTemplate_ThatFails_LeavesTheSpinner()
	{
		var calendar = RenderHandled(p => p.Add(x => x.IsLoading, true).Add(x => x.LoadingTemplate, _ => Broken<bool>()));

		calendar.FindAll(".overlay-content i.fa-circle-notch").Should().ContainSingle();
		ShouldHaveFailedOnce();
	}
}

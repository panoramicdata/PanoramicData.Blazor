using AwesomeAssertions;
using Bunit;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>Checks the optional read-only range playhead.</summary>
public sealed class PDRangePlayheadTests : BunitContext
{
	/// <summary>Configures in-memory component rendering.</summary>
	public PDRangePlayheadTests() => JSInterop.Mode = JSRuntimeMode.Loose;
	/// <summary>Places the playhead at the same track coordinates as the handles' centres.</summary>
	[Theory]
	[InlineData(50, "6")]
	[InlineData(75, "56")]
	[InlineData(100, "106")]
	public void PlayheadUsesTheFullTrackDomain(double value, string expected)
	{
		var cut = Render<PDRange>(p => p.Add(x => x.Range, new NumericRange(60, 90)).Add(x => x.Min, 50).Add(x => x.Max, 100).Add(x => x.Width, 112).Add(x => x.Playhead, value));
		cut.Find("line.playhead").GetAttribute("x1").Should().Be(expected);
		cut.Find("line.playhead").GetAttribute("x2").Should().Be(expected);
	}
	/// <summary>Preserves the default rendering and hides values outside the domain.</summary>
	[Theory]
	[InlineData(null)]
	[InlineData(double.NaN)]
	[InlineData(double.PositiveInfinity)]
	[InlineData(-1.0)]
	[InlineData(101.0)]
	public void MissingOrInvalidPlayheadsAreHidden(double? value)
	{
		var cut = Render<PDRange>(p => p.Add(x => x.Range, new NumericRange(20, 80)).Add(x => x.Playhead, value));
		cut.FindAll("line.playhead").Should().BeEmpty();
	}
	/// <summary>Playhead updates never change the selected range or raise selection events.</summary>
	[Fact]
	public void UpdatingPlayheadDoesNotChangeSelection()
	{
		var changes = 0;
		var selection = new NumericRange(20, 80);
		var cut = Render<PDRange>(p => p.Add(x => x.Range, selection).Add(x => x.Playhead, 30).Add(x => x.RangeChanged, _ => changes++));
		cut.Render(p => p.Add(x => x.Playhead, 70).Add(x => x.IsEnabled, false));
		cut.FindAll("line.playhead").Should().ContainSingle();
		selection.Start.Should().Be(20);
		selection.End.Should().Be(80);
		changes.Should().Be(0);
	}
}

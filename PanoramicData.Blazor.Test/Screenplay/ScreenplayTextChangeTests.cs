using AwesomeAssertions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Screenplay;

/// <summary>Tests for <see cref="ScreenplayTextChange"/> and <see cref="ScreenplayApplyResult"/>.</summary>
public class ScreenplayTextChangeTests
{
	/// <summary>A change replaces its span with its text.</summary>
	[Theory]
	[InlineData(0, 0, "A ", "A cat")]
	[InlineData(2, 3, "dog", "a dog")]
	[InlineData(5, 0, "s", "a cats")]
	public void Apply_ReplacesSpan(int start, int length, string text, string expected)
		=> new ScreenplayTextChange(start, length, text).Apply(start == 0 && length == 0 ? "cat" : "a cat").Should().Be(expected);

	/// <summary>A change beyond the text is refused.</summary>
	[Theory]
	[InlineData(-1, 0)]
	[InlineData(0, -1)]
	[InlineData(4, 0)]
	[InlineData(2, 2)]
	public void Apply_RefusesOutOfRange(int start, int length)
		=> FluentActions.Invoking(() => new ScreenplayTextChange(start, length, "x").Apply("cat")).Should().Throw<ArgumentOutOfRangeException>();

	/// <summary>A conflict carries the host's text and version; an applied save only its version.</summary>
	[Fact]
	public void ApplyResult_ConflictCarriesCurrent()
	{
		var applied = ScreenplayApplyResult.Applied(4);
		applied.IsConflict.Should().BeFalse();
		applied.Version.Should().Be(4);

		var conflict = ScreenplayApplyResult.Conflict(new ScreenplaySnapshot("Now.", 7));
		conflict.IsConflict.Should().BeTrue();
		conflict.Version.Should().Be(7);
		conflict.Current!.Text.Should().Be("Now.");
	}
}
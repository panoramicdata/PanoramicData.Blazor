namespace PanoramicData.Blazor.Models;

/// <summary>
/// One entry of a script's abbreviation list: letters that Tab completes into a stage direction. It serialises to the
/// same JSON as PanoramicData.Screenplay's DirectionAbbreviation.
/// </summary>
public sealed record ScreenplayAbbreviation
{
	/// <summary>Gets the letters typed, such as <c>x</c> or <c>si</c>.</summary>
	public required string Abbreviation { get; init; }

	/// <summary>Gets the direction's name, shown as a hint, such as <c>Exit</c>.</summary>
	public required string Name { get; init; }

	/// <summary>Gets the wording in the Modern convention.</summary>
	public required ScreenplayWording Modern { get; init; }

	/// <summary>Gets the wording in the Classic convention.</summary>
	public required ScreenplayWording Classic { get; init; }

	/// <summary>Gets whether the direction takes characters, and so asks who.</summary>
	public bool AsksWho { get; init; }

	/// <summary>Gets who is offered first when the direction asks who: the most recent speaker, or those off stage.</summary>
	public ScreenplayWhoOrder WhoFirst { get; init; }
}
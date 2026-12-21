namespace PanoramicData.Blazor.Models;

/// <summary>A point in a script's history.</summary>
/// <param name="Version">The version the script was at.</param>
/// <param name="At">When.</param>
public sealed record ScreenplayHistoryEntry(long Version, DateTimeOffset At)
{
	/// <summary>Gets who made the change, if known.</summary>
	public string? Author { get; init; }

	/// <summary>Gets the milestone's name, such as <c>Draft 2</c>, when the point is a named milestone.</summary>
	public string? Milestone { get; init; }
}
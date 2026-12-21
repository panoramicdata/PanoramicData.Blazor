namespace PanoramicData.Blazor.Models;

/// <summary>A character in a script's cast.</summary>
/// <param name="Name">The name, written in capitals in cues, such as <c>CINDERELLA</c>.</param>
public sealed record ScreenplayCharacter(string Name)
{
	/// <summary>Gets a short name that picks the character too, such as <c>CINDERS</c>.</summary>
	public string? ShortName { get; init; }

	/// <summary>Gets the character's colour, as a CSS colour, such as <c>#c2185b</c>.</summary>
	public string? Colour { get; init; }

	/// <summary>Gets a short description of the character.</summary>
	public string? Description { get; init; }
}
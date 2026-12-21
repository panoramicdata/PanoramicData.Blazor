namespace PanoramicData.Blazor.Models;

/// <summary>A script as the host has it: its Fountain text, its version, and who holds the pen.</summary>
/// <param name="Text">The Fountain text, with lines ending in a line feed alone, as the editor counts the positions of changes in it.</param>
/// <param name="Version">The version the text is at; changes are applied against it.</param>
public sealed record ScreenplaySnapshot(string Text, long Version)
{
	/// <summary>
	/// Gets the name of the person who holds the pen when it is someone else, such as a collaborator writing now; null when
	/// this user holds it. While someone else holds it, the editor is read-only and offers Take over.
	/// </summary>
	public string? PenHolder { get; init; }
}
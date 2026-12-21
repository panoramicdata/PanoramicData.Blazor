namespace PanoramicData.Blazor.Screenplay;

/// <summary>A character in PDScreenplayStudio's cast panel, with what the text says of them.</summary>
/// <param name="Name">The name, in capitals.</param>
/// <param name="Character">The host's record of the character, if it has one.</param>
/// <param name="Speeches">The speeches they have.</param>
/// <param name="Lines">The lines they speak, not counting parentheticals.</param>
internal sealed record ScreenplayCastLine(string Name, ScreenplayCharacter? Character, int Speeches, int Lines);
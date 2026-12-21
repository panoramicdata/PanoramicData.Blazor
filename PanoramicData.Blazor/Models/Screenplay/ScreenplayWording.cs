namespace PanoramicData.Blazor.Models;

/// <summary>
/// How one convention words a direction. <c>{who}</c> stands for the characters, and <c>{caret}</c> marks where the caret
/// goes; without it, the caret goes after the direction.
/// </summary>
/// <param name="One">The wording for one character, or for a direction that takes none.</param>
/// <param name="Several">The wording for several characters; <paramref name="One"/> when absent.</param>
/// <param name="Everyone">The wording when everyone is meant; <paramref name="Several"/> when absent.</param>
public sealed record ScreenplayWording(string One, string? Several = null, string? Everyone = null);
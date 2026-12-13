namespace PanoramicData.Blazor.Models;

/// <summary>
/// How a <see cref="PDStudio"/> run that returned ended, as its host says through <see cref="PDStudio.RunOutcome"/>: the
/// line the run's messages end on, in place of the studio's own success line.
/// </summary>
/// <param name="Kind">
/// How the run went, which sets the line's level: Success a success line, Warning a warning, Error an error, and Info or
/// Neutral plain information.
/// </param>
/// <param name="Text">The line; null or blank writes none, so the host can write its own.</param>
public record PDStudioRunOutcome(PDStudioTabBadgeKind Kind, string? Text);

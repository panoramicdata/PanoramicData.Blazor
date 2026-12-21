namespace PanoramicData.Blazor.Screenplay;

/// <summary>An act or scene in PDScreenplayStudio's outline.</summary>
/// <param name="Line">Its line, from 1.</param>
/// <param name="Title">Its heading, such as <c>ACT ONE</c> or <c>SCENE 2</c>.</param>
/// <param name="IsAct">Whether it is an act, rather than a scene.</param>
internal sealed record ScreenplayOutlineItem(int Line, string Title, bool IsAct);
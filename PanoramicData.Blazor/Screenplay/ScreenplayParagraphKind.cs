namespace PanoramicData.Blazor.Screenplay;

/// <summary>What a paragraph of a script is, as PDScreenplayStudio reads it for its outline, cast and preview.</summary>
internal enum ScreenplayParagraphKind
{
	Direction,
	Act,
	Scene,
	Speech,
	Lyric,
	Centred,
	Transition,
	Note,
	PageBreak
}
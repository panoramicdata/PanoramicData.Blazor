namespace PanoramicData.Blazor.Models;

/// <summary>
/// A command a host's menu or toolbar runs on the script shown through <see cref="PDScreenplayStudio.ExecuteAsync(ScreenplayCommand, string)"/>. Each
/// writes its Fountain text as one change, so one undo removes it.
/// </summary>
public enum ScreenplayCommand
{
	/// <summary>Starts a new character's cue. With a name, the cue is written and the character added to the cast; without, the writer types the name in the script.</summary>
	NewCharacter,

	/// <summary>Writes the cue of the speaker other than the last one, as Alt+Enter does.</summary>
	SwitchCharacter,

	/// <summary>Writes the next scene's heading, as Ctrl+Enter does.</summary>
	AddScene,

	/// <summary>Writes the next act's heading.</summary>
	AddAct,

	/// <summary>Starts a stage direction or action on a new block.</summary>
	StageDirection,

	/// <summary>Writes an empty parenthetical, with the caret inside it.</summary>
	Parenthetical
}
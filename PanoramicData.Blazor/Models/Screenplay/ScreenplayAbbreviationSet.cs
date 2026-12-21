namespace PanoramicData.Blazor.Models;

/// <summary>A script's direction abbreviations and the convention its directions are worded in.</summary>
/// <param name="Entries">The abbreviations, in order.</param>
/// <param name="Convention">The convention.</param>
public sealed record ScreenplayAbbreviationSet(IReadOnlyList<ScreenplayAbbreviation> Entries, ScreenplayConvention Convention)
{
	/// <summary>Gets the default abbreviations, in the Modern convention: Enter, Exit, Blackout, Lights, Sound, Pause, Crosses, Sits and Stands.</summary>
	public static ScreenplayAbbreviationSet Defaults { get; } = new(DefaultEntries(), ScreenplayConvention.Modern);

	private static ScreenplayAbbreviation[] DefaultEntries()
	{
		var enter = Movement("e", "Enter", new("{who} enters.", "{who} enter.", "They all enter."), new("Enter {who}.", "Enter {who}.", "Enter all.")) with { WhoFirst = ScreenplayWhoOrder.OffStage };
		var exit = Movement("x", "Exit", new("{who} exits.", "{who} exit.", "They all exit."), new("Exit {who}.", "Exeunt {who}.", "Exeunt."));
		var crosses = new ScreenplayWording("{who} crosses {caret}", "{who} cross {caret}", "They all cross {caret}");
		var sits = new ScreenplayWording("{who} sits.", "{who} sit.", "They all sit.");
		var stands = new ScreenplayWording("{who} stands.", "{who} stand.", "They all stand.");
		return
		[
			enter,
			enter with { Abbreviation = "en" },
			exit,
			exit with { Abbreviation = "ex" },
			Plain("b", "Blackout", "Blackout."),
			Plain("l", "Lights", "Lights {caret}"),
			Plain("s", "Sound", "Sound {caret}"),
			Plain("p", "Pause", "Pause."),
			Movement("c", "Crosses", crosses, crosses),
			Movement("si", "Sits", sits, sits),
			Movement("st", "Stands", stands, stands)
		];
	}

	private static ScreenplayAbbreviation Movement(string abbreviation, string name, ScreenplayWording modern, ScreenplayWording classic) =>
		new() { Abbreviation = abbreviation, Name = name, Modern = modern, Classic = classic, AsksWho = true };

	private static ScreenplayAbbreviation Plain(string abbreviation, string name, string wording) =>
		new() { Abbreviation = abbreviation, Name = name, Modern = new(wording), Classic = new(wording) };
}
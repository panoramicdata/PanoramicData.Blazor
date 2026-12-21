namespace PanoramicData.Blazor.Demo.Services;

/// <summary>The PDScreenplayStudio demo's scripts: a short stage play written for the demo, and an empty one.</summary>
internal static class DemoScreenplays
{
	public const string LighthouseKey = "lighthouse";

	public const string BlankKey = "blank";

	public const string BlankText = "Title: Untitled\n\n>ACT ONE<\n\n.SCENE 1\n\n";

	public static IEnumerable<(string Key, string Text, ScreenplayCharacter[] Cast)> All =>
	[
		(LighthouseKey, Lighthouse.ReplaceLineEndings("\n"), LighthouseCast),
		(BlankKey, BlankText, [])
	];

	private static readonly ScreenplayCharacter[] LighthouseCast =
	[
		new("MAGGIE") { Colour = "#2a9d8f", Description = "The lighthouse keeper, sixty" },
		new("TOM") { Colour = "#e76f51", Description = "Her nephew, twenty-two" },
		new("INSPECTOR") { Colour = "#6c757d", Description = "From the harbour board" }
	];

	private const string Lighthouse = """
		Title: The Last Keeper
		Author: A demo for PanoramicData.Blazor

		>ACT ONE<

		.SCENE 1

		The lamp room of a lighthouse. Night. The great lens turns slowly. MAGGIE polishes a brass rail.

		TOM enters, out of breath, carrying a suitcase.

		TOM
		You could have told me there were two hundred steps.

		MAGGIE
		Two hundred and twelve. You'll count them properly by Friday.

		TOM
		(setting the case down)
		I'm only here till Friday.

		MAGGIE
		That's what I said in nineteen seventy-four.

		[[Lights: the lens beam sweeps the audience here.]]

		TOM
		Mum says they're automating it. That you'll have to leave.

		MAGGIE
		Your mum says a lot of things.

		>END OF SCENE<

		.SCENE 2

		Morning. Gulls. The INSPECTOR stands at the door with a clipboard.

		INSPECTOR
		Mrs Pengelly. The board has made its decision.

		MAGGIE
		Then the board can climb the stairs and tell the lamp.

		MAGGIE exits.

		TOM
		She'll come round.

		INSPECTOR
		They never do.

		>END OF ACT ONE<

		>INTERVAL<

		>ACT TWO<

		.SCENE 1

		The lamp room. A storm. MAGGIE and TOM wind the clockwork together.

		~I'll keep the light till the light keeps me,
		~a candle stood on a restless sea.

		TOM
		Is that yours?

		MAGGIE
		My father's. Wind faster.

		>CURTAIN<

		""";
}
namespace PanoramicData.Blazor.Screenplay;

/// <summary>A row of PDScreenplayStudio's abbreviation editor: what it edits of an entry, keeping the rest.</summary>
internal sealed class ScreenplayAbbreviationRow
{
	private ScreenplayAbbreviation? _entry;

	public string Abbreviation { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Modern { get; set; } = string.Empty;

	public string Classic { get; set; } = string.Empty;

	public bool AsksWho { get; set; }

	public static ScreenplayAbbreviationRow From(ScreenplayAbbreviation entry) => new()
	{
		_entry = entry,
		Abbreviation = entry.Abbreviation,
		Name = entry.Name,
		Modern = entry.Modern.One,
		Classic = entry.Classic.One,
		AsksWho = entry.AsksWho
	};

	/// <summary>Why the row cannot be saved, or null when it can.</summary>
	public string? Problem() => this switch
	{
		_ when Abbreviation.Length == 0 || !Abbreviation.All(char.IsLetter) => $"\"{Abbreviation}\": the typed letters must be letters only.",
		_ when string.IsNullOrWhiteSpace(Name) => $"\"{Abbreviation}\" needs a name.",
		_ when string.IsNullOrWhiteSpace(Modern) || string.IsNullOrWhiteSpace(Classic) => $"\"{Abbreviation}\" needs Modern and Classic wording.",
		_ => null
	};

	public ScreenplayAbbreviation ToEntry() => new()
	{
		Abbreviation = Abbreviation.Trim(),
		Name = Name.Trim(),
		Modern = (_entry?.Modern ?? new ScreenplayWording(Modern)) with { One = Modern },
		Classic = (_entry?.Classic ?? new ScreenplayWording(Classic)) with { One = Classic },
		AsksWho = AsksWho,
		WhoFirst = _entry?.WhoFirst ?? ScreenplayWhoOrder.RecentSpeaker
	};
}
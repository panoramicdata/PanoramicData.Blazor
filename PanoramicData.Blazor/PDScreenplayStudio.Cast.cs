using PanoramicData.Blazor.Screenplay;
using System.Text.RegularExpressions;

namespace PanoramicData.Blazor;

public partial class PDScreenplayStudio
{
	private string? _renaming;
	private string _renameTo = string.Empty;
	private string? _merging;
	private string _mergeInto = string.Empty;
	private string _newCharacter = string.Empty;

	private static string? SwatchStyle(ScreenplayCastLine line)
		=> line.Character?.Colour is { } colour && SafeColour().IsMatch(colour) ? $"background-color: {colour}" : null;

	private static string CountText(ScreenplayCastLine line)
		=> line.Speeches == 1 ? "1 speech" : $"{line.Speeches} speeches";

	private void StartRename(string name)
	{
		CancelCastEdit();
		_renaming = name;
		_renameTo = name;
	}

	private void StartMerge(string name)
	{
		CancelCastEdit();
		_merging = name;
		_mergeInto = _cast.First(line => line.Name != name).Name;
	}

	private void CancelCastEdit()
	{
		_renaming = null;
		_merging = null;
	}

	private Task OnRenameKeyAsync(KeyboardEventArgs e) => e.Key switch
	{
		"Enter" => RenameAsync(),
		"Escape" => Task.Run(CancelCastEdit),
		_ => Task.CompletedTask
	};

	private async Task RenameAsync()
	{
		var name = _renaming;
		var newName = ScreenplayText.Key(_renameTo);
		CancelCastEdit();
		if (name is null || newName.Length == 0 || newName == name || IsReadOnly)
		{
			return;
		}

		await CastSource.RenameAsync(CurrentKey, name, newName, CancellationToken.None).ConfigureAwait(true);
		await ReplaceCuesAsync(name, newName).ConfigureAwait(true);
	}

	private async Task MergeAsync()
	{
		var name = _merging;
		var into = _mergeInto;
		CancelCastEdit();
		if (name is null || into.Length == 0 || into == name || IsReadOnly)
		{
			return;
		}

		await CastSource.MergeAsync(CurrentKey, name, into, CancellationToken.None).ConfigureAwait(true);
		await ReplaceCuesAsync(name, into).ConfigureAwait(true);
	}

	private async Task ReplaceCuesAsync(string name, string newName)
	{
		await ChangeTextAsync(ScreenplayReading.RenameCues(_text, name, newName)).ConfigureAwait(true);
		await ReloadCastAsync().ConfigureAwait(true);
	}

	private async Task AddCharacterAsync()
	{
		var name = ScreenplayText.Key(_newCharacter);
		_newCharacter = string.Empty;
		if (name.Length > 0 && !IsReadOnly && _characters.All(character => ScreenplayText.Key(character.Name) != name))
		{
			await CastSource.AddAsync(CurrentKey, new ScreenplayCharacter(name), CancellationToken.None).ConfigureAwait(true);
			await ReloadCastAsync().ConfigureAwait(true);
		}
	}

	/// <summary>Adds a character the writer named by typing a new cue.</summary>
	/// <param name="name">The character's name.</param>
	[JSInvokable]
	public async Task OnCharacterAddedAsync(string name)
	{
		_newCharacter = name ?? string.Empty;
		await AddCharacterAsync().ConfigureAwait(true);
		StateHasChanged();
	}

	private async Task ReloadCastAsync()
	{
		_characters = await CastSource.GetCastAsync(CurrentKey, CancellationToken.None).ConfigureAwait(true);
		Read();
		await CallAsync("setContext", FlowContext()).ConfigureAwait(true);
	}

	[GeneratedRegex("^(#[0-9a-fA-F]{3,8}|[a-zA-Z]{3,20})$", RegexOptions.None, 1000)]
	private static partial Regex SafeColour();
}
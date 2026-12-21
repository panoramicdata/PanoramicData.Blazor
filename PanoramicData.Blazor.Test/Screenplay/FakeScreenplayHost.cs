using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Screenplay;

/// <summary>A host for PDScreenplayStudio's tests that keeps one script in memory and records what it is asked.</summary>
internal sealed class FakeScreenplayHost : IScreenplayDocumentSource, IScreenplayCastSource, IScreenplayHistory, IScreenplayAbbreviations, IScreenplayPreview
{
	private EventHandler<ScreenplayRemoteChangeEventArgs>? _remoteChanged;

	public string Text { get; set; } = string.Empty;

	public long Version { get; set; } = 1;

	public string? PenHolder { get; set; }

	public bool ConflictNext { get; set; }

	public bool FailApply { get; set; }

	// When set, an ApplyAsync waits for it, so a test can send more changes while a save is in flight
	public TaskCompletionSource? Gate { get; set; }

	public List<ScreenplayCharacter> Cast { get; } = [];

	public List<(long BaseVersion, IReadOnlyList<ScreenplayTextChange> Changes)> Applied { get; } = [];

	public List<string> Calls { get; } = [];

	public ScreenplayAbbreviationSet? Saved { get; private set; }

	public IReadOnlyList<string> HouseStyles { get; } = ["Stage", "Screen"];

	public IReadOnlyList<string> GetHouseStyles(string key) => key == "film" ? ["Feature"] : HouseStyles;

	public event EventHandler<ScreenplayRemoteChangeEventArgs>? RemoteChanged
	{
		add => _remoteChanged += value;
		remove => _remoteChanged -= value;
	}

	public bool HasListeners => _remoteChanged is not null;

	public void RaiseRemote(string key, ScreenplaySnapshot snapshot) => _remoteChanged?.Invoke(this, new ScreenplayRemoteChangeEventArgs(key, snapshot));

	public Task<ScreenplaySnapshot> LoadAsync(string key, CancellationToken cancellationToken)
	{
		Calls.Add($"Load {key}");
		return Task.FromResult(new ScreenplaySnapshot(Text, Version) { PenHolder = PenHolder });
	}

	public async Task<ScreenplayApplyResult> ApplyAsync(string key, long baseVersion, IReadOnlyList<ScreenplayTextChange> changes, CancellationToken cancellationToken)
	{
		Applied.Add((baseVersion, changes));
		Calls.Add($"Apply {key}");
		var fail = FailApply;
		if (Gate is { } gate)
		{
			await gate.Task;
		}

		if (fail)
		{
			throw new InvalidOperationException("The store is unavailable.");
		}

		if (ConflictNext || baseVersion != Version)
		{
			ConflictNext = false;
			Text += "\n\nElsewhere.";
			Version++;
			return ScreenplayApplyResult.Conflict(new ScreenplaySnapshot(Text, Version));
		}

		Text = changes.Aggregate(Text, (text, change) => change.Apply(text));
		Version++;
		return ScreenplayApplyResult.Applied(Version);
	}

	public Task<ScreenplaySnapshot> TakeOverAsync(string key, CancellationToken cancellationToken)
	{
		Calls.Add($"TakeOver {key}");
		PenHolder = null;
		return Task.FromResult(new ScreenplaySnapshot(Text, Version));
	}

	public Task<IReadOnlyList<ScreenplayCharacter>> GetCastAsync(string key, CancellationToken cancellationToken)
		=> Task.FromResult<IReadOnlyList<ScreenplayCharacter>>([.. Cast]);

	public Task AddAsync(string key, ScreenplayCharacter character, CancellationToken cancellationToken)
	{
		Calls.Add($"Add {character.Name}");
		Cast.Add(character);
		return Task.CompletedTask;
	}

	public Task RenameAsync(string key, string name, string newName, CancellationToken cancellationToken)
	{
		Calls.Add($"Rename {name} {newName}");
		var index = Cast.FindIndex(character => character.Name == name);
		Cast[index] = Cast[index] with { Name = newName };
		return Task.CompletedTask;
	}

	public Task MergeAsync(string key, string name, string intoName, CancellationToken cancellationToken)
	{
		Calls.Add($"Merge {name} {intoName}");
		Cast.RemoveAll(character => character.Name == name);
		return Task.CompletedTask;
	}

	public Task<IReadOnlyList<ScreenplayHistoryEntry>> GetTimelineAsync(string key, CancellationToken cancellationToken)
		=> Task.FromResult<IReadOnlyList<ScreenplayHistoryEntry>>(
		[
			new ScreenplayHistoryEntry(2, new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero)) { Author = "Sam", Milestone = "Read-through" },
			new ScreenplayHistoryEntry(1, new DateTimeOffset(2026, 12, 19, 10, 0, 0, TimeSpan.Zero)) { Author = "Alex" }
		]);

	public Task<string> GetAtAsync(string key, long version, CancellationToken cancellationToken)
		=> Task.FromResult($"An old version, number {version}.");

	public Task<ScreenplaySnapshot> RestoreAsync(string key, long version, CancellationToken cancellationToken)
	{
		Calls.Add($"Restore {version}");
		Text = $"An old version, number {version}.";
		Version++;
		return Task.FromResult(new ScreenplaySnapshot(Text, Version));
	}

	public Task<ScreenplayAbbreviationSet> GetAsync(string key, CancellationToken cancellationToken)
		=> Task.FromResult(Saved ?? ScreenplayAbbreviationSet.Defaults);

	public Task SaveAsync(string key, ScreenplayAbbreviationSet abbreviations, CancellationToken cancellationToken)
	{
		Saved = abbreviations;
		return Task.CompletedTask;
	}

	public Task<byte[]> RenderPdfAsync(string key, string text, string houseStyle, CancellationToken cancellationToken)
	{
		Calls.Add($"Pdf {houseStyle}");
		return Task.FromResult("%PDF-1.4"u8.ToArray());
	}
}
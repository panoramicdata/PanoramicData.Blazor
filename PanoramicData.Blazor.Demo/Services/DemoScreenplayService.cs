namespace PanoramicData.Blazor.Demo.Services;

/// <summary>
/// Keeps the PDScreenplayStudio demo's scripts, cast, abbreviations and history in memory. It can also pretend another
/// writer holds the pen, and that a change was made elsewhere so the next save conflicts.
/// </summary>
public sealed class DemoScreenplayService : IScreenplayDocumentSource, IScreenplayCastSource, IScreenplayHistory, IScreenplayAbbreviations
{
	private readonly Dictionary<string, Script> _scripts = new(StringComparer.Ordinal);
	private readonly Lock _lock = new();
	private bool _conflictNext;
	private bool _failNext;
	private EventHandler<ScreenplayRemoteChangeEventArgs>? _remoteChanged;

	/// <summary>Initializes the service with the demo's scripts.</summary>
	public DemoScreenplayService()
	{
		foreach (var (key, text, cast) in DemoScreenplays.All)
		{
			var script = new Script { Text = text, Cast = [.. cast] };
			script.History.Add((new ScreenplayHistoryEntry(1, DateTimeOffset.UtcNow.AddDays(-2)) { Author = "Alex", Milestone = "First draft" }, text));
			_scripts[key] = script;
		}
	}

	/// <inheritdoc />
	public event EventHandler<ScreenplayRemoteChangeEventArgs>? RemoteChanged
	{
		add => _remoteChanged += value;
		remove => _remoteChanged -= value;
	}

	/// <inheritdoc />
	public Task<ScreenplaySnapshot> LoadAsync(string key, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			return Task.FromResult(Snapshot(key));
		}
	}

	/// <inheritdoc />
	public Task<ScreenplayApplyResult> ApplyAsync(string key, long baseVersion, IReadOnlyList<ScreenplayTextChange> changes, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(changes);
		lock (_lock)
		{
			if (_failNext)
			{
				_failNext = false;
				throw new IOException("The demo store is unavailable.");
			}

			var script = _scripts[key];
			if (_conflictNext)
			{
				_conflictNext = false;
				Write(script, script.Text + "\n\n[[A note added elsewhere.]]", "Jo");
			}

			if (baseVersion != script.Version || script.PenHolder is not null)
			{
				return Task.FromResult(ScreenplayApplyResult.Conflict(Snapshot(key)));
			}

			Write(script, changes.Aggregate(script.Text, (text, change) => change.Apply(text)), "You");
			return Task.FromResult(ScreenplayApplyResult.Applied(script.Version));
		}
	}

	/// <inheritdoc />
	public Task<ScreenplaySnapshot> TakeOverAsync(string key, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			_scripts[key].PenHolder = null;
			return Task.FromResult(Snapshot(key));
		}
	}

	/// <summary>Pretends another writer takes the pen and adds a line, which the studio shows as it arrives.</summary>
	/// <param name="key">The script's key.</param>
	public void AnotherWriterTypes(string key)
	{
		ScreenplaySnapshot snapshot;
		lock (_lock)
		{
			var script = _scripts[key];
			script.PenHolder = "Sam";
			Write(script, script.Text.TrimEnd() + "\n\nThe kettle whistles. Nobody moves.", "Sam");
			snapshot = Snapshot(key);
		}

		_remoteChanged?.Invoke(this, new ScreenplayRemoteChangeEventArgs(key, snapshot));
	}

	/// <summary>Makes the next save fail, as if the host's storage were unavailable.</summary>
	public void FailOnNextSave()
	{
		lock (_lock)
		{
			_failNext = true;
		}
	}

	/// <summary>Adds an empty script, as a host's File, New does.</summary>
	/// <param name="key">The script's key.</param>
	public void AddScript(string key)
	{
		lock (_lock)
		{
			var text = DemoScreenplays.BlankText;
			var script = new Script { Text = text, Cast = [] };
			script.History.Add((new ScreenplayHistoryEntry(1, DateTimeOffset.UtcNow) { Author = "You" }, text));
			_scripts[key] = script;
		}
	}

	/// <summary>Makes the next save conflict, as if someone had changed the script elsewhere first.</summary>
	public void ConflictOnNextSave()
	{
		lock (_lock)
		{
			_conflictNext = true;
		}
	}

	/// <inheritdoc />
	public Task<IReadOnlyList<ScreenplayCharacter>> GetCastAsync(string key, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			return Task.FromResult<IReadOnlyList<ScreenplayCharacter>>([.. _scripts[key].Cast]);
		}
	}

	/// <inheritdoc />
	public Task AddAsync(string key, ScreenplayCharacter character, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			_scripts[key].Cast.Add(character);
		}

		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public Task RenameAsync(string key, string name, string newName, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			var cast = _scripts[key].Cast;
			var index = cast.FindIndex(character => character.Name == name);
			if (index >= 0)
			{
				cast[index] = cast[index] with { Name = newName };
			}
		}

		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public Task MergeAsync(string key, string name, string intoName, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			_scripts[key].Cast.RemoveAll(character => character.Name == name);
		}

		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public Task<IReadOnlyList<ScreenplayHistoryEntry>> GetTimelineAsync(string key, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			return Task.FromResult<IReadOnlyList<ScreenplayHistoryEntry>>([.. _scripts[key].History.Select(point => point.Entry).Reverse()]);
		}
	}

	/// <inheritdoc />
	public Task<string> GetAtAsync(string key, long version, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			return Task.FromResult(_scripts[key].History.First(point => point.Entry.Version == version).Text);
		}
	}

	/// <inheritdoc />
	public Task<ScreenplaySnapshot> RestoreAsync(string key, long version, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			var script = _scripts[key];
			Write(script, script.History.First(point => point.Entry.Version == version).Text, "You");
			return Task.FromResult(Snapshot(key));
		}
	}

	/// <inheritdoc />
	public Task<ScreenplayAbbreviationSet> GetAsync(string key, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			return Task.FromResult(_scripts[key].Abbreviations);
		}
	}

	/// <inheritdoc />
	public Task SaveAsync(string key, ScreenplayAbbreviationSet abbreviations, CancellationToken cancellationToken)
	{
		lock (_lock)
		{
			_scripts[key].Abbreviations = abbreviations;
		}

		return Task.CompletedTask;
	}

	private ScreenplaySnapshot Snapshot(string key)
	{
		var script = _scripts[key];
		return new ScreenplaySnapshot(script.Text, script.Version) { PenHolder = script.PenHolder };
	}

	// Keeps one history point a minute per writer, as a host might, so typing does not flood the timeline
	private static void Write(Script script, string text, string author)
	{
		script.Text = text;
		script.Version++;
		var now = DateTimeOffset.UtcNow;
		var last = script.History[^1].Entry;
		if (last.Author == author && last.Milestone is null && now - last.At < TimeSpan.FromMinutes(1))
		{
			script.History[^1] = (last with { Version = script.Version }, text);
			return;
		}

		script.History.Add((new ScreenplayHistoryEntry(script.Version, now) { Author = author }, text));
	}

	private sealed class Script
	{
		public string Text { get; set; } = string.Empty;

		public long Version { get; set; } = 1;

		public string? PenHolder { get; set; }

		public List<ScreenplayCharacter> Cast { get; init; } = [];

		public List<(ScreenplayHistoryEntry Entry, string Text)> History { get; } = [];

		public ScreenplayAbbreviationSet Abbreviations { get; set; } = ScreenplayAbbreviationSet.Defaults;
	}
}
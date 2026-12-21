namespace PanoramicData.Blazor.Models;

/// <summary>What the host did with a batch of changes: applied them, giving a new version, or refused them as a conflict.</summary>
public sealed record ScreenplayApplyResult
{
	private ScreenplayApplyResult(long version, ScreenplaySnapshot? current)
	{
		Version = version;
		Current = current;
	}

	/// <summary>Gets the version after the changes, when they were applied.</summary>
	public long Version { get; }

	/// <summary>Gets the script as the host has it now, when the changes were refused because it had moved on.</summary>
	public ScreenplaySnapshot? Current { get; }

	/// <summary>Gets whether the changes were refused because the script had moved on from the version they were based on.</summary>
	public bool IsConflict => Current is not null;

	/// <summary>The changes were applied.</summary>
	/// <param name="version">The new version.</param>
	/// <returns>The result.</returns>
	public static ScreenplayApplyResult Applied(long version) => new(version, null);

	/// <summary>The changes were refused because the script had moved on.</summary>
	/// <param name="current">The script as the host has it now.</param>
	/// <returns>The result.</returns>
	public static ScreenplayApplyResult Conflict(ScreenplaySnapshot current)
	{
		ArgumentNullException.ThrowIfNull(current);
		return new(current.Version, current);
	}
}
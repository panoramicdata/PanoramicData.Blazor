namespace PanoramicData.Blazor.Models;

/// <summary>A script changed elsewhere, such as by the person who holds the pen.</summary>
/// <param name="key">The script's key.</param>
/// <param name="snapshot">The script as it is now.</param>
public sealed class ScreenplayRemoteChangeEventArgs(string key, ScreenplaySnapshot snapshot) : EventArgs
{
	/// <summary>Gets the script's key.</summary>
	public string Key { get; } = key;

	/// <summary>Gets the script as it is now.</summary>
	public ScreenplaySnapshot Snapshot { get; } = snapshot;
}
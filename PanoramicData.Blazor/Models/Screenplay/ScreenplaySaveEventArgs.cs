namespace PanoramicData.Blazor.Models;

/// <summary>A script's save state, as <see cref="PDScreenplayStudio.SaveStateChanged"/> reports it, such as for the host to mark the script's tab unsaved.</summary>
/// <param name="Key">The script's key.</param>
/// <param name="State">What became of the changes.</param>
public sealed record ScreenplaySaveEventArgs(string Key, ScreenplaySaveState State)
{
	/// <summary>Gets what the host threw, when the state is <see cref="ScreenplaySaveState.Failed"/>.</summary>
	public Exception? Error { get; init; }
}
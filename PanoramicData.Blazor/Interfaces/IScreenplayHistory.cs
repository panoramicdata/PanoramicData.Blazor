namespace PanoramicData.Blazor.Interfaces;

/// <summary>A script's history, for <see cref="PDScreenplayStudio"/>'s history pane, which shows only when the host gives one.</summary>
public interface IScreenplayHistory
{
	/// <summary>Gets the points of a script's history, newest first.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The points.</returns>
	Task<IReadOnlyList<ScreenplayHistoryEntry>> GetTimelineAsync(string key, CancellationToken cancellationToken);

	/// <summary>Gets the text of a script at a point.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="version">The point's version.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The Fountain text then.</returns>
	Task<string> GetAtAsync(string key, long version, CancellationToken cancellationToken);

	/// <summary>Restores a script to a point, as a new change: history is never rewritten.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="version">The point's version.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The script after the restore.</returns>
	Task<ScreenplaySnapshot> RestoreAsync(string key, long version, CancellationToken cancellationToken);
}
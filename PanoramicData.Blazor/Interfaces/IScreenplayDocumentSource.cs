namespace PanoramicData.Blazor.Interfaces;

/// <summary>
/// Where <see cref="PDScreenplayStudio"/> reads and writes scripts. The component keeps nothing itself: the host loads each
/// script, applies batches of changes against a version (or refuses them as a conflict), and reports changes made
/// elsewhere.
/// </summary>
public interface IScreenplayDocumentSource
{
	/// <summary>Raised when a script changes elsewhere, such as while someone else holds the pen, or when the pen changes hands.</summary>
	event EventHandler<ScreenplayRemoteChangeEventArgs>? RemoteChanged;

	/// <summary>Loads a script.</summary>
	/// <param name="key">The script's key, as a tab's <see cref="PDStudioDocument.Key"/>.</param>
	/// <param name="cancellationToken">A token that cancels the load.</param>
	/// <returns>The script.</returns>
	Task<ScreenplaySnapshot> LoadAsync(string key, CancellationToken cancellationToken);

	/// <summary>Applies changes, in order, against the version they were made on.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="baseVersion">The version the changes were made on.</param>
	/// <param name="changes">The changes, each against the text the one before left.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The new version, or a conflict with the script as it is now.</returns>
	Task<ScreenplayApplyResult> ApplyAsync(string key, long baseVersion, IReadOnlyList<ScreenplayTextChange> changes, CancellationToken cancellationToken);

	/// <summary>Takes the pen from whoever holds it, so that this user can write.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The script, with this user holding the pen.</returns>
	Task<ScreenplaySnapshot> TakeOverAsync(string key, CancellationToken cancellationToken);
}
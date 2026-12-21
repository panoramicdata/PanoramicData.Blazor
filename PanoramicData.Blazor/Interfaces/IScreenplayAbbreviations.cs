namespace PanoramicData.Blazor.Interfaces;

/// <summary>Where <see cref="PDScreenplayStudio"/> reads and saves a script's direction abbreviations and convention.</summary>
public interface IScreenplayAbbreviations
{
	/// <summary>Gets a script's abbreviations and convention.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The abbreviations, such as <see cref="ScreenplayAbbreviationSet.Defaults"/> for a new script.</returns>
	Task<ScreenplayAbbreviationSet> GetAsync(string key, CancellationToken cancellationToken);

	/// <summary>Saves a script's abbreviations and convention, as edited in the component.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="abbreviations">The abbreviations and convention.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>A task that completes when they are saved.</returns>
	Task SaveAsync(string key, ScreenplayAbbreviationSet abbreviations, CancellationToken cancellationToken);
}
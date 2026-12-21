namespace PanoramicData.Blazor.Interfaces;

/// <summary>Where <see cref="PDScreenplayStudio"/> reads and changes a script's cast.</summary>
public interface IScreenplayCastSource
{
	/// <summary>Gets a script's cast.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The characters.</returns>
	Task<IReadOnlyList<ScreenplayCharacter>> GetCastAsync(string key, CancellationToken cancellationToken);

	/// <summary>Adds a character, such as one first written as a cue.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="character">The character.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>A task that completes when the character is added.</returns>
	Task AddAsync(string key, ScreenplayCharacter character, CancellationToken cancellationToken);

	/// <summary>Renames a character. The component renames the cues in the text itself.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="name">The character's name.</param>
	/// <param name="newName">The new name.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>A task that completes when the character is renamed.</returns>
	Task RenameAsync(string key, string name, string newName, CancellationToken cancellationToken);

	/// <summary>Merges one character into another, such as <c>CINDERS</c> into <c>CINDERELLA</c>. The component rewrites the cues in the text itself.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="name">The character merged away.</param>
	/// <param name="intoName">The character kept.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>A task that completes when the characters are merged.</returns>
	Task MergeAsync(string key, string name, string intoName, CancellationToken cancellationToken);
}
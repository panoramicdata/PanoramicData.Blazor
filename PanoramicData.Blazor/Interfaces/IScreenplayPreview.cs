namespace PanoramicData.Blazor.Interfaces;

/// <summary>
/// Prints a script as a PDF in a house style, for <see cref="PDScreenplayStudio"/>'s preview pane, such as through
/// PanoramicData.Render. Without one, the pane shows the component's own formatted preview.
/// </summary>
public interface IScreenplayPreview
{
	/// <summary>Gets the house styles offered, such as <c>BbcStageUk</c>; the first is the default.</summary>
	IReadOnlyList<string> HouseStyles { get; }

	/// <summary>
	/// Gets the house styles offered for one script, such as the layouts that fit its type: a stage play, a teleplay or a
	/// feature screenplay. The component asks again whenever another script is shown. By default every script is offered
	/// <see cref="HouseStyles"/>.
	/// </summary>
	/// <param name="key">The script's key.</param>
	/// <returns>The house styles; the first is the default.</returns>
	IReadOnlyList<string> GetHouseStyles(string key) => HouseStyles;

	/// <summary>Prints a script.</summary>
	/// <param name="key">The script's key.</param>
	/// <param name="text">The Fountain text.</param>
	/// <param name="houseStyle">The house style.</param>
	/// <param name="cancellationToken">A token that cancels the call.</param>
	/// <returns>The PDF's bytes.</returns>
	Task<byte[]> RenderPdfAsync(string key, string text, string houseStyle, CancellationToken cancellationToken);
}
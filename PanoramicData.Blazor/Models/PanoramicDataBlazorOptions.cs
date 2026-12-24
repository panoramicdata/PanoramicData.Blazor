namespace PanoramicData.Blazor.Models;

/// <summary>
/// App-wide options for the PanoramicData.Blazor components, set through
/// <see cref="Extensions.ServiceExtensions.AddPanoramicDataBlazor(IServiceCollection, Action{PanoramicDataBlazorOptions})"/>.
/// </summary>
public class PanoramicDataBlazorOptions
{
	/// <summary>Gets the defaults for every <see cref="PDConfirm"/>.</summary>
	public PDConfirmOptions Confirm { get; } = new();

	/// <summary>Gets the paging and filtering defaults for every <see cref="PDTree{TItem}"/>.</summary>
	public PDTreeOptions Tree { get; } = new();
}

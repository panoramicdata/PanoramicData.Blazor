namespace PanoramicData.Blazor.Models;

/// <summary>
/// App-wide options for the PanoramicData.Blazor components, set through
/// <see cref="Extensions.ServiceExtensions.AddPanoramicDataBlazor(IServiceCollection, Action{PanoramicDataBlazorOptions})"/>.
/// </summary>
public class PanoramicDataBlazorOptions
{
	/// <summary>Gets the defaults for every <see cref="PDConfirm"/>.</summary>
	public PDConfirmOptions Confirm { get; } = new();

	/// <summary>Gets the look of the default buttons of every <see cref="PDModal"/>.</summary>
	public PDModalOptions Modal { get; } = new();

	/// <summary>Gets the look of the buttons and dialogs of every <see cref="PDDashboard"/>.</summary>
	public PDDashboardOptions Dashboard { get; } = new();

	/// <summary>Gets the look of the buttons of every <see cref="PDWidget"/>.</summary>
	public PDWidgetOptions Widget { get; } = new();

	/// <summary>Gets the paging and filtering defaults for every <see cref="PDTree{TItem}"/>.</summary>
	public PDTreeOptions Tree { get; } = new();

	/// <summary>Gets the look of the buttons of every <see cref="PDCalendar{TItem}"/>, and its wording.</summary>
	public PDCalendarOptions Calendar { get; } = new();
}

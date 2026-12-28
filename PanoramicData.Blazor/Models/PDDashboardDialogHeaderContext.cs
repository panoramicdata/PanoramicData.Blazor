namespace PanoramicData.Blazor.Models;

/// <summary>
/// What a host's own header for a dialog of <see cref="PDDashboard"/> is given to draw.
/// </summary>
/// <param name="Title">The dialog's title.</param>
/// <param name="Close">Closes the dialog without applying anything.</param>
public record PDDashboardDialogHeaderContext(string Title, EventCallback Close);

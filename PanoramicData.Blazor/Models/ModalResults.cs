namespace PanoramicData.Blazor.Models;

/// <summary>
/// Provides string constants for standard modal dialog result values.
/// </summary>
public static class ModalResults
{
	/// <summary>Result string returned when the user cancels the dialog.</summary>
	public static string CANCEL { get; } = "Cancel";
	/// <summary>Result string returned when the user clicks No.</summary>
	public static string NO { get; } = "No";
	/// <summary>Result string returned when the user clicks Yes.</summary>
	public static string YES { get; } = "Yes";
}

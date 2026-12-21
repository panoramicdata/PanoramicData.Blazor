namespace PanoramicData.Blazor.Models;

/// <summary>Which editing surface <see cref="PDScreenplayStudio"/> shows.</summary>
public enum ScreenplaySurface
{
	/// <summary>The code editor on a computer, and a plain text area with a keyboard bar on a phone.</summary>
	Auto,

	/// <summary>Always the code editor.</summary>
	Computer,

	/// <summary>Always the text area with the keyboard bar.</summary>
	Phone
}
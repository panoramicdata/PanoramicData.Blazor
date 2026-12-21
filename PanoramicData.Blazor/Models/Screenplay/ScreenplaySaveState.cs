namespace PanoramicData.Blazor.Models;

/// <summary>What became of a script's last changes, as <see cref="PDScreenplayStudio.SaveStateChanged"/> reports.</summary>
public enum ScreenplaySaveState
{
	/// <summary>The host applied the changes.</summary>
	Saved,

	/// <summary>The host failed to apply the changes. The component keeps them and sends them again with the next change or when the writer asks.</summary>
	Failed,

	/// <summary>The host refused the changes because the script had moved on.</summary>
	Conflict
}
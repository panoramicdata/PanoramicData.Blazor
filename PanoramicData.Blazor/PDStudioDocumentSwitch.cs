namespace PanoramicData.Blazor;

/// <summary>
/// What a change to a <see cref="PDStudio"/>'s documents asks of its code editor: the document whose model to show, if
/// any, then the models to close.
/// </summary>
/// <param name="Show">The document to show in the code editor, or null to leave the editor as it is.</param>
/// <param name="Close">The keys of the models to close, none of them the one showing.</param>
internal sealed record PDStudioDocumentSwitch(PDStudioDocument? Show, IReadOnlyList<string> Close)
{
	/// <summary>Works out the switch from what the editor holds to what the studio now shows.</summary>
	/// <param name="modelKey">The key of the model the editor shows, or null before any.</param>
	/// <param name="modelKeys">The keys of every model the editor holds.</param>
	/// <param name="documents">The studio's documents now.</param>
	/// <param name="shown">The document the studio now shows, or null with none.</param>
	internal static PDStudioDocumentSwitch Between(
		string? modelKey,
		IReadOnlyCollection<string> modelKeys,
		IReadOnlyList<PDStudioDocument> documents,
		PDStudioDocument? shown)
	{
		ArgumentNullException.ThrowIfNull(modelKeys);
		ArgumentNullException.ThrowIfNull(documents);

		// A document in the host's own editor leaves the code editor's model as it was
		var show = shown is { UsesCodeEditor: true } && shown.Key != modelKey ? shown : null;
		var showing = show?.Key ?? modelKey;
		var keys = documents.Select(document => document.Key).ToHashSet(StringComparer.Ordinal);
		return new(show, [.. modelKeys.Where(key => key != showing && !keys.Contains(key))]);
	}
}

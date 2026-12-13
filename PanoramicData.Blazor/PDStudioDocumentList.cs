namespace PanoramicData.Blazor;

/// <summary>
/// Guards a <see cref="PDStudio"/> and its strip against documents and texts that break their contract, which would
/// otherwise throw as they render and end the circuit.
/// </summary>
internal static class PDStudioDocumentList
{
	/// <summary>
	/// The documents that can be shown: the first of each key, in order, leaving out repeats and documents with no key,
	/// which the renderer cannot tell apart; null is none.
	/// </summary>
	/// <param name="documents">The documents the host gave.</param>
	/// <param name="logger">Where a document left out is reported, as it is a fault in the host.</param>
	internal static IReadOnlyList<PDStudioDocument> Usable(IReadOnlyList<PDStudioDocument>? documents, ILogger logger)
	{
		if (documents is null)
		{
			return [];
		}

		var usable = documents.Where(document => document?.Key is not null).DistinctBy(document => document.Key, StringComparer.Ordinal).ToList();
		if (usable.Count != documents.Count)
		{
			logger.LogWarning("{Count} documents with a repeated or missing key were left out", documents.Count - usable.Count);
		}

		return usable;
	}

	/// <summary>A host's text formatted with one value, or the text as it is when it is not a valid format; null is empty.</summary>
	/// <param name="text">The host's text, such as "{0} is running".</param>
	/// <param name="value">The value for {0}.</param>
	internal static string Format(string? text, string? value)
	{
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}

		try
		{
			return string.Format(CultureInfo.InvariantCulture, text, value ?? string.Empty);
		}
		catch (FormatException)
		{
			return text;
		}
	}

	/// <summary>A host's text formatted with two values, or the text as it is when it is not a valid format; null is empty.</summary>
	/// <param name="text">The host's text, such as "{0}. Running: {1}".</param>
	/// <param name="first">The value for {0}.</param>
	/// <param name="second">The value for {1}.</param>
	internal static string Format(string? text, string? first, string? second)
	{
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}

		try
		{
			return string.Format(CultureInfo.InvariantCulture, text, first ?? string.Empty, second ?? string.Empty);
		}
		catch (FormatException)
		{
			return text;
		}
	}
}

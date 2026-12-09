namespace PanoramicData.Blazor.Models.Monaco;

/// <summary>
/// The text of one document's model in a <see cref="PDMonacoEditor"/>, as it stood after a change made in it.
/// </summary>
/// <param name="Key">The key the document was shown with.</param>
/// <param name="Value">The document's text, with LF line endings.</param>
public sealed record PDMonacoModelValue(string Key, string Value);

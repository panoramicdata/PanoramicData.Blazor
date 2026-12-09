using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor;

/// <summary>
/// A model per document, so one editor shows several documents, each keeping its own text, undo history, cursor and scroll.
/// </summary>
public partial class PDMonacoEditor
{
	// Asked for before the browser had created the editor, so shown once it has
	private (string Key, string Value, string Language)? _pendingModel;

	/// <summary>Gets the key of the document whose model shows, or null before any was shown.</summary>
	public string? ModelKey { get; private set; }

	/// <summary>
	/// Raised as <see cref="ValueChanged"/> is, with the document the change was made in and that document's text, even when
	/// another document shows by the time the text is read.
	/// </summary>
	[Parameter] public EventCallback<PDMonacoModelValue> ModelValueChanged { get; set; }

	/// <summary>Shows a document, in the editor's <see cref="Language"/>; see <see cref="ShowModelAsync(string, string, string)"/>.</summary>
	/// <param name="key">The document's key.</param>
	/// <param name="value">The text its model starts with, the first time it is shown.</param>
	public Task ShowModelAsync(string key, string value) => ShowModelAsync(key, value, Language);

	/// <summary>
	/// Shows a document where it was left, making its model the first time with <paramref name="value"/>; once the model exists,
	/// <paramref name="value"/> is not used. Asked before the editor exists, the last document asked for shows once it does.
	/// </summary>
	/// <param name="key">The document's key.</param>
	/// <param name="value">The text its model starts with, the first time it is shown.</param>
	/// <param name="language">The language its model starts with, the first time it is shown.</param>
	public Task ShowModelAsync(string key, string value, string language)
	{
		ArgumentNullException.ThrowIfNull(key);
		ArgumentNullException.ThrowIfNull(value);
		ArgumentNullException.ThrowIfNull(language);

		if (!_isEditorInitialised)
		{
			ModelKey = key;
			_pendingModel = (key, value, language);
			return Task.CompletedTask;
		}

		// A request from before the editor existed is overtaken by this one, so it must not show after it
		_pendingModel = null;
		return ShowCreatedModelAsync(key, value, language);
	}

	// The key moves only once the browser has switched: a change arriving meanwhile was made in the document that showed
	private async Task ShowCreatedModelAsync(string key, string value, string language)
	{
		await RunOnModuleAsync("showModel", _editorKey, key, value, language).ConfigureAwait(true);
		ModelKey = key;
	}

	/// <summary>Disposes a document's model; the model showing is left alone.</summary>
	/// <param name="key">The document's key.</param>
	public Task CloseModelAsync(string key)
	{
		ArgumentNullException.ThrowIfNull(key);
		return key == ModelKey ? Task.CompletedTask : RunOnModuleAsync("closeModel", _editorKey, key);
	}

	/// <summary>Replaces a document's text, whether or not it shows.</summary>
	/// <param name="key">The document's key.</param>
	/// <param name="value">The new text.</param>
	public Task SetModelValueAsync(string key, string value)
	{
		ArgumentNullException.ThrowIfNull(key);
		ArgumentNullException.ThrowIfNull(value);

		if (_pendingModel is { } pending && pending.Key == key)
		{
			_pendingModel = pending with { Value = value };
			return Task.CompletedTask;
		}

		return RunOnModuleAsync("setModelValue", _editorKey, key, value);
	}

	private async Task ShowPendingModelAsync()
	{
		if (_pendingModel is { } pending)
		{
			_pendingModel = null;
			await RunOnModuleAsync("showModel", _editorKey, pending.Key, pending.Value, pending.Language).ConfigureAwait(true);
		}
	}

	// The key is the one showing when the change arrived; another may show by the time the text is read
	private async Task ReportModelValueAsync(string? key)
	{
		if (key is null || !ModelValueChanged.HasDelegate || _module is not { } module)
		{
			return;
		}

		string? value;
		try
		{
			value = await module.InvokeAsync<string?>("getModelValue", _editorKey, key).ConfigureAwait(true);
		}
		catch (Exception ex) when (IsBrowserUnavailable(ex))
		{
			return;
		}

		if (value is not null)
		{
			await InvokeHostSafelyAsync(() => ModelValueChanged.InvokeAsync(new PDMonacoModelValue(key, value)), nameof(ModelValueChanged)).ConfigureAwait(true);
		}
	}
}

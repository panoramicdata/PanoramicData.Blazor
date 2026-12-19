using PanoramicData.Blazor.Models.Monaco;

namespace PanoramicData.Blazor;

/// <summary>
/// Documents as tabs: the host owns the list and decides what each gesture does; the studio shows the chosen document
/// and keeps, per document, its code and its model in the code editor.
/// </summary>
public partial class PDStudio
{
	// Each document's code as the studio last knew it, from typing or from the host
	private readonly Dictionary<string, string> _documentCode = new(StringComparer.Ordinal);

	// The models the code editor holds, and the one it shows
	private readonly HashSet<string> _modelKeys = new(StringComparer.Ordinal);
	private string? _modelKey;

	// The document whose code _currentCode holds
	private string? _codeKey;

	// The documents given, less any with a repeated or missing key, which would end the circuit as the tabs render
	private IReadOnlyList<PDStudioDocument> _documents = [];

	private ErrorBoundary? _editorContentBoundary;

	// The host's editor, which shows the error it last met until another document is chosen
	private ErrorBoundary? EditorContentBoundary
	{
		get => _editorContentBoundary;
		set => _editorContentBoundary = value;
	}

	/// <summary>
	/// Gets or sets the documents shown as tabs above the editor, in order; empty, the studio has no tabs and works as one
	/// editor, as it always has.
	/// </summary>
	[Parameter] public IReadOnlyList<PDStudioDocument> Documents { get; set; } = [];

	/// <summary>
	/// Gets or sets the key of the document to show; one that names no document shows the first. Bind it, or set it in
	/// <see cref="ChosenDocumentKeyChanged"/>, for a click on a tab to show its document.
	/// </summary>
	[Parameter] public string? ChosenDocumentKey { get; set; }

	/// <summary>Raised with a document's key when its tab is chosen.</summary>
	[Parameter] public EventCallback<string> ChosenDocumentKeyChanged { get; set; }

	/// <summary>
	/// Raised with a document's key when its tab's × or a middle-click asks to close it; the host decides. Never raised for a
	/// document whose <see cref="PDStudioDocument.CanClose"/> is false.
	/// </summary>
	[Parameter] public EventCallback<string> DocumentCloseRequested { get; set; }

	/// <summary>Raised when + or a double-click on the strip's empty space asks for a new document; the host decides.</summary>
	[Parameter] public EventCallback DocumentAddRequested { get; set; }

	/// <summary>
	/// Gets or sets why no document can be added now, such as at the host's own limit on tabs: while set, the strip's + is
	/// disabled with this text as its tooltip, and neither it nor a double-click on the strip's empty space raises
	/// <see cref="DocumentAddRequested"/>. Null or blank, the default, changes nothing.
	/// </summary>
	[Parameter] public string? DocumentAddRefusal { get; set; }

	/// <summary>Raised when an untitled document is renamed in its tab.</summary>
	[Parameter] public EventCallback<PDStudioDocumentRenamedEventArgs> DocumentRenamed { get; set; }

	/// <summary>Raised when a tab is dragged to another place.</summary>
	[Parameter] public EventCallback<PDStudioDocumentMovedEventArgs> DocumentMoved { get; set; }

	/// <summary>Raised when a tab is right-clicked; while bound, the browser's own menu does not show.</summary>
	[Parameter] public EventCallback<PDStudioDocumentContextMenuEventArgs> DocumentContextMenu { get; set; }

	/// <summary>
	/// Raised whenever a document's code changes, shown or not, by typing or through <see cref="SetDocumentCodeAsync"/>;
	/// <see cref="CodeChanged"/> is raised as well for the document shown.
	/// </summary>
	[Parameter] public EventCallback<PDStudioDocumentCodeChangedEventArgs> DocumentCodeChanged { get; set; }

	/// <summary>Gets whether the studio shows documents as tabs.</summary>
	public bool UsesDocuments => _documents.Count > 0;

	/// <summary>Gets the key of the document showing: the chosen one, else the first; null without documents.</summary>
	public string? ShownDocumentKey => ShownDocument?.Key;

	private PDStudioDocument? ShownDocument => FindDocument(ChosenDocumentKey) ?? (_documents.Count > 0 ? _documents[0] : null);

	// With documents, the code editor hides while one shows in the host's own editor
	private bool HidesCodeEditor => UsesDocuments ? ShownDocument is { UsesCodeEditor: false } : EditorContent is not null;

	// With documents a keystroke is read once, for the document it was made in, so the editor's ValueChanged is left unbound
	private EventCallback<string> EditorValueChanged
		=> UsesDocuments ? default : EventCallback.Factory.Create<string>(this, OnCodeChanged);

	private EventCallback<PDMonacoModelValue> EditorModelValueChanged
		=> UsesDocuments ? EventCallback.Factory.Create<PDMonacoModelValue>(this, OnModelValueChangedAsync) : default;

	/// <summary>Gets a document's code: as typed or set, else the code it was given; null for a key that names no document.</summary>
	/// <param name="key">The document's key.</param>
	public string? GetDocumentCode(string key)
		=> _documentCode.TryGetValue(key, out var code) ? code : FindDocument(key)?.InitialCode;

	/// <summary>
	/// Replaces a document's code, shown or not, for example with a file the host has opened; it raises
	/// <see cref="DocumentCodeChanged"/>, and <see cref="CodeChanged"/> too for the document shown.
	/// </summary>
	/// <param name="key">The document's key; one that names no document changes nothing.</param>
	/// <param name="code">The new code.</param>
	public async Task SetDocumentCodeAsync(string key, string code)
	{
		ArgumentNullException.ThrowIfNull(key);
		ArgumentNullException.ThrowIfNull(code);
		if (FindDocument(key) is null)
		{
			return;
		}

		await TakeDocumentCodeAsync(key, code);
		if (_modelKeys.Contains(key))
		{
			await RunOnEditorAsync(e => e.SetModelValueAsync(key, code), "set a document's code");
		}

		StateHasChanged();
	}

	private PDStudioDocument? FindDocument(string? key)
	{
		if (key is null)
		{
			return null;
		}

		foreach (var document in _documents)
		{
			if (document.Key == key)
			{
				return document;
			}
		}

		return null;
	}

	private void TakeDocuments() => _documents = PDStudioDocumentList.Usable(Documents, Logger);

	// Code and Execute follow the document shown, from the moment it is chosen, and the host's editor tries again for it
	private void TakeShownDocumentCode()
	{
		if (ShownDocumentKey is { } key && key != _codeKey)
		{
			_codeKey = key;
			_currentCode = GetDocumentCode(key) ?? string.Empty;
			EditorContentBoundary?.Recover();
		}
	}

	// The key is the document the change was made in, which may no longer be the one showing
	private async Task OnModelValueChangedAsync(PDMonacoModelValue change)
	{
		if (FindDocument(change.Key) is null || (_documentCode.TryGetValue(change.Key, out var known) && known == change.Value))
		{
			return;
		}

		await TakeDocumentCodeAsync(change.Key, change.Value);
	}

	private async Task TakeDocumentCodeAsync(string key, string code)
	{
		_documentCode[key] = code;
		MarkChangedSinceRun(key);
		if (key == ShownDocumentKey)
		{
			_currentCode = code;
			await RunSafelyAsync(() => CodeChanged.InvokeAsync(code), "report the code");
		}

		await RunSafelyAsync(() => DocumentCodeChanged.InvokeAsync(new PDStudioDocumentCodeChangedEventArgs(key, code)), "report a document's code");
	}

	private Task OnDocumentChosenAsync(string key)
		=> RunSafelyAsync(() => ChosenDocumentKeyChanged.InvokeAsync(key), "choose a document");

	// After a render: show the chosen document's model, in one call, then close the models of documents that have gone
	private async Task SwitchDocumentAsync()
	{
		if (!UsesDocuments || EditorRef is null)
		{
			return;
		}

		var change = PDStudioDocumentSwitch.Between(_modelKey, _modelKeys, _documents, ShownDocument);
		if (change.Show is { } document)
		{
			var code = GetDocumentCode(document.Key) ?? string.Empty;
			_documentCode[document.Key] = code;
			_modelKey = document.Key;
			_modelKeys.Add(document.Key);
			await RunOnEditorAsync(e => e.ShowModelAsync(document.Key, code, document.Language ?? Options.Language), "show a document");
		}

		foreach (var key in change.Close)
		{
			_modelKeys.Remove(key);
			await RunOnEditorAsync(e => e.CloseModelAsync(key), "close a document");
		}

		ForgetGoneDocumentCode();
		ForgetGoneCursorPositions();
		ForgetGoneOutputs();
	}

	private void ForgetGoneDocumentCode()
	{
		foreach (var key in _documentCode.Keys.Where(key => FindDocument(key) is null).ToList())
		{
			_documentCode.Remove(key);
		}
	}
}

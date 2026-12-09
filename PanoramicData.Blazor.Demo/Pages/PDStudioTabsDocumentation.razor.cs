namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDStudioTabsDocumentation
{
	private string ExampleCode { get; } = """
		<PDStudio StudioService="@StudioService"
		          Documents="@_documents"
		          @bind-ChosenDocumentKey="_chosenKey"
		          DocumentAddRequested="AddDocument"
		          DocumentCloseRequested="CloseDocument"
		          DocumentCodeChanged="OnCodeChanged" />

		@code {
		    private List<PDStudioDocument> _documents =
		    [
		        new("a", "First.sql") { Language = "sql", InitialCode = "SELECT 1" },
		        new("b", "Second.sql") { Language = "sql", InitialCode = "SELECT 2" }
		    ];

		    private string? _chosenKey = "a";
		    private int _untitled;

		    private void AddDocument()
		    {
		        var key = Guid.NewGuid().ToString();
		        _documents = [.. _documents, new(key, $"Untitled {++_untitled}") { IsUntitled = true }];
		        _chosenKey = key;
		    }

		    private void CloseDocument(string key)
		        => _documents = [.. _documents.Where(d => d.Key != key)];

		    // Mark the document unsaved: records are replaced, never changed
		    private void OnCodeChanged(PDStudioDocumentCodeChangedEventArgs change)
		        => _documents = [.. _documents.Select(d => d.Key == change.Key ? d with { IsUnsaved = true } : d)];
		}
		""";
}

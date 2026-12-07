namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDComboBoxDocumentation
{
	protected string? SelectedItem { get; set; }
	private readonly List<string> _items = ["Apple", "Banana", "Cherry", "Date", "Elderberry"];

	private const string _example1Code = """
		<PDComboBox TItem="string"
		            Items="_items"
		            @bind-SelectedItem="_selectedItem"
		            Placeholder="Type or select..." />

		@code {
		    private string? _selectedItem;
		    private List<string> _items = new()
		    { 
		        "Apple", "Banana", "Cherry" 
		    };
		}
		""";
}

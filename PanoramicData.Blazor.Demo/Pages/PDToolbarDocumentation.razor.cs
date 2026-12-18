namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDToolbarDocumentation
{
	protected string SearchText { get; set; } = "";

	private const string _example1Code = """
		<PDToolbar>
		    <PDToolbarButton Text="New" 
		                     CssClass="btn-primary" 
		                     IconCssClass="fas fa-plus" />
		    <PDToolbarButton Text="Edit" 
		                     CssClass="btn-secondary" 
		                     IconCssClass="fas fa-edit" />
		    <PDToolbarButton Text="Delete" 
		                     CssClass="btn-danger" 
		                     IconCssClass="fas fa-trash" />
		</PDToolbar>
		""";

	private const string _example2Code = """
		<PDToolbar>
		    <PDToolbarDropdown Text="File" 
		                       IconCssClass="fas fa-file">
		        <PDMenuItem Text="New" 
		                    IconCssClass="fas fa-plus" />
		        <PDMenuItem Text="Open" 
		                    IconCssClass="fas fa-folder-open" />
		        <PDMenuItem Text="Save" 
		                    IconCssClass="fas fa-save" />
				<PDMenuItem IsSeparator="true" />
		        <PDMenuItem Text="Exit" 
		                    IconCssClass="fas fa-times" />
		    </PDToolbarDropdown>
		    <PDToolbarDropdown Text="Edit" 
		                       IconCssClass="fas fa-edit">
		        <PDMenuItem Text="Undo" 
		                    IconCssClass="fas fa-undo" />
		        <PDMenuItem Text="Redo" 
		                    IconCssClass="fas fa-redo" />
		    </PDToolbarDropdown>
		</PDToolbar>
		""";

	private readonly List<MenuItem> _submenuExampleItems =
	[
		new MenuItem { Key = "open", Text = "Open...", IconCssClass = "fas fa-fw fa-folder-open" },
		new MenuItem
		{
			Key = "recent",
			Text = "Recent Files",
			IconCssClass = "fas fa-fw fa-history",
			Items =
			[
				new MenuItem { Key = "recent:1", Text = @"1 D:\Projects\Website\Pages\Products\Index.razor", TextTrimming = MenuTextTrimming.Path },
				new MenuItem { Key = "recent:2", Text = "2 /Reports/Monthly/Summary.docx", TextTrimming = MenuTextTrimming.Path },
				new MenuItem { Key = "recent:3", Text = @"3 C:\Temp\notes.txt", TextTrimming = MenuTextTrimming.Path }
			]
		},
		new MenuItem
		{
			Key = "export",
			Text = "Export",
			IconCssClass = "fas fa-fw fa-file-export",
			Items =
			[
				new MenuItem { Key = "export-pdf", Text = "PDF" },
				new MenuItem { Key = "export-word", Text = "Word" }
			]
		}
	];

	private const string _submenuExampleCode = """
		<PDToolbar>
		    <PDToolbarDropdown Text="File"
		                       IconCssClass="fas fa-file"
		                       Items="_items" />
		</PDToolbar>

		@code {
		    private readonly List<MenuItem> _items =
		    [
		        new MenuItem { Key = "open", Text = "Open...", IconCssClass = "fas fa-fw fa-folder-open" },
		        new MenuItem
		        {
		            Key = "recent",
		            Text = "Recent Files",
		            IconCssClass = "fas fa-fw fa-history",
		            Items =
		            [
		                new MenuItem { Key = "recent:1", Text = @"1 D:\Projects\Website\Pages\Products\Index.razor", TextTrimming = MenuTextTrimming.Path },
		                new MenuItem { Key = "recent:2", Text = "2 /Reports/Monthly/Summary.docx", TextTrimming = MenuTextTrimming.Path },
		                new MenuItem { Key = "recent:3", Text = @"3 C:\Temp\notes.txt", TextTrimming = MenuTextTrimming.Path }
		            ]
		        },
		        new MenuItem
		        {
		            Key = "export",
		            Text = "Export",
		            IconCssClass = "fas fa-fw fa-file-export",
		            Items =
		            [
		                new MenuItem { Key = "export-pdf", Text = "PDF" },
		                new MenuItem { Key = "export-word", Text = "Word" }
		            ]
		        }
		    ];
		}
		""";

	private const string _example3Code = """
		<PDToolbar>
		    <PDToolbarButton Text="Refresh" 
		                     CssClass="btn-primary" />
		    <PDToolbarSeparator />
		    <PDToolbarTextbox Label="Search:" 
		                      @bind-Value="_searchText" 
		                      ShowClearButton="true" />
		    <PDToolbarButton Text="Settings" 
		                     CssClass="btn-secondary" 
		                     ShiftRight="true" />
		</PDToolbar>

		@code {
		    private string _searchText = "";
		}
		""";
}

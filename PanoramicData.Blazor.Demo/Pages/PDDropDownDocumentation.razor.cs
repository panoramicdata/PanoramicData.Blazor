namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDDropDownDocumentation
{
	protected string? Chosen { get; set; }
	private readonly List<string> _actions = ["Copy", "Rename", "Delete"];

	private const string _example1Code = """
		<PDDropDown Text="Actions"
		            CloseOption="PDDropDown.CloseOptions.InsideOrOutside">
		    <div class="d-flex flex-column p-1">
		        @foreach (var action in _actions)
		        {
		            <PDButton Text="@action" Click="@(() => _chosen = action)" />
		        }
		    </div>
		</PDDropDown>

		<p>Chosen: @_chosen</p>

		@code {
		    private string? _chosen;
		    private readonly List<string> _actions = ["Copy", "Rename", "Delete"];
		}
		""";
}

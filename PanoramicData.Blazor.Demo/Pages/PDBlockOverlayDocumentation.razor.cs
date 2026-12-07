namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDBlockOverlayDocumentation
{
	[Inject] private IBlockOverlayService BlockOverlayService { get; set; } = null!;

	private async Task ShowOverlayAsync()
	{
		BlockOverlayService.Show("Loading data...");
		try
		{
			await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(true);
		}
		finally
		{
			BlockOverlayService.Hide();
		}
	}

	private const string _example1Code = """
		@* Once, in the main layout *@
		<PDBlockOverlay />

		@* In any page or component *@
		@inject IBlockOverlayService BlockOverlayService

		<button class="btn btn-primary" @onclick="ShowOverlayAsync">
		    Show the overlay for 2 seconds
		</button>

		@code {
		    private async Task ShowOverlayAsync()
		    {
		        BlockOverlayService.Show("Loading data...");
		        try
		        {
		            await Task.Delay(TimeSpan.FromSeconds(2));
		        }
		        finally
		        {
		            BlockOverlayService.Hide();
		        }
		    }
		}
		""";
}

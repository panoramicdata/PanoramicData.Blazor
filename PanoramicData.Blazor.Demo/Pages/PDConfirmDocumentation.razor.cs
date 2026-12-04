namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDConfirmDocumentation
{
	protected PDConfirm? Confirm { get; set; }
	protected PDConfirm? StyledConfirm { get; set; }
	private string _result = "(none)";
	private string _styledResult = "(none)";

	private async Task ShowStyledConfirm()
	{
		if (StyledConfirm != null)
		{
			_styledResult = (await StyledConfirm.ShowAndWaitResultAsync().ConfigureAwait(true)).ToString();
		}
	}

	private const string _example2Code = """
		<PDConfirm @ref="_confirm"
		           Title="Remove Favourite"
		           Message="Remove this favourite?"
		           YesText="Remove"
		           YesIconCssClass="fas fa-check"
		           NoText="Cancel"
		           NoCssClass="btn-secondary"
		           NoIconCssClass="fas fa-times"
		           ShowClose="true"
		           CloseOnEscape="true" />

		@code {
		    private PDConfirm? _confirm;

		    private async Task RemoveAsync()
		    {
		        // Yes, No, or Cancel (also the X and Escape)
		        var outcome = await _confirm!.ShowAndWaitResultAsync();
		    }
		}
		""";

	private const string _appWideCode = """
		builder.Services.AddPanoramicDataBlazor(options =>
		{
		    options.Confirm.NoCssClass = "btn-secondary";
		    options.Confirm.NoIconCssClass = "fas fa-times";
		    options.Confirm.YesIconCssClass = "fas fa-check";
		    options.Confirm.ShowClose = true;
		    options.Confirm.CloseOnEscape = true;
		    options.Confirm.Size = ModalSizes.Medium;
		});
		""";

	private async Task ShowConfirm()
	{
		if (Confirm != null)
		{
			_result = (await Confirm.ShowAndWaitResultAsync().ConfigureAwait(true)).ToString();
		}
	}

	private const string _example1Code = """
		<button class="btn btn-danger"
		        @onclick="ShowConfirm">
		    Delete Item
		</button>

		<PDConfirm @ref="_confirm"
		           Title="Confirm Delete"
		           Message="Are you sure?" />

		@code {
		    private PDConfirm? _confirm;

		    private async Task ShowConfirm()
		    {
		        if (await _confirm!.ShowAndWaitResultAsync() == PDConfirm.Outcomes.Yes)
		        {
		            // Delete the item
		        }
		    }
		}
		""";
}

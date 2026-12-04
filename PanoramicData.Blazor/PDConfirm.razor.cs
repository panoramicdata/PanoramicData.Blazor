namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that displays a modal confirmation dialog with Yes, No, and optional Cancel buttons.
/// </summary>
public partial class PDConfirm : PDModalBase
{
	private readonly ToolbarButton _cancelButton = new() { Key = ModalResults.CANCEL, Text = "Cancel", IsVisible = false };
	private readonly ToolbarButton _noButton = new() { Key = ModalResults.NO, Text = "No" };
	private readonly ToolbarButton _yesButton = new() { Key = ModalResults.YES, Text = "Yes", CssClass = "btn-primary", ShiftRight = true };
	private PDConfirmOptions _options = new();
	private bool _isOptionsApplied;

	[Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

	/// <summary>
	/// Initializes a new instance of <see cref="PDConfirm"/> with default button configuration.
	/// </summary>
	public PDConfirm()
	{
		// override modal standard defaults
		CloseOnEscape = false;
		HideOnBackgroundClick = false;
		ShowClose = false;
		Title = "Confirm Action";
		Buttons =
		[
			_yesButton,
			_noButton,
			_cancelButton
		];
	}

	/// <summary>
	/// Sets the button size in the modal footer.
	/// </summary>
	[Parameter]
	public ButtonSizes ButtonSize { get; set; } = ButtonSizes.Medium;

	/// <summary>
	/// Gets or sets the CSS class of the Cancel button. Unset uses <see cref="PDConfirmOptions.CancelCssClass"/>.
	/// </summary>
	[Parameter]
	public string? CancelCssClass { get; set; }

	/// <summary>
	/// Gets or sets the icon CSS class of the Cancel button. Unset uses <see cref="PDConfirmOptions.CancelIconCssClass"/>.
	/// </summary>
	[Parameter]
	public string? CancelIconCssClass { get; set; }

	/// <summary>
	/// Gets the text displayed on the Cancel button.
	/// </summary>
	[Parameter]
	public string CancelText { get; set; } = "Cancel";

	/// <summary>
	/// Sets the content displayed in the modal dialog body.
	/// </summary>
	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	/// <summary>
	/// Gets the message to be displayed if the ChildContent not supplied.
	/// </summary>
	[Parameter]
	public string Message { get; set; } = "Are you sure?";

	/// <summary>
	/// Gets or sets the CSS class of the No button. Unset uses <see cref="PDConfirmOptions.NoCssClass"/>.
	/// </summary>
	[Parameter]
	public string? NoCssClass { get; set; }

	/// <summary>
	/// Gets or sets the icon CSS class of the No button. Unset uses <see cref="PDConfirmOptions.NoIconCssClass"/>.
	/// </summary>
	[Parameter]
	public string? NoIconCssClass { get; set; }

	/// <summary>
	/// Gets the text displayed on the No button.
	/// </summary>
	[Parameter]
	public string NoText { get; set; } = "No";

	/// <summary>
	/// Gets whether to show the Cancel button?
	/// </summary>
	[Parameter]
	public bool ShowCancel { get; set; }

	/// <summary>
	/// Gets or sets the CSS class of the Yes button. Unset uses <see cref="PDConfirmOptions.YesCssClass"/>.
	/// </summary>
	[Parameter]
	public string? YesCssClass { get; set; }

	/// <summary>
	/// Gets or sets the icon CSS class of the Yes button. Unset uses <see cref="PDConfirmOptions.YesIconCssClass"/>.
	/// </summary>
	[Parameter]
	public string? YesIconCssClass { get; set; }

	/// <summary>
	/// Gets the text displayed on the Yes button.
	/// </summary>
	[Parameter]
	public string YesText { get; set; } = "Yes";

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters)
	{
		// App-wide options first, so ShowClose, CloseOnEscape or Size set on this dialog still wins.
		if (!_isOptionsApplied)
		{
			_isOptionsApplied = true;
			_options = ServiceProvider.GetService(typeof(PDConfirmOptions)) as PDConfirmOptions ?? new PDConfirmOptions();
			ShowClose = _options.ShowClose;
			CloseOnEscape = _options.CloseOnEscape;
			Size = _options.Size;
		}

		return base.SetParametersAsync(parameters);
	}

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		// update Yes, No and Cancel text?
		_cancelButton.Text = CancelText;
		_cancelButton.IsVisible = ShowCancel;
		_noButton.Text = NoText;
		_yesButton.Text = YesText;

		Style(_yesButton, YesCssClass ?? _options.YesCssClass, YesIconCssClass ?? _options.YesIconCssClass);
		Style(_noButton, NoCssClass ?? _options.NoCssClass, NoIconCssClass ?? _options.NoIconCssClass);
		Style(_cancelButton, CancelCssClass ?? _options.CancelCssClass, CancelIconCssClass ?? _options.CancelIconCssClass);
	}

	private static void Style(ToolbarButton button, string cssClass, string iconCssClass)
	{
		button.CssClass = cssClass;
		button.IconCssClass = iconCssClass;
	}

	/// <summary>
	/// Displays the Modal Dialog and awaits the users choice.
	/// </summary>
	public new async Task<Outcomes> ShowAndWaitResultAsync() => ToOutcome(await Modal.ShowAndWaitResultAsync());

	/// <summary>
	/// Displays the Modal Dialog and awaits the users choice.
	/// </summary>
	public Task<Outcomes> ShowAndWaitResultAsync(string message) => ShowAndWaitResultAsync(message, CancellationToken.None);

	/// <summary>
	/// Displays the Modal Dialog and awaits the users choice.
	/// </summary>
	public async Task<Outcomes> ShowAndWaitResultAsync(string message, CancellationToken cancellationToken)
	{
		Message = message;
		StateHasChanged();
		return ToOutcome(await Modal.ShowAndWaitResultAsync(cancellationToken));
	}

	/// <summary>
	/// Displays the Modal Dialog and awaits the users choice.
	/// </summary>
	public Task<Outcomes> ShowAndWaitResultAsync(string message, string title) => ShowAndWaitResultAsync(message, title, default);

	/// <summary>
	/// Displays the Modal Dialog and awaits the users choice.
	/// </summary>
	public new async Task<Outcomes> ShowAndWaitResultAsync(CancellationToken cancellationToken)
	{
		return ToOutcome(await Modal.ShowAndWaitResultAsync(cancellationToken));
	}

	/// <summary>
	/// Displays the Modal Dialog and awaits the users choice.
	/// </summary>
	public async Task<Outcomes> ShowAndWaitResultAsync(string message, string title, CancellationToken cancellationToken)
	{
		Message = message;
		Title = title;
		StateHasChanged();
		return ToOutcome(await Modal.ShowAndWaitResultAsync(cancellationToken));
	}

	private static Outcomes ToOutcome(string? result)
	{
		if (result == ModalResults.YES)
		{
			return Outcomes.Yes;
		}

		return result == ModalResults.NO ? Outcomes.No : Outcomes.Cancel;
	}

	/// <summary>Specifies possible outcomes of the confirmation dialog.</summary>
	public enum Outcomes
	{
		/// <summary>The user clicked Yes.</summary>
		Yes,
		/// <summary>The user clicked No.</summary>
		No,
		/// <summary>The user clicked Cancel or dismissed the dialog.</summary>
		Cancel
	}
}

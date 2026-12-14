namespace PanoramicData.Blazor;

/// <summary>
/// PDContextMenu: telling a host, through <see cref="Closed"/>, that a menu it was told about is finished with.
/// </summary>
public partial class PDContextMenu
{
	private DotNetObjectReference<PDContextMenu>? _closedReference;

	// Each show the script reports closing has a number, so a late report of an earlier show is ignored
	private int _showNumber;

	// The show still open, or 0 when none is
	private int _openShow;

	/// <summary>
	/// Gets or sets an event raised once for each menu that <see cref="UpdateState"/> was raised for, when it is finished
	/// with: when it closes, after <see cref="ItemClick"/> if an item was chosen, or straight away when it does not show.
	/// A host can undo here what it did as the menu opened, such as marking the item the menu was opened on.
	/// </summary>
	[Parameter] public EventCallback Closed { get; set; }

	/// <summary>
	/// Called by the script when the menu it was showing closes without an item being chosen, such as on Escape, a click
	/// elsewhere or the window losing the focus. Raises <see cref="Closed"/> when the show is the one still open.
	/// </summary>
	/// <param name="show">The number of the show the script reports closed.</param>
	[JSInvokable("PanoramicData.Blazor.PDContextMenu.OnMenuClosed")]
	public async Task OnMenuClosedAsync(int show)
	{
		if (show == 0 || show != _openShow)
		{
			return;
		}

		_openShow = 0;

		// Called from the script, outside any event, so a failure is reported rather than thrown back to it
		try
		{
			await Closed.InvokeAsync().ConfigureAwait(true);
		}
		catch (Exception ex) when (ExceptionHandler.HasDelegate)
		{
			await ExceptionHandler.InvokeAsync(ex).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			Logger.LogWarning(ex, "PDContextMenu's Closed handler failed");
		}
	}

	// Only a host that wants to know has the script report the menu closing, so others see the script called as before
	private async Task ShowInScriptAsync(IJSObjectReference module, double clientX, double clientY)
	{
		object[] arguments = Closed.HasDelegate ? StartReportedShow(clientX, clientY) : [Id, clientX, clientY];
		try
		{
			await module.InvokeVoidAsync("showMenu", arguments).ConfigureAwait(true);
		}
		catch (JSException)
		{
			// It did not show
			await RaiseClosedAsync(TakeOpenShow()).ConfigureAwait(true);
			throw;
		}
	}

	// Numbers the show the script is to report closing, and gives it the arguments to do so
	private object[] StartReportedShow(double clientX, double clientY)
	{
		_closedReference ??= DotNetObjectReference.Create(this);
		_openShow = ++_showNumber;
		return [Id, clientX, clientY, _closedReference, _openShow];
	}

	// Forgets the show still open, so the script's report of it closing is ignored, and returns its number
	private int TakeOpenShow()
	{
		var show = _openShow;
		_openShow = 0;
		return show;
	}

	private Task RaiseClosedAsync(int show) => show == 0 ? Task.CompletedTask : Closed.InvokeAsync();
}

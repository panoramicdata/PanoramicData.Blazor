using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// A Blazor component that displays a context menu when the user right-clicks on the wrapped content.
/// </summary>
/// <remarks>
/// When the application gives an <see cref="ExceptionHandler"/>, a failure in showing the menu or in an item's click,
/// such as its script failing, is passed to it instead of ending the Blazor circuit.
/// </remarks>
public partial class PDContextMenu : IHandleEvent
{
	private static int _idSequence;

	/// <summary>
	/// Gets the injected JavaScript runtime.
	/// </summary>
	[Inject] public IJSRuntime? JSRuntime { get; set; }

	/// <summary>
	/// Gets or sets the menu items to be displayed in the context menu.
	/// </summary>
	[Parameter] public List<MenuItem> Items { get; set; } = [];

	/// <summary>
	/// Gets or sets the child content that the COntextMenu wraps.
	/// </summary>
	[Parameter] public RenderFragment? ChildContent { get; set; }

	/// <summary>
	/// Gets or sets an event that is raised just prior to the context menu being shown and allowing
	/// the application to refresh the state of the items.
	/// </summary>
	[Parameter] public EventCallback<MenuItemsEventArgs> UpdateState { get; set; }

	/// <summary>
	/// Gets or sets an event callback delegate fired when the user selects clicks one of the items.
	/// </summary>
	[Parameter] public EventCallback<MenuItem> ItemClick { get; set; }

	/// <summary>
	/// Sets whether the context menu is enabled or disabled.
	/// </summary>
	[Parameter] public bool Enabled { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the menu is displayed on the mouse up event instead of the default mouse down event.
	/// </summary>
	[Parameter] public bool ShowOnMouseUp { get; set; }

	/// <summary>
	/// Gets or sets where a failure in one of the menu's events is passed. Without one, a failure is thrown as before.
	/// </summary>
	[Parameter] public EventCallback<Exception> ExceptionHandler { get; set; }

	/// <summary>
	/// Handles an event as <see cref="ComponentBase"/> does, passing a failure to <see cref="ExceptionHandler"/> when
	/// the application gives one.
	/// </summary>
	Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg)
		=> ComponentExceptionGuard.HandleEventAsync(callback, arg, ExceptionHandler, StateHasChanged);

	/// <summary>
	/// Gets the unique identifier of this panel.
	/// </summary>
	/// <remarks>
	/// Assigned when the component is created, so the menu element carries it from the first render and the
	/// first right-click can find it.
	/// </remarks>
	public string Id { get; private set; } = $"pdcm{Interlocked.Increment(ref _idSequence)}";

	/// <summary>
	/// Handles a click on a context menu item, hiding the menu and invoking the <see cref="ItemClick"/> callback.
	/// </summary>
	public async Task ClickHandler(MenuItem item)
	{
		if (item.IsDisabled)
		{
			return;
		}

		// Closed follows the item's action, not the script's report of hiding the menu
		var show = TakeOpenShow();
		if (_module != null)
		{
			try
			{
				await _module.InvokeVoidAsync("hideMenu", Id).ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}
		}

		try
		{
			await ItemClick.InvokeAsync(item).ConfigureAwait(true);
		}
		finally
		{
			await RaiseClosedAsync(show).ConfigureAwait(true);
		}
	}

	/// <summary>
	/// Shows the menu at a point in the page, as a right-click there would, such as for a tab whose right-click a host
	/// is told about; <see cref="UpdateState"/> is raised first and can cancel it. A disabled menu does not show.
	/// </summary>
	/// <remarks>It never throws: a failure, such as the browser's script failing, is passed to <see cref="ExceptionHandler"/>
	/// when one is given, and logged otherwise.</remarks>
	/// <param name="clientX">The point's distance from the left of the browser window, in CSS pixels.</param>
	/// <param name="clientY">The point's distance from the top of the browser window, in CSS pixels.</param>
	public async Task ShowAsync(double clientX, double clientY)
	{
		if (!Enabled)
		{
			return;
		}

		try
		{
			await ShowMenuAsync(clientX, clientY).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			await ReportShowFailureAsync(ex).ConfigureAwait(true);
		}
	}

	// Called from a host's own code, outside any event, so nothing here may throw back into it
	private async Task ReportShowFailureAsync(Exception ex)
	{
		if (!ExceptionHandler.HasDelegate)
		{
			Logger.LogWarning(ex, "PDContextMenu could not show its menu");
			return;
		}

		try
		{
			await ExceptionHandler.InvokeAsync(ex).ConfigureAwait(true);
		}
		catch (Exception handlerException)
		{
			Logger.LogError(handlerException, "PDContextMenu's ExceptionHandler failed");
		}
	}

	private Task OnMouseDownAsync(MouseEventArgs args) => OnMouseButtonAsync(args, isMouseUp: false);

	private Task OnMouseUpAsync(MouseEventArgs args) => OnMouseButtonAsync(args, isMouseUp: true);

	// Shows the menu on a right-click, on the mouse down or up event as configured by ShowOnMouseUp
	private Task OnMouseButtonAsync(MouseEventArgs args, bool isMouseUp)
	{
		if (Enabled && args.Button == 2 && ShowOnMouseUp == isMouseUp)
		{
			return ShowMenuAsync(args.ClientX, args.ClientY);
		}

		return Task.CompletedTask;
	}

	private async Task ShowMenuAsync(double clientX, double clientY)
	{
		ElementInfo? sourceElement = null;
		if (_commonModule != null)
		{
			try
			{
				sourceElement = await _commonModule.InvokeAsync<ElementInfo>("getElementAtPoint", clientX, clientY).ConfigureAwait(true);
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}
		}

		var cancelArgs = new MenuItemsEventArgs(this, Items)
		{
			// get details of element that was clicked on
			SourceElement = sourceElement
		};

		await UpdateState.InvokeAsync(cancelArgs).ConfigureAwait(true);
		if (cancelArgs.Cancel || _module is null || !await IsPopperAvailableAsync(_module).ConfigureAwait(true))
		{
			// It does not show, so it is finished with straight away
			await Closed.InvokeAsync().ConfigureAwait(true);
			return;
		}

		try
		{
			await ShowInScriptAsync(_module, clientX, clientY).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
			return;
		}

		await FocusFirstAsync().ConfigureAwait(true);
	}
}

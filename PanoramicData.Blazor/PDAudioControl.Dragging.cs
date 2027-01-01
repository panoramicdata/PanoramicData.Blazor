namespace PanoramicData.Blazor;

/// <summary>
/// PDAudioControl: changing the value by dragging the pointer, and resetting it by double-clicking.
/// </summary>
public abstract partial class PDAudioControl
{
	private bool _isDragging;
	private double _dragOriginValue;
	private double _dragOrigin;
	private DotNetObjectReference<PDAudioControl>? _dotNetRef;
	private IJSObjectReference? _jsModule;

	/// <summary>
	/// Gets whether a drag follows the pointer horizontally (right increases the value) rather than vertically (up
	/// increases it). False by default.
	/// </summary>
	protected virtual bool IsHorizontalDrag => false;

	/// <summary>
	/// Gets how far, in pixels, the pointer moves to take the value across its whole range. 150 by default.
	/// </summary>
	protected virtual double DragSensitivity => 150.0;

	/// <summary>
	/// Gets the reference JavaScript uses to call back into this control, disposed with the control.
	/// </summary>
	protected DotNetObjectReference<PDAudioControl> DotNetReference => _dotNetRef ??= DotNetObjectReference.Create(this);

	/// <summary>
	/// Gets the control's JavaScript module, importing it on first use; it is disposed with the control.
	/// </summary>
	/// <returns>The imported module, or null when the circuit is gone.</returns>
	protected async Task<IJSObjectReference?> GetJsModuleAsync()
	{
		try
		{
			return _jsModule ??= await JS.InvokeAsync<IJSObjectReference>("import", JsFileName).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			return null;
		}
	}

	/// <summary>
	/// Handles pointer-down and registers drag listeners via JavaScript.
	/// </summary>
	/// <param name="e">Pointer event args.</param>
	/// <returns>A registration task.</returns>
	protected async Task OnPointerDown(PointerEventArgs e)
	{
		if (!IsEnabled || _isDragging)
		{
			return;
		}

		if (!string.IsNullOrEmpty(JsFileName))
		{
			_isDragging = true;
			_dragOrigin = IsHorizontalDrag ? e.ClientX : e.ClientY;
			_dragOriginValue = Value;

			_dotNetRef ??= DotNetObjectReference.Create(this);
			try
			{
				_jsModule ??= await JS.InvokeAsync<IJSObjectReference>("import", JsFileName);
				if (IsHorizontalDrag)
				{
					// The script then reports the pointer's X position to OnPointerMove and OnPointerUp
					await _jsModule.InvokeVoidAsync("registerAudioControlEvents", _dotNetRef, "x");
				}
				else
				{
					await _jsModule.InvokeVoidAsync("registerAudioControlEvents", _dotNetRef);
				}
			}
			catch (JSDisconnectedException)
			{
				// The circuit is gone, so there is nothing left to do.
			}
		}
	}

	/// <summary>
	/// Handles pointer move updates from JavaScript while dragging.
	/// </summary>
	/// <param name="clientY">Current client Y position, or the client X position when <see cref="IsHorizontalDrag"/> is set.</param>
	/// <returns>An update task.</returns>
	[JSInvokable]
	public async Task OnPointerMove(double clientY)
	{
		if (!_isDragging)
		{
			return;
		}

		var delta = IsHorizontalDrag ? clientY - _dragOrigin : _dragOrigin - clientY;
		var newValue = _dragOriginValue + (delta / DragSensitivity);
		newValue = Math.Clamp(newValue, 0, 1);
		
		if (SnapIncrement > 0)
		{
			newValue = Math.Round(newValue / SnapIncrement) * SnapIncrement;
		}

		if (Math.Abs(newValue - Value) > 0.0001)
		{
			await ValueChanged.InvokeAsync(newValue);
		}
	}

	/// <summary>
	/// Handles pointer-up event from JavaScript and ends dragging.
	/// </summary>
	/// <param name="clientY">Current client Y position, or the client X position when <see cref="IsHorizontalDrag"/> is set.</param>
	[JSInvokable]
	public void OnPointerUp(double clientY)
	{
		_isDragging = false;
	}

	/// <summary>
	/// Resets value to default when double-clicked.
	/// </summary>
	protected async void OnDoubleClick()
	{
		var newValue = DefaultValue ?? 0.5;
		if (SnapIncrement > 0)
		{
			newValue = Math.Round(newValue / SnapIncrement) * SnapIncrement;
		}

		await ValueChanged.InvokeAsync(newValue);
	}
}

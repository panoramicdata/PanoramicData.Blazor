namespace PanoramicData.Blazor;

/// <summary>
/// PDContextMenu from the keyboard: the focus moves into the menu as it opens, the arrows, Home and End move between the
/// items that can be chosen, Enter and Space choose one as a click does, and Tab closes the menu, giving the focus back to
/// where it was as the menu opened. Escape is the script's, which closes the menu the same way.
/// </summary>
public partial class PDContextMenu
{
	private const string _focusFirst = "focusFirst";
	private const string _focusItem = "focusItem";
	private const string _closeMenu = "closeMenu";

	// Where the keyboard has got to among the shown items, -1 being the menu itself. Keys move on from here, not from the
	// item a key landed on, which on Blazor Server trails a quick run of keys
	private int? _keyboardIndex;

	// The items shown as items, in the order the script finds them
	private List<MenuItem> ShownItems => [.. Items.Where(item => item.IsVisible && !item.IsSeparator)];

	// The first item that can be chosen after a key, or the menu itself after a pointer, so a mouse user sees no item marked,
	// or when none can be chosen. Only the script knows which input it was, so it says where it put the focus
	private async Task FocusFirstAsync()
	{
		var first = TargetOf("Home", -1) ?? -1;
		_keyboardIndex = -1;
		if (_module is null)
		{
			return;
		}

		try
		{
			_keyboardIndex = await _module.InvokeAsync<int>(_focusFirst, Id, first).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
		}
		catch (JSException ex)
		{
			LogKeyboardScriptFailure(ex, _focusFirst);
		}
	}

	private Task OnKeyDownAsync(KeyboardEventArgs args)
	{
		var from = _keyboardIndex ?? -1;
		return args.Key switch
		{
			"Enter" or " " => ChooseFromKeyboardAsync(from),
			"Tab" => CloseFromKeyboardAsync(),
			_ => FocusAsync(TargetOf(args.Key, from))
		};
	}

	// As a click does, after closing the menu and giving the focus back, so a host that moves the focus itself wins
	private async Task ChooseFromKeyboardAsync(int index)
	{
		var shown = ShownItems;
		if (index < 0 || index >= shown.Count || shown[index].IsDisabled)
		{
			return;
		}

		var show = TakeOpenShow();
		await CloseInScriptAsync().ConfigureAwait(true);
		try
		{
			await ItemClick.InvokeAsync(shown[index]).ConfigureAwait(true);
		}
		finally
		{
			await RaiseClosedAsync(show).ConfigureAwait(true);
		}
	}

	private async Task CloseFromKeyboardAsync()
	{
		var show = TakeOpenShow();
		await CloseInScriptAsync().ConfigureAwait(true);
		await RaiseClosedAsync(show).ConfigureAwait(true);
	}

	private Task CloseInScriptAsync()
	{
		_keyboardIndex = null;
		return InvokeKeyboardScriptAsync(_closeMenu, Id);
	}

	private Task FocusAsync(int? index)
	{
		if (index is not { } target)
		{
			return Task.CompletedTask;
		}

		_keyboardIndex = target;
		return InvokeKeyboardScriptAsync(_focusItem, Id, target);
	}

	// The shown item a movement key takes the focus to from the one at an index, -1 being the menu itself; null for any
	// other key, or when no item can be chosen
	private int? TargetOf(string key, int from)
	{
		var shown = ShownItems;
		List<int> choosable = [.. Enumerable.Range(0, shown.Count).Where(index => !shown[index].IsDisabled)];
		return choosable.Count == 0 ? null : Move(choosable, choosable.IndexOf(from), key);
	}

	// Wrapping at either end; from no position, Down goes to the first and Up to the last
	private static int? Move(List<int> choosable, int position, string key) => key switch
	{
		"ArrowDown" => choosable[(position + 1) % choosable.Count],
		"ArrowUp" => choosable[(position <= 0 ? choosable.Count : position) - 1],
		"Home" => choosable[0],
		"End" => choosable[^1],
		_ => null
	};

	// A failure here, such as a script cached from before these calls existed, is logged: the mouse still works
	private async Task InvokeKeyboardScriptAsync(string identifier, params object[] args)
	{
		if (_module is null)
		{
			return;
		}

		try
		{
			await _module.InvokeVoidAsync(identifier, args).ConfigureAwait(true);
		}
		catch (JSDisconnectedException)
		{
			// The circuit is gone, so there is nothing left to do.
		}
		catch (JSException ex)
		{
			LogKeyboardScriptFailure(ex, identifier);
		}
	}

	private void LogKeyboardScriptFailure(JSException ex, string identifier)
		=> Logger.LogWarning(ex, "PDContextMenu could not {Action} from the keyboard", identifier == _closeMenu ? "close the menu" : "move the focus");
}

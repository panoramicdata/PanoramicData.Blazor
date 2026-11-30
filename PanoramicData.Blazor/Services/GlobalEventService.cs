namespace PanoramicData.Blazor.Services;

/// <summary>
/// The GlobalEventService provides a concrete implementation of the IGlobalEventService interface.
/// </summary>
public class GlobalEventService : IGlobalEventService
{
	private readonly Dictionary<string, ShortcutKey> _registeredShortcuts = [];
	private readonly HashSet<PDModal> _openModals = [];
	private EventHandler<KeyboardInfo>? _keyDown;
	private EventHandler<KeyboardInfo>? _keyUp;
	private EventHandler<IEnumerable<ShortcutKey>>? _shortcutsChanged;

	/// <summary>
	/// Event raised whenever the KeyDown event occurs.
	/// </summary>
	public event EventHandler<KeyboardInfo>? KeyDownEvent
	{
		add => _keyDown += value;
		remove => _keyDown -= value;
	}

	/// <summary>
	/// Event raised whenever the KeyUp event occurs.
	/// </summary>
	public event EventHandler<KeyboardInfo>? KeyUpEvent
	{
		add => _keyUp += value;
		remove => _keyUp -= value;
	}

	/// <summary>
	/// Event raised whenever the registered shortcuts are changed.
	/// </summary>
	public event EventHandler<IEnumerable<ShortcutKey>>? ShortcutsChanged
	{
		add => _shortcutsChanged += value;
		remove => _shortcutsChanged -= value;
	}

	/// <summary>
	/// Fires the KeyDown event with the given parameters.
	/// </summary>
	/// <param name="keyboardInfo">Details about the key pressed, along with modifier key states.</param>
	public void KeyDown(KeyboardInfo keyboardInfo) => _keyDown?.Invoke(this, keyboardInfo);

	/// <summary>
	/// Fires the KeyUp event with the given parameters.
	/// </summary>
	/// <param name="keyboardInfo">Details about the key pressed, along with modifier key states.</param>
	public void KeyUp(KeyboardInfo keyboardInfo) => _keyUp?.Invoke(this, keyboardInfo);

	/// <summary>
	/// Registers a shortcut key to listen for.
	/// </summary>
	/// <param name="shortcut">Details of the shortcut key combination.</param>
	public void RegisterShortcutKey(ShortcutKey shortcut)
	{
		if (!_registeredShortcuts.ContainsKey(shortcut.ToString()))
		{
			_registeredShortcuts.Add(shortcut.ToString(), shortcut);
			_shortcutsChanged?.Invoke(this, GetRegisteredShortcuts());
		}
	}

	/// <summary>
	/// Unregisters a shortcut key to listen for.
	/// </summary>
	/// <param name="shortcut">Details of the shortcut key combination.</param>
	public void UnregisterShortcutKey(ShortcutKey shortcut)
	{
		if (_registeredShortcuts.ContainsKey(shortcut.ToString()))
		{
			_registeredShortcuts.Remove(shortcut.ToString());
			_shortcutsChanged?.Invoke(this, GetRegisteredShortcuts());
		}
	}

	/// <summary>
	/// Gets the currently registered shortcut keys.
	/// </summary>
	public IEnumerable<ShortcutKey> GetRegisteredShortcuts() => [.. _registeredShortcuts.Values];

	/// <summary>
	/// Gets whether a <see cref="PDModal"/> is open.
	/// </summary>
	public bool IsModalOpen => _openModals.Count > 0;

	/// <summary>
	/// Records that a modal has opened.
	/// </summary>
	/// <param name="modal">The modal that opened.</param>
	public void ModalOpened(PDModal modal) => _openModals.Add(modal);

	/// <summary>
	/// Records that a modal has closed.
	/// </summary>
	/// <param name="modal">The modal that closed.</param>
	public void ModalClosed(PDModal modal) => _openModals.Remove(modal);
}

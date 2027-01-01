// Shared by the audio controls: reports a pointer drag to .NET until the pointer is released.
// The pointer's Y position is reported, or its X position when the axis is "x" (a horizontal fader).
// Use a WeakMap to track listeners per dotNetRef instance
const listenerMap = new WeakMap();

export function registerAudioControlEvents(dotNetRef, axis) {
	// Clean up any existing listeners for this specific control
	const existingListeners = listenerMap.get(dotNetRef);
	if (existingListeners) {
		document.removeEventListener(
			"pointermove",
			existingListeners.onPointerMove,
		);
		document.removeEventListener("pointerup", existingListeners.onPointerUp);
	}

	const position = axis === "x" ? (e) => e.clientX : (e) => e.clientY;

	const onPointerMove = (e) => {
		dotNetRef.invokeMethodAsync("OnPointerMove", position(e));
	};

	const onPointerUp = (e) => {
		document.removeEventListener("pointermove", onPointerMove);
		document.removeEventListener("pointerup", onPointerUp);
		listenerMap.delete(dotNetRef);
		dotNetRef.invokeMethodAsync("OnPointerUp", position(e));
	};

	// Store reference to listeners for this control instance
	listenerMap.set(dotNetRef, { onPointerMove, onPointerUp });

	document.addEventListener("pointermove", onPointerMove);
	document.addEventListener("pointerup", onPointerUp);
}

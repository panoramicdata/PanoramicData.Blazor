export { registerAudioControlEvents } from "./js/pdaudio/pdaudio-pointer-drag.js";

// The keys the fader moves on do not also scroll the page or a scrolling container such as PDMixingDesk.
// Tab and every other key pass.
const faderKeys = new Set([
	"ArrowUp",
	"ArrowDown",
	"ArrowLeft",
	"ArrowRight",
	"PageUp",
	"PageDown",
	"Home",
	"End",
]);

// Listens on the fader's container, which stays the same element when the orientation changes
export function registerFaderKeys(element) {
	if (!element || element._pdFaderKeys) {
		return;
	}

	element._pdFaderKeys = (event) => {
		const slider = event.target;
		const isEnabledSlider =
			slider?.getAttribute?.("role") === "slider" &&
			slider.getAttribute("aria-disabled") !== "true";
		if (isEnabledSlider && faderKeys.has(event.key)) {
			event.preventDefault();
		}
	};
	element.addEventListener("keydown", element._pdFaderKeys);
}

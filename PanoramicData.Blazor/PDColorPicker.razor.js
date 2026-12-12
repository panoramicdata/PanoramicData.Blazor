// PDToolbarColorPicker JavaScript module
const colorPickers = new Map();

// Open popups placed in the viewport, by picker id, with the listeners that keep them in place
const placedPopups = new Map();

// The smallest gap kept between a placed popup and the edge of the viewport, in pixels
const viewportMargin = 4;

export function initialize(id, dotNetRef) {
	if (colorPickers.has(id)) {
		releaseOutsideClick(id);
	}

	const handler = (e) => {
		const picker = document.getElementById(id);
		if (picker && !picker.contains(e.target)) {
			dotNetRef.invokeMethodAsync("OnOutsideClick");
		}
	};

	// Use mousedown instead of click to catch the event before it bubbles
	document.addEventListener("mousedown", handler, true);
	colorPickers.set(id, { handler, dotNetRef });
}

function releaseOutsideClick(id) {
	const data = colorPickers.get(id);
	if (data) {
		document.removeEventListener("mousedown", data.handler, true);
		colorPickers.delete(id);
	}
}

export function dispose(id) {
	releaseOutsideClick(id);
	releasePopup(id);
}

// Draws the open popup with position: fixed, so a scrolling or clipping ancestor (such as PDMixingDesk) does not cut it
// off (issue #455). It opens where it always has, below the picker and aligned to its left edge, and only moves when
// that would leave the viewport: to the picker's right edge, then above the picker. It follows the picker as any
// ancestor scrolls or the window resizes, until the popup closes.
export function placePopup(id) {
	if (!placedPopups.has(id)) {
		const reposition = () => positionPopup(id);
		// Capture, because the scroll of an ancestor such as the desk does not bubble
		window.addEventListener("scroll", reposition, true);
		window.addEventListener("resize", reposition);
		placedPopups.set(id, reposition);
	}

	positionPopup(id);
}

export function releasePopup(id) {
	const reposition = placedPopups.get(id);
	if (reposition) {
		window.removeEventListener("scroll", reposition, true);
		window.removeEventListener("resize", reposition);
		placedPopups.delete(id);
	}
}

function positionPopup(id) {
	const container = document.getElementById(id);
	const popup = container?.querySelector(".pd-color-picker-popup");
	if (!popup) {
		return;
	}

	// The popup was placed against the container: top 100%, left 0, then its own top margin
	const anchor = container.getBoundingClientRect();
	const marginTop = parseFloat(getComputedStyle(popup).marginTop) || 0;
	const viewportWidth = document.documentElement.clientWidth;
	const viewportHeight = document.documentElement.clientHeight;

	// Sizes are worked out as drawn on screen, so an ancestor's scale transform is allowed for
	const scale = drawnScale(popup);
	capPopupHeight(popup, viewportHeight, marginTop, scale.y);
	const gap = marginTop * scale.y;
	const left = popupLeft(anchor, popup.offsetWidth * scale.x, viewportWidth);
	const top = popupTop(
		anchor,
		popup.offsetHeight * scale.y,
		gap,
		viewportHeight,
	);

	popup.style.position = "fixed";
	popup.style.left = `${left}px`;
	popup.style.top = `${top}px`;
	correctForContainingBlock(popup, left, top, top + gap, scale);
}

// How much larger the popup is drawn than its layout size: 1 unless an ancestor scales it
function drawnScale(popup) {
	const rect = popup.getBoundingClientRect();
	return {
		x: popup.offsetWidth ? rect.width / popup.offsetWidth : 1,
		y: popup.offsetHeight ? rect.height / popup.offsetHeight : 1,
	};
}

// A popup taller than the viewport scrolls inside a capped height, as a fixed popup no longer extends the page
function capPopupHeight(popup, viewportHeight, marginTop, scaleY) {
	const availableHeight = Math.max(
		0,
		(viewportHeight - 2 * viewportMargin) / scaleY - marginTop,
	);
	popup.style.maxHeight = "";
	popup.style.overflowY = "";
	if (popup.offsetHeight > availableHeight) {
		popup.style.maxHeight = `${availableHeight}px`;
		popup.style.overflowY = "auto";
	}
}

// Left-aligned to the picker, or right-aligned when that would leave the viewport, and clamped to it
function popupLeft(anchor, width, viewportWidth) {
	let left = anchor.left;
	if (left + width > viewportWidth - viewportMargin) {
		left = anchor.right - width;
	}
	return Math.max(
		viewportMargin,
		Math.min(left, viewportWidth - viewportMargin - width),
	);
}

// The top of the margin box, so the margin still opens the gap below the picker: below it, or above it when there is
// no room below. When it fits on neither side it moves up to keep its bottom edge (and its buttons) on screen
function popupTop(anchor, height, marginTop, viewportHeight) {
	const bottomLimit = viewportHeight - viewportMargin;
	if (anchor.bottom + marginTop + height <= bottomLimit) {
		return anchor.bottom;
	}

	const roomAbove = anchor.top - marginTop - height;
	if (roomAbove >= viewportMargin) {
		return roomAbove - marginTop;
	}

	const lowest = bottomLimit - height - marginTop;
	return Math.max(viewportMargin - marginTop, lowest);
}

// An ancestor with a transform, filter or containment makes position: fixed relative to that ancestor instead of
// the viewport, which can also scale it. Where it landed gives that ancestor's origin, so map the intended screen
// position back into the ancestor's own coordinates
function correctForContainingBlock(popup, left, top, borderTop, scale) {
	const placed = popup.getBoundingClientRect();
	if (
		Math.abs(placed.left - left) <= 0.5 &&
		Math.abs(placed.top - borderTop) <= 0.5
	) {
		return;
	}

	const originX = placed.left - scale.x * left;
	const originY = placed.top - scale.y * top;
	popup.style.left = `${(left - originX) / scale.x}px`;
	popup.style.top = `${(borderTop - originY) / scale.y}px`;
}

export function getElementBounds(element) {
	if (!element) return null;
	const rect = element.getBoundingClientRect();
	const bounds = {
		width: rect.width,
		height: rect.height,
		left: rect.left,
		top: rect.top,
	};
	return bounds;
}

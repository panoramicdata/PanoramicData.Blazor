var menuEl = null;
var popper = null;
// Where the focus was as the menu opened, which closing it from the keyboard gives it back to
var opener = null;
// The host told when the open menu closes, given only by a host that asked, and the number of its show
let closeReporter = null;
let closeShow = 0;

// Keys the menu's items handle, which must not also scroll the page or move the focus on
const menuKeys = ["ArrowDown", "ArrowUp", "Home", "End", "Enter", " ", "Tab"];

// The menu's own items, not anything in an item's custom content
const itemSelector = ":scope > .pdcontextmenuitem";

// Whether the latest input was a key rather than a pointer: a menu opened with the pointer focuses itself, not its first
// item, which the browser would mark as though the keyboard were in use
var keyboardInUse = false;

function noteKey() {
	keyboardInUse = true;
}

function notePointer() {
	keyboardInUse = false;
}

document.addEventListener("keydown", noteKey, true);
document.addEventListener("pointerdown", notePointer, true);

export function hasPopperJs() {
	return typeof Popper !== "undefined";
}

export function showMenu(menuId, x, y, reporter, show) {
	// A menu still open is no longer this module's to close, so its host is told
	reportClosed();
	closeReporter = reporter ?? null;
	closeShow = show ?? 0;
	menuEl = document.getElementById(menuId);
	if (!menuEl) {
		reportClosed();
	} else {
		if (!menuEl.contains(document.activeElement)) {
			opener = document.activeElement;
		}
		var reference = {
			getBoundingClientRect() {
				return {
					width: 0,
					height: 0,
					top: y,
					bottom: y,
					left: x,
					right: x,
				};
			},
		};
		// Fixed, so the menu opens at the pointer wherever it sits: under CSS zoom or a scaled parent, and in a panel that
		// scrolls or clips. "positionFixed" was popper 1's option, which popper 2 ignores
		var options = {
			placement: "bottom-start",
			strategy: "fixed",
		};
		menuEl.classList.add("show");
		popper = window.Popper.createPopper(reference, menuEl, options); // this is popper v2.4.4 syntax
		// Capture phase, so a script that stops the event bubbling cannot keep it open
		document.addEventListener("mousedown", documentMouseDown, true);
		document.addEventListener("keydown", documentKeyDown, true);
		window.addEventListener("blur", windowBlur);
	}
}

export function hideMenu() {
	if (menuEl) {
		menuEl.classList.remove("show");
		document.removeEventListener("mousedown", documentMouseDown, true);
		document.removeEventListener("keydown", documentKeyDown, true);
		window.removeEventListener("blur", windowBlur);
		if (popper) {
			popper.destroy();
		}
	}
	opener = null;
	reportClosed();
}

// Tells the host that asked that its menu has closed, once
function reportClosed() {
	const reporter = closeReporter;
	closeReporter = null;
	reporter
		?.invokeMethodAsync(
			"PanoramicData.Blazor.PDContextMenu.OnMenuClosed",
			closeShow,
		)
		.catch(() => {
			// The menu's component has gone
		});
}

// Hides the menu and gives the focus back to where it was as the menu opened, if that can still take it
export function closeMenu() {
	const returnTo = opener;
	hideMenu();
	if (returnTo && returnTo !== document.body && returnTo.isConnected) {
		returnTo.focus({ preventScroll: true });
	}
}

// As the menu opens: the item at an index among its items after a key, else the menu itself. Returns which, -1 for the menu
export function focusFirst(menuId, index) {
	const focused = keyboardInUse ? index : -1;
	focusItem(menuId, focused);
	return focused;
}

// Focuses one of the menu's items, by its place among them, or the menu itself for -1
export function focusItem(menuId, index) {
	const menu = document.getElementById(menuId);
	const items = menu?.querySelectorAll(itemSelector) ?? [];
	const target = index < 0 ? menu : items[index];
	target?.focus({ preventScroll: true });
}

export function documentMouseDown(event) {
	if (menuEl && popper) {
		let isClickInside = menuEl.contains(event.target);
		if (!isClickInside) {
			hideMenu();
		}
	}
}

// Escape closes only the menu, not a dialog or editor beneath it
export function documentKeyDown(event) {
	if (!menuEl || !popper) {
		return;
	}
	if (event.key === "Escape") {
		event.stopPropagation();
		closeMenu();
	} else if (menuKeys.includes(event.key) && menuEl.contains(event.target)) {
		event.preventDefault();
	}
}

// A click in a frame, such as a rich-text editor's, raises no mousedown here
export function windowBlur() {
	hideMenu();
}

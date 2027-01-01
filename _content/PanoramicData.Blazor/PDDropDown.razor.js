// Calls a .NET method on the component reference, ignoring a disconnected circuit
function invokeDotNet(ref, method, ...args) {
	try {
		ref.invokeMethodAsync(method, ...args);
	} catch {
		// BC-85: Circuit may be disconnected
	}
}

// Whether the pointer has left for an element outside the drop down with the given id
function isLeavingDropDown(ev, id) {
	return ev.relatedTarget?.parentElement?.id != id;
}

// A click on an item with a submenu only opens the submenu, so it must not
// close the menu
function keepOpenForSubmenuParents(toggle) {
	toggle.addEventListener("hide.bs.dropdown", function (ev) {
		const row = ev.clickEvent?.target?.closest?.(".pddropdownmenuitem");
		if (row?.classList.contains("pddropdownmenuitem-parent")) {
			ev.preventDefault();
		}
	});
}

const SUBMENU_START = "pddropdownsubmenu-start";
const SUBMENU_UP = "pddropdownsubmenu-up";
const TEXT_ROOM = "--pd-dropdown-submenu-text-room";
const TRIMMED_TEXT = [
	":scope > .pddropdownmenuitem-trim-end",
	":scope > .pddropdownmenuitem-trim-path",
].join(", ");

// The widest trimmed text among a submenu's own items, not its submenus'
function widestTrimmedText(submenu) {
	const table = submenu.querySelector(":scope > table");
	let widest = 0;
	for (const row of table?.rows ?? []) {
		const text = row.cells[0]?.querySelector(TRIMMED_TEXT);
		widest = Math.max(widest, text?.getBoundingClientRect().width ?? 0);
	}
	return widest;
}

// A second level keeps to the side its own submenu opened on while it fits;
// otherwise a submenu opens on the right, or the left when only that fits,
// or on the roomier side when neither does
function opensLeft(row, width, left, right) {
	const submenu = row.closest(".pddropdownsubmenu");
	if (submenu?.classList.contains(SUBMENU_START)) {
		return width <= left || left >= right;
	}
	return width > right && (width <= left || left > right);
}

// Places a submenu beside its item, and shortens its trimmed text to the room
// on that side when it fits on neither
function placeSubmenu(row) {
	const submenu = row.querySelector(":scope > td > .pddropdownsubmenu");
	if (!submenu) {
		return;
	}

	submenu.classList.remove(SUBMENU_START, SUBMENU_UP);
	submenu.style.setProperty(TEXT_ROOM, "initial");
	const page = document.documentElement;
	const rowBox = row.getBoundingClientRect();
	const width = submenu.getBoundingClientRect().width;
	const right = page.clientWidth - rowBox.right;
	const left = rowBox.left;
	const toLeft = opensLeft(row, width, left, right);
	if (toLeft) {
		submenu.classList.add(SUBMENU_START);
	}

	const room = toLeft ? left : right;
	const widest = width > room ? widestTrimmedText(submenu) : 0;
	if (widest > 0) {
		const textRoom = Math.max(0, widest - (width - room));
		submenu.style.setProperty(TEXT_ROOM, `${textRoom}px`);
	}

	const box = submenu.getBoundingClientRect();
	const roomAbove = rowBox.bottom - box.height >= 0;
	if (box.bottom > page.clientHeight && roomAbove) {
		submenu.classList.add(SUBMENU_UP);
	}
}

// Bootstrap handles a menu's keys from a document listener that runs before
// any on the menu, takes a submenu (a .dropdown-menu too) for the menu, then
// fails looking for its toggle. This window listener runs first, once for every
// drop-down, and handles keys from inside a submenu instead.
function onSubmenuKey(ev) {
	const keys = ["Escape", "ArrowUp", "ArrowDown"];
	const submenu = ev.target?.closest?.(".pddropdownsubmenu");
	if (!submenu || !keys.includes(ev.key)) {
		return;
	}

	ev.stopPropagation();
	const dropDown = submenu.closest(".pd-dropdown");
	const toggle = dropDown?.querySelector(":scope > .dropdown-toggle");
	if (ev.key === "Escape" && toggle) {
		window.bootstrap?.Dropdown.getInstance(toggle)?.hide();
		toggle.focus();
	}
}

window.addEventListener("keydown", onSubmenuKey, true);

// Places a submenu as the pointer or the focus reaches its item, and closes one
// opened by a click once another item is reached
function followSubmenus(menu) {
	const onEnter = function (ev) {
		const row = ev.target.closest?.(".pddropdownmenuitem");
		if (!row || row.contains(ev.relatedTarget)) {
			return;
		}

		const focused = document.activeElement;
		const isParent = focused?.classList?.contains("pddropdownmenuitem-parent");
		if (isParent && !focused.contains(row)) {
			focused.blur();
		}

		if (row.classList.contains("pddropdownmenuitem-parent")) {
			placeSubmenu(row);
		}
	};
	menu.addEventListener("mouseover", onEnter);
	menu.addEventListener("focusin", onEnter);
}

export function initialize(id, toggleId, dropdownId, ref, opt) {
	var el = document.getElementById(toggleId);
	if (ref && el) {
		el.parentElement.addEventListener("keypress", function (ev) {
			if (ev.keyCode === 13) {
				invokeDotNet(ref, "OnKeyPressed", 13);
			}
		});

		el.addEventListener("shown.bs.dropdown", function () {
			invokeDotNet(ref, "OnDropDownShown");
		});

		el.addEventListener("hidden.bs.dropdown", function () {
			invokeDotNet(ref, "OnDropDownHidden");
		});

		const onMouseLeave = function (ev) {
			if (isLeavingDropDown(ev, id)) {
				invokeDotNet(ref, "OnMouseLeave");
			}
		};
		el.addEventListener("mouseleave", onMouseLeave);
		const menu = document.getElementById(dropdownId);
		menu?.addEventListener("mouseleave", onMouseLeave);

		keepOpenForSubmenuParents(el);
		if (menu) {
			followSubmenus(menu);
		}

		// Use 'fixed' strategy so Popper.js positions relative to the viewport.
		// Without this, dropdowns inside overflow:hidden/auto ancestors (e.g. fixed-height
		// table wrappers) are clipped and disappear. 'fixed' escapes any overflow context.
		const popperConfig = (defaultConfig) => ({
			...defaultConfig,
			strategy: "fixed",
		});
		return new window.bootstrap.Dropdown(el, { ...opt, popperConfig });
	}
}

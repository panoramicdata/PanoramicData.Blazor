// PDStudioResultGrid's virtualised rows: Tab and Shift+Tab carry on past the last row drawn, where the browser would
// otherwise leave the grid while the next rows are on their way. Nothing here may throw into .NET's renderer.

const grids = new WeakMap();
const rowSelector = "tbody > tr.pd-studio-grid-clickable";

// Gives up on a row that never comes, as when the circuit has gone, so Tab works as usual again
const patience = 3000;

const numberOf = (row) => Number(row.cells[0]?.textContent);

const drawnRows = (grid) => [...grid.querySelectorAll(rowSelector)];

// Virtualize keeps a row with no cells beside those drawn, with height while rows that way are not drawn yet
function moreBeyond(row, back) {
	const beside = back ? row.previousElementSibling : row.nextElementSibling;
	return beside instanceof HTMLTableRowElement && beside.cells.length === 0 && beside.offsetHeight > 0;
}

function stop(state) {
	clearTimeout(state.timer);
	state.target = null;
}

// Focuses the row Tab is heading for once it is drawn; until then the drawn row nearest it, so the keys stay in the grid
function settle(grid, state) {
	const rows = drawnRows(grid);
	const target = rows.find((row) => numberOf(row) === state.target);
	const edge = state.back ? rows[0] : rows.at(-1);
	if (target !== undefined || edge === undefined || !moreBeyond(edge, state.back)) {
		stop(state);
		(target ?? edge)?.focus();
		return;
	}

	if (document.activeElement !== edge) {
		edge.focus({ preventScroll: true });
	}
}

function onKeyDown(grid, state, event) {
	if (event.key !== "Tab" || event.altKey || event.ctrlKey || event.metaKey || !(event.target instanceof Element)) {
		return;
	}

	const row = event.target.closest(rowSelector);
	if (row !== event.target || !grid.contains(row) || (state.target === null && !moreBeyond(row, event.shiftKey))) {
		return;
	}

	// Each press moves one row on, and the view with it, as Tab would; Virtualize then draws the rows in view
	event.preventDefault();
	state.back = event.shiftKey;
	state.target = (state.target ?? numberOf(row)) + (state.back ? -1 : 1);
	grid.scrollTop += (state.back ? -1 : 1) * row.offsetHeight;
	clearTimeout(state.timer);
	state.timer = setTimeout(() => stop(state), patience);
	settle(grid, state);
}

// Focus taken elsewhere, by a click or the host, ends the move; a drawn row going away takes focus to nothing instead
function onFocusOut(grid, state, event) {
	if (state.target !== null && event.relatedTarget instanceof Element && !grid.contains(event.relatedTarget)) {
		stop(state);
	}
}

export function initialize(grid) {
	const body = grid?.querySelector("tbody");
	if (!body || grids.has(grid)) {
		return;
	}

	const state = { target: null, back: false, timer: 0 };
	const keyDown = (event) => onKeyDown(grid, state, event);
	const focusOut = (event) => onFocusOut(grid, state, event);
	const observer = new MutationObserver(() => {
		if (state.target !== null) {
			settle(grid, state);
		}
	});
	grid.addEventListener("keydown", keyDown);
	grid.addEventListener("focusout", focusOut);
	observer.observe(body, { childList: true });
	grids.set(grid, { state, keyDown, focusOut, observer });
}

export function dispose(grid) {
	const watched = grid ? grids.get(grid) : undefined;
	if (watched === undefined) {
		return;
	}

	stop(watched.state);
	watched.observer.disconnect();
	grid.removeEventListener("keydown", watched.keyDown);
	grid.removeEventListener("focusout", watched.focusOut);
	grids.delete(grid);
}

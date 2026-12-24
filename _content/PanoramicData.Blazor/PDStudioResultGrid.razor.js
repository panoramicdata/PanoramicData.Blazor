// PDStudioResultGrid's virtualised rows: Tab and Shift+Tab carry on past the last row drawn, where the browser would
// otherwise leave the grid while the next rows are on their way. Nothing here may throw into .NET's renderer.

const grids = new WeakMap();
const rowSelector = "tbody > tr.pd-studio-grid-clickable";

// Gives up on a row that never comes, as when the circuit has gone, so Tab works as usual again
const patience = 3000;

const numberOf = (row) => Number(row.cells[0]?.textContent);

const drawnRows = (grid) => [...grid.querySelectorAll(rowSelector)];

const isPlainTab = (event) =>
	event.key === "Tab" && !event.altKey && !event.ctrlKey && !event.metaKey;

// Virtualize keeps a row with no cells beside those drawn, with height while rows that way are not drawn yet
function moreBeyond(row, back) {
	const beside = back ? row.previousElementSibling : row.nextElementSibling;
	if (!(beside instanceof HTMLTableRowElement)) {
		return false;
	}

	return beside.cells.length === 0 && beside.offsetHeight > 0;
}

function stop(state) {
	clearTimeout(state.timer);
	state.target = null;
}

// Whether Tab heading for the target has nowhere further to go: it is drawn, or no rows lie beyond the edge
function arrived(target, edge, back) {
	return target !== undefined || !edge || !moreBeyond(edge, back);
}

// Focuses the row Tab is heading for once it is drawn; until then the drawn row nearest it, so the keys stay in the grid
function settle(grid, state) {
	const rows = drawnRows(grid);
	const target = rows.find((row) => numberOf(row) === state.target);
	const edge = state.back ? rows[0] : rows.at(-1);
	if (arrived(target, edge, state.back)) {
		stop(state);
		(target ?? edge)?.focus();
		return;
	}

	if (document.activeElement !== edge) {
		edge.focus({ preventScroll: true });
	}
}

// The focused row a Tab press would leave the drawn rows from; null when the browser can move on by itself
function rowToCarry(grid, state, event) {
	const target = event.target;
	const row = target instanceof Element ? target.closest(rowSelector) : null;
	if (row === null || row !== target || !grid.contains(row)) {
		return null;
	}

	const moving = state.target !== null;
	return moving || moreBeyond(row, event.shiftKey) ? row : null;
}

// Each press moves one row on, and the view with it, as Tab would; Virtualize then draws the rows in view
function onKeyDown(grid, state, event) {
	const row = isPlainTab(event) ? rowToCarry(grid, state, event) : null;
	if (row === null) {
		return;
	}

	event.preventDefault();
	state.back = event.shiftKey;
	const step = state.back ? -1 : 1;
	state.target = (state.target ?? numberOf(row)) + step;
	grid.scrollTop += step * row.offsetHeight;
	clearTimeout(state.timer);
	state.timer = setTimeout(() => stop(state), patience);
	settle(grid, state);
}

// Focus taken elsewhere, by a click or the host, ends the move; a drawn row going away takes focus to nothing instead
function onFocusOut(grid, state, event) {
	const to = event.relatedTarget;
	if (state.target !== null && to instanceof Element && !grid.contains(to)) {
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

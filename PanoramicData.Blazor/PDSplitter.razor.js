var splits = {};

export function hasSplitJs() {
	return typeof window.Split !== "undefined";
}

export function initialize(id, ids, options, dotNetRef, resetSizes) {
	if (dotNetRef) {
		options.onDragEnd = function (sizes) {
			// The circuit may be gone by the time a drag ends, and then there is no one left to tell
			dotNetRef.invokeMethodAsync("OnDragEnd", sizes).catch(function () {});
		};
	}
	const split = window.Split(ids, options);
	splits[id] = split;
	if (dotNetRef && resetSizes) {
		resetOnDoubleClick(ids, split, dotNetRef, resetSizes);
	}
}

// split.js puts its gutters between the panels, so they are the panels' container's own .gutter children
function resetOnDoubleClick(ids, split, dotNetRef, resetSizes) {
	const firstPanel = document.querySelector(ids[0]);
	const container = firstPanel ? firstPanel.parentElement : null;
	if (!container) {
		return;
	}

	container.querySelectorAll(":scope > .gutter").forEach(function (gutter) {
		gutter.addEventListener("dblclick", function () {
			split.setSizes(resetSizes);
			dotNetRef.invokeMethodAsync("OnSizesReset", split.getSizes()).catch(function () {});
		});
	});
}

export function getSizes(id) {
	if (splits[id]) {
		return splits[id].getSizes();
	}
}

export function setSizes(id, sizes) {
	if (splits[id]) {
		splits[id].setSizes(sizes);
	}
}

export function destroy(id) {
	if (splits[id]) {
		delete splits[id];
	}
}

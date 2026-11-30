var splits = {};
var gutters = {};

export function hasSplitJs() {
	return typeof window.Split !== "undefined";
}

export function initialize(
	id,
	ids,
	options,
	dotNetRef,
	resetSizes,
	gutterToolTip,
) {
	if (dotNetRef) {
		options.onDragEnd = function (sizes) {
			// The circuit may be gone by the time a drag ends, and then there is no one left to tell
			dotNetRef.invokeMethodAsync("OnDragEnd", sizes).catch(function () {});
		};
	}
	const split = window.Split(ids, options);
	splits[id] = split;
	gutters[id] = findGutters(ids);
	setGutterToolTip(id, gutterToolTip);
	if (dotNetRef && resetSizes) {
		resetOnDoubleClick(gutters[id], split, dotNetRef, resetSizes);
	}
}

// split.js puts its gutters between the panels, so they are the panels' container's own .gutter children
function findGutters(ids) {
	const firstPanel = document.querySelector(ids[0]);
	const container = firstPanel ? firstPanel.parentElement : null;
	return container
		? Array.from(container.querySelectorAll(":scope > .gutter"))
		: [];
}

function resetOnDoubleClick(splitGutters, split, dotNetRef, resetSizes) {
	splitGutters.forEach(function (gutter) {
		gutter.addEventListener("dblclick", function () {
			split.setSizes(resetSizes);
			dotNetRef
				.invokeMethodAsync("OnSizesReset", split.getSizes())
				.catch(function () {});
		});
	});
}

export function setGutterToolTip(id, toolTip) {
	(gutters[id] || []).forEach(function (gutter) {
		if (toolTip) {
			gutter.title = toolTip;
		} else {
			gutter.removeAttribute("title");
		}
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
	delete gutters[id];
}

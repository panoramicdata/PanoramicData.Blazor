// The strip of a PDStudio's documents: which tabs are out of sight, scrolling, and showing or renaming a tab.
// Nothing here may throw into .NET's renderer; a call back into a circuit that has gone is ignored.

const watchers = new WeakMap();
const dragType = "application/x-pd-studio-document";

const tabsOf = (scroller) => [...scroller.querySelectorAll("[data-key]")];

const sameKeys = (first, second) =>
	first.length === second.length &&
	first.every((key, index) => key === second[index]);

// The keys hidden before and after what shows; a tab counts as hidden on a side when any of it is past that edge
function hiddenKeys(scroller) {
	const before = [];
	const after = [];
	if (scroller.scrollWidth > scroller.clientWidth + 1) {
		const bounds = scroller.getBoundingClientRect();
		for (const tab of tabsOf(scroller)) {
			const rect = tab.getBoundingClientRect();
			if (rect.left < bounds.left - 1) {
				before.push(tab.dataset.key);
			} else if (rect.right > bounds.right + 1) {
				after.push(tab.dataset.key);
			}
		}
	}

	return [before, after];
}

const middleClickedTab = (event) =>
	event.button === 1 && event.target instanceof Element
		? event.target.closest("[data-key]")
		: null;

// The middle button would otherwise start the browser's autoscroll before its auxclick closes the tab
function onMouseDown(event) {
	if (middleClickedTab(event)) {
		event.preventDefault();
	}
}

// Firefox starts a drag only once it carries data; a type of its own keeps the key out of text editors
function onDragStart(event) {
	const tab =
		event.target instanceof Element ? event.target.closest("[data-key]") : null;
	if (tab && event.dataTransfer) {
		event.dataTransfer.effectAllowed = "move";
		event.dataTransfer.setData(dragType, tab.dataset.key ?? "");
	}
}

export function observe(scroller, dotNetRef) {
	if (!scroller || watchers.has(scroller)) {
		return;
	}

	const watcher = { before: [], after: [], frame: 0 };
	const report = () => {
		watcher.frame = 0;
		const [before, after] = hiddenKeys(scroller);
		if (sameKeys(before, watcher.before) && sameKeys(after, watcher.after)) {
			return;
		}

		watcher.before = before;
		watcher.after = after;
		dotNetRef
			.invokeMethodAsync("OnOverflowChanged", before, after)
			.catch(() => {});
	};
	const schedule = () => {
		if (!watcher.frame) {
			watcher.frame = requestAnimationFrame(report);
		}
	};

	// Blazor has no auxclick event, so a middle-click is passed on from here
	const onAuxClick = (event) => {
		const tab = middleClickedTab(event);
		if (tab) {
			event.preventDefault();
			dotNetRef
				.invokeMethodAsync("OnMiddleClickAsync", tab.dataset.key)
				.catch(() => {});
		}
	};

	if (typeof ResizeObserver !== "undefined") {
		watcher.resize = new ResizeObserver(schedule);
		watcher.resize.observe(scroller);
	}

	watcher.mutations = new MutationObserver(schedule);
	watcher.mutations.observe(scroller, {
		childList: true,
		subtree: true,
		characterData: true,
	});
	scroller.addEventListener("scroll", schedule, { passive: true });
	scroller.addEventListener("mousedown", onMouseDown);
	scroller.addEventListener("auxclick", onAuxClick);
	scroller.addEventListener("dragstart", onDragStart);
	watcher.stop = () => {
		cancelAnimationFrame(watcher.frame);
		watcher.resize?.disconnect();
		watcher.mutations.disconnect();
		scroller.removeEventListener("scroll", schedule);
		scroller.removeEventListener("mousedown", onMouseDown);
		scroller.removeEventListener("auxclick", onAuxClick);
		scroller.removeEventListener("dragstart", onDragStart);
	};
	watchers.set(scroller, watcher);
	schedule();
}

// ‹ and › scroll by most of what shows, so a tab cut at the edge comes fully into view
export function scrollBy(scroller, direction) {
	if (!scroller) {
		return;
	}

	const smooth = !matchMedia("(prefers-reduced-motion: reduce)").matches;
	scroller.scrollBy({
		left: Math.sign(direction) * scroller.clientWidth * 0.8,
		behavior: smooth ? "smooth" : "auto",
	});
}

// Scrolls only the strip, at once, so the page itself never moves
export function reveal(scroller, key, focus) {
	const tab = scroller
		? tabsOf(scroller).find((candidate) => candidate.dataset.key === key)
		: null;
	if (!tab) {
		return;
	}

	const rect = tab.getBoundingClientRect();
	const bounds = scroller.getBoundingClientRect();
	if (rect.left < bounds.left) {
		scroller.scrollBy({ left: rect.left - bounds.left, behavior: "instant" });
	} else if (rect.right > bounds.right) {
		scroller.scrollBy({ left: rect.right - bounds.right, behavior: "instant" });
	}

	if (focus) {
		tab.focus({ preventScroll: true });
	}
}

export function edit(input) {
	input?.focus();
	input?.select();
}

export function dispose(scroller) {
	const watcher = scroller ? watchers.get(scroller) : null;
	if (watcher) {
		watcher.stop();
		watchers.delete(scroller);
	}
}

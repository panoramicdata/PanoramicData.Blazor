// Three jobs: Escape at an open list, how many tags fit in MaxLines lines, and the keys of the list of every tag.
// Nothing here may throw into .NET's renderer; a call back into a circuit that has gone is ignored.

const boxes = new WeakMap();

// A first tag cut shorter than this, in pixels, says too little to be worth its room
const leastTagWidth = 48;

const listOf = (root) => root.querySelector(".pd-taginput-all");
const inputOf = (root) => root.querySelector(".pd-taginput-input");
const removeButtonsOf = (list) => [
	...list.querySelectorAll(".pd-taginput-remove"),
];

// "+N", while it counts something
const moreOf = (root) => root.querySelector(".pd-taginput-more[data-count]");

const call = (box, method, ...args) =>
	box.dotNetRef.invokeMethodAsync(method, ...args).catch(() => {});

export function initialize(root, dotNetRef) {
	if (!root || boxes.has(root)) {
		return;
	}

	const box = {
		root,
		dotNetRef,
		hidden: 0,
		returnTo: null,
		closing: null,
		stop: null,
	};
	boxes.set(root, box);
	root.addEventListener("keydown", (event) => onKeyDown(box, event));
	root.addEventListener("click", (event) => onClick(root, event));
	root.addEventListener("focusout", (event) => {
		if (event.relatedTarget && !root.contains(event.relatedTarget)) {
			closeList(box);
		}
	});
}

// ── How many tags fit ──────────────────────────────────────────────────────

// Shows as many tags as fit in maxLines lines, now and whenever the box or its tags change; 0 shows every tag
export function limitLines(root, maxLines) {
	const box = root && boxes.get(root);
	const control = root?.querySelector(".pd-taginput-control");
	if (!box || !control) {
		return;
	}

	box.stop?.();
	box.stop = null;
	if (maxLines <= 0) {
		return;
	}

	// Both run before the browser paints, so a change is never seen before the box has been measured again
	const update = () => fitTags(box, control, maxLines);
	let resize = null;
	const mutations = new MutationObserver(update);
	const onPointerDown = (event) => {
		if (!root.isConnected) {
			box.stop?.();
		} else if (!root.contains(event.target)) {
			closeList(box);
		}
	};
	if (typeof ResizeObserver !== "undefined") {
		resize = new ResizeObserver(update);
		resize.observe(control);
	}

	mutations.observe(control, {
		childList: true,
		subtree: true,
		characterData: true,
		attributeFilter: ["class"],
	});
	document.addEventListener("pointerdown", onPointerDown, true);
	document.fonts?.ready.then(update);
	box.stop = () => {
		resize?.disconnect();
		mutations.disconnect();
		document.removeEventListener("pointerdown", onPointerDown, true);
		showTags(control, tagsOf(control).length);
		delete control.dataset.measured;
		box.hidden = 0;
	};
	update();
}

const tagsOf = (control) => [
	...control.querySelectorAll(":scope > .pd-taginput-tag"),
];

function fitTags(box, control, maxLines) {
	const more = control.querySelector(":scope > .pd-taginput-more");
	if (!more || control.offsetWidth === 0) {
		return;
	}

	const tags = tagsOf(control);
	const shown = countThatFit(measure(control, tags, more), maxLines);
	showTags(control, shown);
	const hidden = tags.length - shown;
	if (hidden > 0) {
		more.dataset.count = String(hidden);
	} else {
		delete more.dataset.count;
	}

	control.dataset.measured = "";
	if (hidden !== box.hidden) {
		box.hidden = hidden;
		call(box, "SetHiddenTagCount", hidden);
	}
}

function showTags(control, count) {
	tagsOf(control).forEach((tag, index) => {
		tag.toggleAttribute("data-hidden", index >= count);
	});
}

// Every width with nothing hidden and nothing shrunk, and "+N" at its widest
function measure(control, tags, more) {
	control.dataset.measuring = "";
	tags.forEach((tag) => {
		tag.removeAttribute("data-hidden");
	});
	more.dataset.count = String(tags.length);

	// A dialog opening at a scale gives scaled widths, but the padding and the gap are not
	const scale = control.getBoundingClientRect().width / control.offsetWidth;
	const widthOf = (element) => element.getBoundingClientRect().width / scale;
	const style = getComputedStyle(control);
	const input = control.querySelector(":scope > .pd-taginput-input");
	const sizes = {
		room:
			control.clientWidth -
			Number.parseFloat(style.paddingLeft) -
			Number.parseFloat(style.paddingRight),
		gap: Number.parseFloat(style.columnGap) || 0,
		tags: tags.map(widthOf),
		more: widthOf(more),
		input: input
			? [Number.parseFloat(getComputedStyle(input).minWidth) || 0]
			: [],
	};
	delete control.dataset.measuring;
	return sizes;
}

// The tags to show, from the first, for them, "+N" and the typing space to take no more than maxLines lines
function countThatFit({ room, gap, tags, more, input }, maxLines) {
	const fits = (widths) => linesOf(widths, room, gap) <= maxLines;
	if (fits([...tags, ...input])) {
		return tags.length;
	}

	const fitsWithMore = (count) =>
		fits([...tags.slice(0, count), more, ...input]);
	let count = 0;
	while (count < tags.length - 1 && fitsWithMore(count + 1)) {
		count++;
	}

	return count || firstTagShrunk({ room, gap, tags, more, input });
}

// On one line the first tag gives up width to what follows it, unless too little of it would be left. A lone tag has
// nothing to count, so it is always shown.
function firstTagShrunk({ room, gap, tags, more, input }) {
	const after = [more, ...input].reduce(
		(total, width) => total + gap + width,
		0,
	);
	return tags.length === 1 || room - after >= leastTagWidth ? 1 : 0;
}

// How many lines the widths wrap to, as a flex box wraps them
function linesOf(widths, room, gap) {
	let lines = 1;
	let used = 0;
	for (const width of widths) {
		const next = used === 0 ? width : used + gap + width;
		if (used > 0 && next > room - 0.1) {
			lines++;
			used = width;
		} else {
			used = next;
		}
	}

	return lines;
}

// ── The list of every tag ──────────────────────────────────────────────────

// Gives the focus to a tag in the list, or to the list itself when its tags cannot be removed. The server asks for this,
// so by now the list may be closing, or the focus have gone elsewhere, and neither is undone.
export function focusTag(root, index) {
	const box = root && boxes.get(root);
	const list = box && listOf(root);
	if (!list || list === box.closing) {
		return;
	}

	if (isFocusElsewhere(root)) {
		closeList(box);
		return;
	}

	rememberOpener(box, list);
	(removeButtonsOf(list)[index] ?? list).focus();
}

// The body has the focus when nothing else does
function isFocusElsewhere(root) {
	const from = document.activeElement;
	return from !== document.body && !root.contains(from);
}

function rememberOpener(box, list) {
	const from = document.activeElement;
	if (box.root.contains(from) && !list.contains(from)) {
		box.returnTo = from;
	}
}

function closeList(box) {
	const list = listOf(box.root);
	if (list && list !== box.closing) {
		box.closing = list;
		call(box, "CloseAllTags", false);
	}
}

// Back to where the list was opened from: "+N", or the typing space, which is all there is once every tag fits
function closeListAndReturn(box) {
	const input = inputOf(box.root);
	const target = box.returnTo === input ? input : (moreOf(box.root) ?? input);
	box.closing = listOf(box.root);
	call(box, "CloseAllTags", target !== null && target === input);
	target?.focus();
}

// ── Keys ───────────────────────────────────────────────────────────────────

function onKeyDown(box, event) {
	if (event.key === "Escape") {
		onEscape(box, event);
		return;
	}

	const { root } = box;
	const list = listOf(root);
	const more = moreOf(root);
	if (list?.contains(event.target)) {
		onListKey(list, event);
	} else if (more?.contains(event.target)) {
		onMoreKey(root, more, list, event);
	} else if (more && event.key === "ArrowLeft" && isAtStart(event.target)) {
		event.preventDefault();
		more.focus();
	}
}

// Escape closes what is open and goes no further, so a dialog around the box stays open. Blazor handles events at the
// document, after a dialog's own listener has already seen them, so this stops it first.
function onEscape(box, event) {
	if (listOf(box.root)) {
		event.stopPropagation();
		closeListAndReturn(box);
	} else if (box.root.querySelector(".pd-taginput-dropdown")) {
		event.stopPropagation();
		call(box, "CloseSuggestions");
	}
}

// The last tag in the list takes the focus with it when it goes, so the one before has it first
function onClick(root, event) {
	const list = listOf(root);
	if (!list?.contains(event.target)) {
		return;
	}

	const buttons = removeButtonsOf(list);
	if (buttons.length > 1 && buttons.at(-1).contains(event.target)) {
		buttons.at(-2).focus();
	}
}

const isAtStart = (input) =>
	input.selectionStart === 0 && input.selectionEnd === 0;

function onMoreKey(root, more, list, event) {
	if (event.key === "ArrowDown") {
		event.preventDefault();
		if (list) {
			focusTag(root, 0);
		} else {
			more.click();
		}
	} else if (event.key === "ArrowRight") {
		event.preventDefault();
		inputOf(root)?.focus();
	}
}

// Delete and Backspace remove the tag with the focus, one for each press, as a key held down would empty the list
function onListKey(list, event) {
	const buttons = removeButtonsOf(list);
	const index = buttons.indexOf(event.target);
	if (index < 0) {
		return;
	}

	const last = buttons.length - 1;
	const targets = {
		ArrowDown: Math.min(index + 1, last),
		ArrowUp: Math.max(index - 1, 0),
		Home: 0,
		End: last,
	};
	if (event.key in targets) {
		event.preventDefault();
		buttons[targets[event.key]].focus();
	} else if (event.key === "Delete" || event.key === "Backspace") {
		event.preventDefault();
		if (!event.repeat) {
			buttons[index].click();
		}
	}
}

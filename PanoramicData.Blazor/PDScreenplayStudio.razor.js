// PDScreenplayStudio's editors: the code editor on a computer and a plain text area on a phone. Both send keys through the
// flow grammar, show its suggestions, and hand the text's changes to .NET about once a second.
import {
	begin,
	BLOCK_PROMPT,
	changes,
	isBlockPosition,
	key,
	press,
	suggest,
} from "./js/screenplay/flow-grammar.js";

const SEND_EVERY = 1000;
const NAMED = new Set(["Enter", "Tab", "Backspace", "Escape"]);
const _studios = new Map();
let _languageRegistered = false;

// ---- The fountain language

const HEADINGS =
	/^(?:>\s*ACT\b|\.(?!\.)|#|(?:INT|EXT|EST|INT\.\/EXT|I\/E)[ .])/i;

function registerFountain(monaco) {
	if (_languageRegistered) {
		return;
	}

	_languageRegistered = true;
	monaco.languages.register({ id: "fountain" });
	monaco.languages.setMonarchTokensProvider("fountain", {
		tokenizer: {
			root: [
				[/\/\*/, "comment", "@boneyard"],
				[/\[\[.*?\]\]/, "comment"],
				[/^\s*#.*$/, "keyword"],
				[/^\.(?!\.).*$/, "keyword"],
				[/^(INT|EXT|EST|I\/E)[ .].*$/, "keyword"],
				[/^>.*<\s*$/, "tag"],
				[/^>.*$/, "tag"],
				[/^\s*~.*$/, "string"],
				[/^\s*\(.*\)\s*$/, "variable"],
				[/^@.*$/, "type"],
				[/^[A-Z][A-Z0-9 .'-]*(?:\(.*\))?$/, "type"],
			],
			boneyard: [
				[/\*\//, "comment", "@pop"],
				[/./, "comment"],
			],
		},
	});
	monaco.languages.registerFoldingRangeProvider("fountain", {
		provideFoldingRanges: (model) => foldingRanges(model.getLinesContent()),
	});
}

const level = (line) => {
	if (/^>\s*ACT\b/i.test(line)) {
		return 1;
	}

	return HEADINGS.test(line) ? 2 : 0;
};

// Each act folds to the next act; each scene to the next scene or act.
export function foldingRanges(lines) {
	const ranges = [];
	const open = [];
	const close = (depth, end) => {
		while (open.length > 0 && open[open.length - 1].depth >= depth) {
			const start = open.pop().line;
			if (end > start) {
				ranges.push({ start: start + 1, end: end + 1 });
			}
		}
	};
	lines.forEach((line, index) => {
		const depth = level(line);
		if (depth > 0) {
			close(depth, index - 1);
			open.push({ depth, line: index });
		}
	});
	close(1, lines.length - 1);
	return ranges;
}

// ---- What the caret is in, read out as it moves between blocks

const isCue = (line) =>
	/^@\S/.test(line) || /^[A-Z][A-Z0-9 .'-]*(?:\(.*\))?$/.test(line.trim());

export function describeBlock(text, caret) {
	const start = text.lastIndexOf("\n\n", caret - 1);
	const from = start < 0 ? 0 : start + 2;
	const end = text.indexOf("\n\n", caret);
	const lines = text.slice(from, end < 0 ? text.length : end).split("\n");
	return describeLines(lines);
}

function describeLines(lines) {
	const first = lines[0].trim();
	if (first.length === 0) {
		return "New block.";
	}

	if (level(first) > 0) {
		return `Heading: ${first.replace(/^[>.#]+\s*/, "").replace(/<$/, "")}.`;
	}

	if (first.startsWith(">")) {
		return `Centred: ${first.replace(/^>\s*/, "").replace(/\s*<$/, "")}.`;
	}

	return lines.length > 1 && isCue(first)
		? `${first.replace(/^@/, "")} speaks.`
		: "Stage direction.";
}

// ---- A studio: its surface, grammar state and suggestions

class Studio {
	constructor(id, dotnet, surface) {
		this.id = id;
		this.dotnet = dotnet;
		this.surface = surface;
		this.context = { cast: [], abbreviations: undefined, convention: "Modern" };
		this.readOnly = false;
		this.sent = surface.text();
		this.state = begin(this.sent, 0);
		this.block = "";
		this.listbox = document.getElementById(`${id}-listbox`);
		this.prompt = document.getElementById(`${id}-prompt`);
		this.live = document.getElementById(`${id}-live`);
		this.timer = setInterval(() => this.send(), SEND_EVERY);
		this.listbox?.addEventListener("mousedown", (event) =>
			this.onOptionClick(event),
		);
		surface.listen(this);
	}

	// A key the grammar may take: true when it did, so the browser's own handling is stopped.
	key(input) {
		if (this.readOnly || this.surface.hasSelection()) {
			return false;
		}

		this.sync();
		const result = press(this.state, input, this.context);
		if (result.changes.length === 0 && !result.handled) {
			return false;
		}

		this.apply(result);
		return true;
	}

	apply(result) {
		this.surface.edit(result.changes, result.state.caret);
		this.state = result.state;
		if (result.addedCharacter) {
			this.dotnet.invokeMethodAsync(
				"OnCharacterAddedAsync",
				result.addedCharacter,
			);
		}

		this.show();
	}

	// Takes up the text and caret after anything the grammar did not do: a click, arrow keys or a paste.
	sync() {
		const text = this.surface.text();
		const caret = this.surface.caret();
		if (text !== this.state.text || caret !== this.state.caret) {
			this.state = begin(text, caret);
		}
	}

	moved() {
		this.sync();
		this.show();
		const block = describeBlock(this.state.text, this.state.caret);
		if (block !== this.block) {
			this.block = block;
			this.announce(block);
		}
	}

	show() {
		const suggestion = this.readOnly
			? { options: [], selected: -1, ghost: "", prompt: "", announcement: "" }
			: suggest(this.state, this.context);
		this.showOptions(suggestion.options, suggestion.selected);
		this.surface.ghost(suggestion.ghost, this.state.caret);
		this.surface.chips?.(this.chips(suggestion));
		if (this.prompt) {
			this.prompt.textContent =
				suggestion.prompt === BLOCK_PROMPT && this.surface.isPhone
					? ""
					: suggestion.prompt;
		}

		if (suggestion.announcement) {
			this.announce(suggestion.announcement);
		}
	}

	chips(suggestion) {
		if (suggestion.options.length > 0) {
			return suggestion.options.map((name, index) => ({
				name,
				choose: () => this.key(key("Choose", String(index))),
			}));
		}

		return this.state.mode === "Block"
			? this.context.cast.slice(0, 6).map((member) => ({
					name: member.name,
					choose: () => this.cue(member.name),
				}))
			: [];
	}

	showOptions(options, selected) {
		if (!this.listbox) {
			return;
		}

		this.listbox.replaceChildren(
			...options.map((option, index) => {
				const item = document.createElement("li");
				item.id = `${this.id}-option-${index}`;
				item.setAttribute("role", "option");
				item.setAttribute(
					"aria-selected",
					index === selected ? "true" : "false",
				);
				item.dataset.index = String(index);
				item.textContent = option;
				return item;
			}),
		);
		this.listbox.hidden = options.length === 0;
		this.surface.activeDescendant(
			selected >= 0 && options.length > 0
				? `${this.id}-option-${selected}`
				: null,
			this.listbox.id,
		);
	}

	onOptionClick(event) {
		const index = event.target?.dataset?.index;
		if (index !== undefined) {
			event.preventDefault();
			this.key(key("Choose", index));
			this.surface.focus();
		}
	}

	announce(text) {
		if (this.live) {
			this.live.textContent = "";
			this.live.textContent = text;
		}
	}

	// Writes a speaker's cue from a chip, as choosing them with letters would.
	cue(name) {
		this.toBlock();
		const before = this.state;
		const text = `${before.text.slice(0, before.caret)}${name}\n${before.text.slice(before.caret)}`;
		this.apply({
			changes: changes(before.text, text),
			state: {
				...begin(text, before.caret + name.length + 1),
				mode: "Speech",
				before,
			},
			addedCharacter: null,
		});
	}

	// Moves to a new block after the caret's line, for the keyboard bar's actions.
	toBlock() {
		this.sync();
		let text = this.state.text;
		let caret = this.state.caret;
		const end = text.indexOf("\n", caret);
		caret = end < 0 ? text.length : end;
		for (let added = 0; added < 2 && !isBlockPosition(text, caret); added++) {
			text = `${text.slice(0, caret)}\n${text.slice(caret)}`;
			caret++;
		}

		if (text !== this.state.text || caret !== this.state.caret) {
			this.apply({
				changes: changes(this.state.text, text),
				state: begin(text, caret),
				addedCharacter: null,
			});
		}
	}

	bar(action) {
		if (this.readOnly) {
			return;
		}

		this.toBlock();
		const keys =
			{
				direction: [key("Tab")],
				enter: [key("Character", "e"), key("Tab")],
				exit: [key("Character", "x"), key("Tab")],
				structure: [key("Enter")],
			}[action] ?? [];
		keys.forEach((input) => this.key(input));
		this.surface.focus();
	}

	// The changes since the text was last sent.
	pending() {
		const text = this.surface.text();
		const list = changes(this.sent, text);
		this.sent = text;
		return list;
	}

	send() {
		const list = this.pending();
		if (list.length > 0) {
			this.dotnet.invokeMethodAsync("OnChangesAsync", list);
		}
	}

	setDocument(text) {
		const caret = Math.min(this.surface.caret(), text.length);
		this.surface.edit(changes(this.surface.text(), text), caret);
		this.sent = text;
		this.state = begin(text, caret);
		this.show();
	}

	setReadOnly(readOnly) {
		this.readOnly = readOnly;
		this.surface.setReadOnly(readOnly);
		this.show();
	}

	detach() {
		clearInterval(this.timer);
		const list = this.pending();
		this.surface.unlisten();
		return list;
	}
}

// ---- The code editor

// Ctrl+Z or Cmd+Z is the grammar's Undo; other combinations are the editor's own.
function modifiedKey(event) {
	const undo =
		(event.ctrlKey || event.metaKey) &&
		!event.shiftKey &&
		event.key.toLowerCase() === "z";
	return undo ? key("Undo") : null;
}

function plainKey(event) {
	if (NAMED.has(event.key)) {
		return event.shiftKey && event.key === "Tab" ? null : key(event.key);
	}

	return [...event.key].length === 1 ? key("Character", event.key) : null;
}

function keyOf(event) {
	return event.ctrlKey || event.metaKey || event.altKey
		? modifiedKey(event)
		: plainKey(event);
}

function monacoSurface(editor, monaco) {
	const model = () => editor.getModel();
	let ghost = [];
	let disposables = [];
	return {
		isPhone: false,
		text: () => model().getValue(monaco.editor.EndOfLinePreference.LF),
		caret: () => model().getOffsetAt(editor.getPosition()),
		hasSelection: () => !editor.getSelection().isEmpty(),
		edit(list, caret) {
			const edits = list.map((change) => {
				const start = model().getPositionAt(change.start);
				const end = model().getPositionAt(change.start + change.length);
				return {
					range: new monaco.Range(
						start.lineNumber,
						start.column,
						end.lineNumber,
						end.column,
					),
					text: change.text,
					forceMoveMarkers: true,
				};
			});
			const position = () => model().getPositionAt(caret);
			editor.pushUndoStop();
			editor.executeEdits("flow", edits, () => [
				new monaco.Selection(
					position().lineNumber,
					position().column,
					position().lineNumber,
					position().column,
				),
			]);
			editor.pushUndoStop();
			editor.setPosition(position());
		},
		ghost(text, caret) {
			const at = model().getPositionAt(caret);
			const decoration = text
				? [
						{
							range: new monaco.Range(
								at.lineNumber,
								at.column,
								at.lineNumber,
								at.column,
							),
							options: {
								showIfCollapsed: true,
								after: {
									content: text,
									inlineClassName: "pd-screenplay-ghost",
								},
							},
						},
					]
				: [];
			ghost = editor.deltaDecorations(ghost, decoration);
		},
		activeDescendant(id, listboxId) {
			const dom = editor.getDomNode();
			const input =
				dom?.contains(document.activeElement) &&
				document.activeElement !== document.body
					? document.activeElement
					: dom?.querySelector("textarea, .native-edit-context");
			if (input) {
				toggleAttribute(input, "aria-controls", listboxId);
				toggleAttribute(input, "aria-activedescendant", id);
			}
		},
		focus: () => editor.focus(),
		setReadOnly: (readOnly) => editor.updateOptions({ readOnly }),
		listen(studio) {
			disposables = [
				editor.onKeyDown((event) => {
					const input = keyOf(event.browserEvent);
					if (input && studio.key(input)) {
						event.preventDefault();
						event.stopPropagation();
					}
				}),
				editor.onDidChangeCursorPosition(() => studio.moved()),
			];
		},
		unlisten() {
			disposables.forEach((disposable) => disposable.dispose());
			ghost = editor.deltaDecorations(ghost, []);
		},
	};
}

function toggleAttribute(element, name, value) {
	if (value) {
		element.setAttribute(name, value);
	} else {
		element.removeAttribute(name);
	}
}

// ---- The phone's text area and keyboard bar

const INPUT_KEYS = {
	insertParagraph: () => [key("Enter")],
	insertLineBreak: () => [key("Enter")],
	deleteContentBackward: () => [key("Backspace")],
	historyUndo: () => [key("Undo")],
};

function inputKeys(event) {
	if (event.inputType === "insertText" && event.data) {
		return [...event.data].map((ch) => key("Character", ch));
	}

	return INPUT_KEYS[event.inputType]?.() ?? null;
}

function textAreaSurface(area, chipsHolder) {
	let handlers = [];
	return {
		isPhone: true,
		text: () => area.value,
		caret: () => area.selectionStart,
		hasSelection: () => area.selectionStart !== area.selectionEnd,
		edit(list, caret) {
			list.forEach((change) =>
				area.setRangeText(
					change.text,
					change.start,
					change.start + change.length,
				),
			);
			area.setSelectionRange(caret, caret);
		},
		ghost(text) {
			area.dataset.ghost = text;
		},
		activeDescendant(id, listboxId) {
			toggleAttribute(area, "aria-controls", listboxId);
			toggleAttribute(area, "aria-activedescendant", id);
		},
		chips(list) {
			chipsHolder?.replaceChildren(
				...list.map((chip) => {
					const button = document.createElement("button");
					button.type = "button";
					button.className = "btn btn-sm btn-primary";
					button.textContent = chip.name;
					button.addEventListener("click", () => {
						chip.choose();
						area.focus();
					});
					return button;
				}),
			);
		},
		focus: () => area.focus(),
		setReadOnly: (readOnly) => {
			area.readOnly = readOnly;
		},
		listen(studio) {
			const beforeInput = (event) => {
				const keys = event.cancelable ? inputKeys(event) : null;
				if (keys && keys.every((input) => studio.key(input))) {
					event.preventDefault();
				}
			};
			const keyDown = (event) => {
				if (
					(event.key === "Tab" && !event.shiftKey) ||
					event.key === "Escape"
				) {
					if (studio.key(key(event.key))) {
						event.preventDefault();
					}
				}
			};
			const moved = () => studio.moved();
			handlers = [
				["beforeinput", beforeInput],
				["keydown", keyDown],
				["input", moved],
				["click", moved],
				["keyup", moved],
			];
			handlers.forEach(([name, handler]) =>
				area.addEventListener(name, handler),
			);
		},
		unlisten() {
			handlers.forEach(([name, handler]) =>
				area.removeEventListener(name, handler),
			);
		},
	};
}

// ---- Called from .NET

export function isPhone() {
	return window.matchMedia("(pointer: coarse) and (max-width: 768px)").matches;
}

// The theme asked for, or the page's own light or dark one.
const themeOr = (theme) =>
	theme ||
	(document.documentElement.getAttribute("data-bs-theme") === "dark"
		? "vs-dark"
		: "vs");

function findEditor(editorId) {
	return (
		window.blazorMonaco?.editors?.find((holder) => holder.id === editorId)
			?.editor ?? null
	);
}

// Waits for the code editor, which BlazorMonaco creates after the component first renders.
async function waitForEditor(editorId) {
	for (let tries = 0; tries < 200; tries++) {
		const editor = findEditor(editorId);
		if (editor && window.monaco) {
			return editor;
		}

		await new Promise((resolve) => setTimeout(resolve, 50));
	}

	return null;
}

export async function attach(id, dotnet, options) {
	let surface = null;
	if (options.editorId) {
		const editor = await waitForEditor(options.editorId);
		if (editor) {
			registerFountain(window.monaco);
			window.monaco.editor.setModelLanguage(editor.getModel(), "fountain");
			editor.getModel().setEOL(window.monaco.editor.EndOfLineSequence.LF);
			window.monaco.editor.setTheme(themeOr(options.theme));
			surface = monacoSurface(editor, window.monaco);
		}
	} else if (options.textArea) {
		surface = textAreaSurface(
			options.textArea,
			document.querySelector(`#${CSS.escape(id)} .pd-screenplay-chips`),
		);
	}

	if (surface) {
		_studios.set(id, new Studio(id, dotnet, surface));
	}
}

const withStudio = (id, action) => {
	const studio = _studios.get(id);
	return studio ? action(studio) : undefined;
};

export function setDocument(id, text) {
	withStudio(id, (studio) => studio.setDocument(text));
}

export function setContext(id, context) {
	withStudio(id, (studio) => {
		studio.context = context;
		studio.show();
	});
}

export function setReadOnly(id, readOnly) {
	withStudio(id, (studio) => studio.setReadOnly(readOnly));
}

export function setReading(id, reading) {
	withStudio(id, (studio) => {
		const editor = studio.surface.isPhone ? null : findEditor(`${id}-editor`);
		editor?.updateOptions({
			fontSize: reading.larger ? 20 : 14,
			fontFamily: reading.dyslexia
				? "OpenDyslexic, 'Comic Sans MS', Verdana, sans-serif"
				: undefined,
		});
		if (editor && window.monaco) {
			window.monaco.editor.setTheme(themeOr(reading.theme));
		}
	});
}

export function revealLine(id, line) {
	withStudio(id, (studio) => revealInText(studio, line));
}

function revealInText(studio, line) {
	const editor = studio.surface.isPhone
		? null
		: findEditor(`${studio.id}-editor`);
	if (editor) {
		editor.revealLineInCenter(line + 1);
		editor.setPosition({ lineNumber: line + 1, column: 1 });
	} else {
		const offset = studio.surface
			.text()
			.split("\n")
			.slice(0, line)
			.reduce((total, text) => total + text.length + 1, 0);
		studio.surface.edit([], offset);
	}

	studio.surface.focus();
}

export function bar(id, action) {
	withStudio(id, (studio) => studio.bar(action));
}

// The changes not yet sent, which .NET saves itself.
export function flushPending(id) {
	return withStudio(id, (studio) => studio.pending()) ?? [];
}

// Stops the studio, giving back the changes not yet sent.
export function detach(id) {
	const list = withStudio(id, (studio) => studio.detach()) ?? [];
	_studios.delete(id);
	return list;
}

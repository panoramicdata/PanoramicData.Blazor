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
import { runCommand } from "./js/screenplay/flow-commands.js";
import { describeBlock, registerFountain } from "./js/screenplay/fountain.js";
import { monacoSurface, textAreaSurface } from "./js/screenplay/surfaces.js";

const SEND_EVERY = 1000;
const _studios = new Map();
const _waiting = new Map();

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

	// Shows another script. Each keeps its own text, caret and undo history, as the surface holds them by key.
	openDocument(key, text) {
		this.surface.openDocument(key, text);
		this.sent = this.surface.text();
		this.state = begin(this.sent, this.surface.caret());
		this.block = "";
		this.show();
	}

	// Runs a command from the host's menu or toolbar, as one change and so one undo.
	command(name, argument) {
		if (this.readOnly) {
			return;
		}

		this.sync();
		const before = this.state;
		const result = runCommand(
			name,
			before.text,
			before.caret,
			this.context,
			argument,
		);
		if (result === null) {
			this.announce("Nothing to add.");
			return;
		}

		this.apply({
			changes: changes(before.text, result.text),
			state: {
				...begin(result.text, result.caret),
				mode: result.mode,
				start: result.caret,
				before,
			},
			addedCharacter: result.addedCharacter,
		});
		this.surface.focus();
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

// Calls back with the code editor once BlazorMonaco has created it, after the component first renders.
function whenEditor(editorId, tries, then) {
	const editor = findEditor(editorId);
	if (editor && window.monaco) {
		then(editor);
	} else if (tries > 0) {
		setTimeout(() => whenEditor(editorId, tries - 1, then), 50);
	}
}

function startMonaco(editor, theme) {
	registerFountain(window.monaco);
	window.monaco.editor.setModelLanguage(editor.getModel(), "fountain");
	editor.getModel().setEOL(window.monaco.editor.EndOfLineSequence.LF);
	window.monaco.editor.setTheme(themeOr(theme));
	return monacoSurface(editor, window.monaco);
}

// Starts a studio once its surface is ready, then gives it what .NET sent while it waited.
function start(id, dotnet, surface) {
	if (!_waiting.has(id)) {
		return;
	}

	const waiting = _waiting.get(id);
	_waiting.delete(id);
	const studio = new Studio(id, dotnet, surface);
	_studios.set(id, studio);
	waiting.forEach((action) => action(studio));
}

export function attach(id, dotnet, options) {
	_waiting.set(id, []);
	if (options.editorId) {
		whenEditor(options.editorId, 200, (editor) =>
			start(id, dotnet, startMonaco(editor, options.theme)),
		);
		return;
	}

	const root = document.getElementById(id);
	const area = root?.querySelector(".pd-screenplay-textarea");
	if (area) {
		start(
			id,
			dotnet,
			textAreaSurface(area, root.querySelector(".pd-screenplay-chips")),
		);
	}
}

// Runs an action on a studio, or keeps it for when the studio starts.
const withStudio = (id, action) => {
	const studio = _studios.get(id);
	if (studio) {
		return action(studio);
	}

	_waiting.get(id)?.push(action);
	return undefined;
};

export function setDocument(id, text) {
	withStudio(id, (studio) => studio.setDocument(text));
}

export function openDocument(id, key, text) {
	withStudio(id, (studio) => studio.openDocument(key, text));
}

export function forgetDocument(id, key) {
	withStudio(id, (studio) => studio.surface.forget(key));
}

export function command(id, name, argument) {
	withStudio(id, (studio) => studio.command(name, argument));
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
	const studio = _studios.get(id);
	return studio ? studio.pending() : [];
}

// Stops the studio, giving back the changes not yet sent.
export function detach(id) {
	_waiting.delete(id);
	const studio = _studios.get(id);
	_studios.delete(id);
	return studio ? studio.detach() : [];
}

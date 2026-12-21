// PDScreenplayStudio's two surfaces, the code editor and the phone's text area, each turning its keys into the flow
// grammar's and showing what it suggests.
import { key } from "./flow-grammar.js";

const NAMED = new Set(["Enter", "Tab", "Backspace", "Escape"]);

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

export function monacoSurface(editor, monaco) {
	const model = () => editor.getModel();
	let ghost = [];
	let disposables = [];
	const surface = {
		isPhone: false,
		text: () => model().getValue(monaco.editor.EndOfLinePreference.LF),
		caret: () => model().getOffsetAt(editor.getPosition()),
		hasSelection: () => !editor.getSelection().isEmpty(),
		edit: (list, caret) => {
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
		ghost: (text, caret) => {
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
		activeDescendant: (id, listboxId) => {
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
		listen: (studio) => {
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
		unlisten: () => {
			disposables.forEach((disposable) => disposable.dispose());
			ghost = editor.deltaDecorations(ghost, []);
		},
	};
	return surface;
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

export function textAreaSurface(area, chipsHolder) {
	let handlers = [];
	const surface = {
		isPhone: true,
		text: () => area.value,
		caret: () => area.selectionStart,
		hasSelection: () => area.selectionStart !== area.selectionEnd,
		edit: (list, caret) => {
			list.forEach((change) =>
				area.setRangeText(
					change.text,
					change.start,
					change.start + change.length,
				),
			);
			area.setSelectionRange(caret, caret);
		},
		ghost: (text) => {
			area.dataset.ghost = text;
		},
		activeDescendant: (id, listboxId) => {
			toggleAttribute(area, "aria-controls", listboxId);
			toggleAttribute(area, "aria-activedescendant", id);
		},
		chips: (list) => {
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
		listen: (studio) => {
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
		unlisten: () => {
			handlers.forEach(([name, handler]) =>
				area.removeEventListener(name, handler),
			);
		},
	};
	return surface;
}

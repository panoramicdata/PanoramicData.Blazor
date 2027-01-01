// Puts the keyboard in the dialog's file name box, its name selected so that typing replaces it
export function focusFilename(modalId) {
	const dialog = document.getElementById(modalId);
	const box = dialog?.querySelector(".modal-footer input[type=text]");
	if (box) {
		box.focus();
		box.select();
	}
}

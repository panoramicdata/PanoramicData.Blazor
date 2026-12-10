import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor and Monaco.
const expect = baseExpect.configure({ timeout: 15000 });

// Where Monaco takes the keys: its native edit context, or its textarea where the browser has none
const editorInput = (page: Page) =>
	page.locator(".pd-studio .monaco-editor .native-edit-context, .pd-studio .monaco-editor textarea").first();

// Clicks into the studio's code editor, so the keys pressed next go to Monaco
async function focusEditor(page: Page) {
	const editor = page.locator(".pd-studio .monaco-editor").first();
	await expect(editor).toBeVisible();
	await editor.click({ position: { x: 150, y: 20 } });
	await expect(editorInput(page)).toBeFocused();
	return editor;
}

// Code typed reaches the studio round trips after the key that typed it, so the page gives the code instead
async function loadFirstExample(page: Page) {
	await page.goto("/pdstudio");
	// Once the editor is there, as code given before it is lost on a cold server
	await focusEditor(page);
	await page.locator(".pd-studio").getByRole("button", { name: "File" }).click();
	await page.getByText("Load the first example").click();
	const editor = await focusEditor(page);
	await expect(editor.locator(".view-lines")).toContainText("Mathematical Operations");
}

// Counts a key's key-downs that reach the window, where PDGlobalListener and a host's own shortcuts listen
async function countKeyDownsOnWindow(page: Page, key: string) {
	await page.evaluate((watched) => {
		document.body.dataset.keyDowns = "0";
		window.addEventListener("keydown", (e) => {
			if (e.key === watched) {
				document.body.dataset.keyDowns = String(Number(document.body.dataset.keyDowns) + 1);
			}
		});
	}, key);
}

const status = (page: Page) => page.locator(".pd-studio-results .status-text").first();

test.describe("PDStudio: Ctrl+Enter pressed in the code editor", () => {
	test("runs the code", async ({ page }) => {
		await loadFirstExample(page);
		await expect(status(page)).toHaveText("Ready");

		await page.keyboard.press("Control+Enter");

		// The demo service's verdict on the example is its own; a status other than Ready is the run
		await expect(status(page)).not.toHaveText("Ready");
	});

	test("runs the chosen document tab, and letting go does not cancel the run", async ({ page }) => {
		await page.goto("/pdstudio-tabs");
		await focusEditor(page);

		await page.keyboard.press("Control+Enter");

		await expect(status(page)).toHaveText("Complete");
	});

	test("adds no line to the code", async ({ page }) => {
		await page.goto("/pdstudio-tabs");
		const editor = await focusEditor(page);
		// Monaco reuses its line elements, so their order on the page is not the lines' order
		const lines = async () => (await editor.locator(".view-line").allInnerTexts()).sort();
		const before = await lines();

		await page.keyboard.press("Control+Enter");

		await expect(status(page)).toHaveText("Complete");
		expect(await lines()).toEqual(before);
	});

	test("reaches the page's own key listeners", async ({ page }) => {
		await page.goto("/pdstudio");
		await focusEditor(page);
		await countKeyDownsOnWindow(page, "Enter");

		await page.keyboard.press("Control+Enter");

		await expect(page.locator("body")).toHaveAttribute("data-key-downs", "1");
	});
});

test.describe("PDMonacoEditor: a key left to the page", () => {
	test("reaches the page, while the editor neither acts on it nor lets the browser", async ({ page }) => {
		await page.goto("/pdstudio");
		const editor = await focusEditor(page);

		// Tab, as PDStudio.DisableEditorKeyAsync(9, false, false, false) leaves it: the editor would indent, the browser move the focus
		await page.evaluate(async () => {
			const module = await import("/_content/PanoramicData.Blazor/PDMonacoEditor.razor.js");
			module.disableKeyBinding(9, false, false, false);
		});
		await countKeyDownsOnWindow(page, "Tab");

		await page.keyboard.press("Tab");

		await expect(page.locator("body")).toHaveAttribute("data-key-downs", "1");
		await expect(editorInput(page)).toBeFocused();
		await expect(editor.locator(".view-line").first()).toHaveText("");
	});
});

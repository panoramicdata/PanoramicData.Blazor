import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

const dialog = (page: Page) => page.locator(".modal.show");
const nameBox = (page: Page) =>
	dialog(page).locator(".modal-footer input[type=text]");
// The dialog's own head and foot, not those of a dialog within it
const head = ".modal.show > .modal-dialog > .modal-content > .modal-header";
const foot = ".modal.show > .modal-dialog > .modal-content > .modal-footer";
// A button there by its key, as its accessible name starts with its icon
const footButton = (page: Page, key: string) =>
	page.locator(`${foot} #pd-tbr-btn-${key}`);
const tableRow = (page: Page, text: string) =>
	dialog(page).locator("tr.pdtablerow").filter({ hasText: text });

// Opens Saving Several Files, with each name asked in the open dialog or not
async function startSaving(page: Page, keepOpen: boolean) {
	await page.goto("/pdfilemodals");
	const start = page.getByRole("button", { name: "Save Three Files" });
	// The page is prerendered before Blazor is interactive, so a first click, or
	// the option, can be lost: open the dialog once and skip all before choosing
	await expect(async () => {
		await start.click();
		await expect(nameBox(page)).toHaveValue("Report 1.md", { timeout: 2000 });
	}).toPass({ timeout: 30000 });
	await footButton(page, "CancelAll").click();
	await expect(dialog(page)).toHaveCount(0);

	await page.getByLabel("Keep the Dialog Open").setChecked(keepOpen);
	await start.click();
	await expect(nameBox(page)).toHaveValue("Report 1.md");
}

// Counts Bootstrap's hide events, and notes in every frame how many dialogs and
// backdrops are on the page
async function watchTheDialog(page: Page) {
	await page.evaluate(() => {
		const body = document.body;
		const seen = (key: "dialogs" | "backdrops", count: number) => {
			const known = body.dataset[key] ?? "";
			const counts = new Set(known.split(",").filter((c) => c));
			counts.add(String(count));
			body.dataset[key] = [...counts].sort().join(",");
		};
		body.dataset.hides = "0";
		body.dataset.dialogs = "";
		body.dataset.backdrops = "";
		document.addEventListener("hide.bs.modal", () => {
			body.dataset.hides = String(Number(body.dataset.hides) + 1);
		});
		const sample = () => {
			seen("dialogs", document.querySelectorAll(".modal.show").length);
			seen("backdrops", document.querySelectorAll(".modal-backdrop").length);
			requestAnimationFrame(sample);
		};
		requestAnimationFrame(sample);
	});
}

// The keyboard is in the file name box, with all of its name selected
async function expectTheNameToHaveTheKeyboard(page: Page, name: string) {
	await expect(nameBox(page)).toHaveValue(name);
	await expect(nameBox(page)).toBeFocused();
	const selected = await nameBox(page).evaluate((box: HTMLInputElement) => [
		box.selectionStart,
		box.selectionEnd,
	]);
	expect(selected).toEqual([0, name.length]);
}

test.describe("PDFileModal: keeping the dialog open between questions", () => {
	test("asks each name in place, with no flash", async ({ page }) => {
		await startSaving(page, true);
		await watchTheDialog(page);

		await footButton(page, "OK").click();
		await expectTheNameToHaveTheKeyboard(page, "Report 2.md");
		await footButton(page, "OK").click();
		await expectTheNameToHaveTheKeyboard(page, "Report 3.md");

		const body = page.locator("body");
		await expect(body).toHaveAttribute("data-hides", "0");
		await expect(body).toHaveAttribute("data-dialogs", "1");
		await expect(body).toHaveAttribute("data-backdrops", "1");

		await footButton(page, "OK").click();
		await expect(dialog(page)).toHaveCount(0);
		await expect(page.locator(".modal-backdrop")).toHaveCount(0);
		const saved = page.locator(".mt-3", { hasText: "Saved:" });
		const paths = "/Report 1.md, /Report 2.md, /Report 3.md";
		await expect(saved.locator("strong")).toHaveText(paths);
	});

	test("without the option, closes between names", async ({ page }) => {
		await startSaving(page, false);
		await watchTheDialog(page);

		await footButton(page, "OK").click();

		await expect(nameBox(page)).toHaveValue("Report 2.md");
		await expect(page.locator("body")).toHaveAttribute("data-hides", "1");
		await footButton(page, "CancelAll").click();
		await expect(dialog(page)).toHaveCount(0);
	});

	test("overwriting returns to the open dialog", async ({ page }) => {
		await startSaving(page, true);
		await footButton(page, "OK").click();
		await expect(nameBox(page)).toHaveValue("Report 2.md");

		// Alice's summary.xlsx is there already
		await tableRow(page, "Users").dblclick();
		await tableRow(page, "Alice").dblclick();
		await tableRow(page, "summary.xlsx").click();
		await expect(nameBox(page)).toHaveValue("summary.xlsx");

		await footButton(page, "OK").click();
		const question = page.locator(`${head} .modal-title`);
		await expect(question).toHaveText("Confirm Overwrite");
		await page.keyboard.press("Escape");
		await expectTheNameToHaveTheKeyboard(page, "summary.xlsx");

		await footButton(page, "OK").click();
		await expect(question).toHaveText("Confirm Overwrite");
		await footButton(page, "No").click();
		await expectTheNameToHaveTheKeyboard(page, "summary.xlsx");

		await footButton(page, "OK").click();
		await footButton(page, "Yes").click();
		await expectTheNameToHaveTheKeyboard(page, "Report 3.md");
		await expect(dialog(page)).toHaveCount(1);
		await expect(page.locator(".modal-backdrop")).toHaveCount(1);

		// Escape and No overwrote nothing: summary.xlsx was saved once, on Yes
		await footButton(page, "Cancel").click();
		await expect(dialog(page)).toHaveCount(0);
		const saved = page.locator(".mt-3", { hasText: "Saved:" });
		const paths = "/Report 1.md, /Users/1/summary.xlsx";
		await expect(saved.locator("strong")).toHaveText(paths);
	});
});

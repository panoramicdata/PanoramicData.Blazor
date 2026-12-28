import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

async function openSettings(page: Page) {
	await page.goto("/pddashboard");
	await page.getByTitle("Edit dashboard").click();
	await page.getByTitle("Dashboard settings").click();
	const dialog = page.locator(".pd-dashboard-settings-dialog");
	await expect(dialog).toBeVisible();
	return dialog;
}

test.describe("PDDashboard dialogs", () => {
	const ways: [string, (page: Page) => Promise<void>][] = [
		["Escape", (page) => page.keyboard.press("Escape")],
		["the close cross", (page) => page.locator(".pd-dashboard-settings-dialog .btn-close").click()],
		["the backdrop", (page) => page.mouse.click(5, 5)],
		["Cancel", (page) => page.getByRole("button", { name: "Cancel", exact: true }).click()],
	];
	for (const [name, close] of ways) {
		test(`settings take the focus, and ${name} closes them without applying`, async ({ page }) => {
			const dialog = await openSettings(page);
			await expect.poll(() => page.evaluate(() => !!document.activeElement?.closest(".pd-dashboard-settings-dialog"))).toBe(true);
			await dialog.locator("input").nth(1).fill("Changed");

			await close(page);

			await expect(dialog).toBeHidden();
			await expect(page.locator(".modal-backdrop")).toHaveCount(0);
			await expect(page.locator(".pd-dashboard-tabs")).not.toContainText("Changed");
		});
	}

	test("Apply renames the tab and closes the dialog", async ({ page }) => {
		const dialog = await openSettings(page);
		await dialog.locator("input").nth(1).fill("Renamed");

		await dialog.getByRole("button", { name: "Apply" }).click();

		await expect(dialog).toBeHidden();
		await expect(page.locator(".pd-dashboard-tabs")).toContainText("Renamed");
	});

	test("a renamed dashboard keeps its name", async ({ page }) => {
		const dialog = await openSettings(page);
		await dialog.locator("input").first().fill("Support Dashboard");
		await dialog.getByRole("button", { name: "Apply" }).click();
		await expect(dialog).toBeHidden();

		await page.getByTitle("Done editing").click();

		await expect(page.locator(".pd-dashboard-name-text")).toHaveText("Support Dashboard");
	});

	test("a number out of range is reported as it is typed, and cannot be applied until it is put right", async ({ page }) => {
		const dialog = await openSettings(page);
		const columns = dialog.getByLabel("Columns");
		const apply = dialog.getByRole("button", { name: "Apply" });
		const error = dialog.getByText("Columns must be a whole number from 1 to 24.");
		await expect(error).toHaveCount(0);

		await columns.press("End");
		await columns.pressSequentially("0");
		await expect(error).toBeVisible();
		await expect(apply).toBeDisabled();

		// Emptied to type another number: the box stays as it was left, and the message stays until it can be used
		await columns.press("Backspace");
		await columns.press("Backspace");
		await expect(columns).toHaveValue("");
		await expect(error).toBeVisible();

		await columns.pressSequentially("6");
		await expect(error).toHaveCount(0);
		await apply.click();
		await expect(dialog).toBeHidden();
		await expect(page.locator(".pd-dashboard-grid")).toHaveCSS("grid-template-columns", /^(\S+ ){5}\S+$/);
	});

	test("the page's own header closes the dialog", async ({ page }) => {
		await page.goto("/pddashboard");
		await page.getByLabel("DialogHeader: your own").check();
		await page.getByTitle("Edit dashboard").click();
		await page.getByTitle("Dashboard settings").click();
		const dialog = page.locator(".pd-dashboard-settings-dialog");
		await expect(dialog).toBeVisible();
		await expect(dialog.locator(".btn-close")).toHaveCount(0);

		await dialog.getByTitle("Close").click();

		await expect(dialog).toBeHidden();
	});

	test("the options restyle the dialog's buttons and icons", async ({ page }) => {
		await page.goto("/pddashboard");
		await page.getByLabel("DialogButtonSize").selectOption("Small");
		await page.getByLabel("Icons on the dialogs' buttons").check();
		await page.getByLabel("RemovePropertyIconCssClass").selectOption("fas fa-trash-alt");
		await page.getByTitle("Edit dashboard").click();
		await page.getByTitle("Dashboard settings").click();

		const dialog = page.locator(".pd-dashboard-settings-dialog");
		const apply = dialog.getByRole("button", { name: "Apply" });
		await expect(apply).toHaveClass(/btn-sm/);
		await expect(apply.locator(".fa-check")).toBeVisible();
		await expect(dialog.getByTitle("Remove property").first().locator(".fa-trash-alt")).toBeVisible();
	});

	test("the demo greys out what the mode ignores", async ({ page }) => {
		await page.goto("/pddashboard");
		await expect(page.locator("#demo-mode")).toHaveText("view mode");
		await expect(page.getByLabel("DisplayModeHeader")).toBeDisabled();

		await page.getByTitle("Edit dashboard").click();
		await expect(page.locator("#demo-mode")).toHaveText("edit mode");
		await expect(page.getByLabel("Clock tile's ShowMaximize")).toBeDisabled();

		await page.getByTitle("Done editing").click();
		await page.getByLabel("Clock tile's ShowMaximize").selectOption("Always");
		await expect(page.locator(".pd-dashboard-tile-toolbar")).toHaveCount(1);
		await page.getByLabel("ShowMaximize", { exact: true }).check();
		await expect(page.locator(".pd-dashboard-tile-toolbar")).toHaveCount(5);
		await page.getByLabel("Clock tile's ShowMaximize").selectOption("Never");
		await expect(page.locator(".pd-dashboard-tile-toolbar")).toHaveCount(4);
	});

	test("property overrides reset in place, and Done closes them", async ({ page }) => {
		await page.goto("/pddashboard");
		await page.getByLabel("AllowViewModePropertyEdit").check();
		await page.getByTitle("Override properties").click();
		const dialog = page.locator(".pd-dashboard-overrides-dialog");
		const theme = dialog.locator("input").first();
		await expect(theme).toHaveValue("light");
		await theme.fill("dark");

		await dialog.getByRole("button", { name: "Reset to Defaults" }).click();
		await expect(theme).toHaveValue("light");

		await dialog.getByRole("button", { name: "Done" }).click();
		await expect(dialog).toBeHidden();
	});
});

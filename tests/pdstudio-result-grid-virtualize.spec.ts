import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor and Monaco.
const expect = baseExpect.configure({ timeout: 15000 });

const clickableRows = (page: Page) => page.locator(".pd-studio-grid tbody tr.pd-studio-grid-clickable");

const rowNumbered = (page: Page, number: number) =>
	clickableRows(page).filter({ has: page.locator("td.pd-studio-grid-rownumber", { hasText: new RegExp(`^${number}$`) }) });

const focusedRowNumber = (page: Page) => page.locator(".pd-studio-grid tbody tr:focus > td.pd-studio-grid-rownumber");

// The demo's 10,000-row SQL example, its rows clickable, with only the rows in view drawn
async function runReadings(page: Page) {
	await page.goto("/pdstudio");
	await expect(page.locator(".pd-studio .monaco-editor").first()).toBeVisible();
	const language = page.getByRole("button", { name: /Language: / });
	await language.click();
	await expect(language).toHaveText(/HTML/);
	await language.click();
	await expect(language).toHaveText(/SQL/);
	await page.getByRole("button", { name: "10,000 readings" }).click();
	await page.locator("#optVirtualize").check();
	await page.locator(".pd-studio button[title^='Execute']").click();
	await expect(rowNumbered(page, 1)).toBeVisible();
	await expect(page.locator(".pd-studio-grid-virtual")).toHaveCount(1);
}

test.describe("PDStudio results with VirtualizeResultRows", () => {
	test("Tab pressed faster than rows are drawn keeps moving down the rows", async ({ page }) => {
		await runReadings(page);
		await rowNumbered(page, 1).focus();

		for (let i = 0; i < 60; i++) {
			await page.keyboard.press("Tab");
		}

		await expect(focusedRowNumber(page)).toHaveText("61");
		await expect(page.locator(".pd-studio-grid tbody tr:focus")).toBeInViewport();
	});

	test("Shift+Tab pressed faster than rows are drawn keeps moving up the rows", async ({ page }) => {
		await runReadings(page);
		await page.locator(".pd-studio-grid").evaluate((grid) => grid.scrollTo(0, grid.scrollHeight));
		await rowNumbered(page, 10000).focus();

		for (let i = 0; i < 60; i++) {
			await page.keyboard.press("Shift+Tab");
		}

		await expect(focusedRowNumber(page)).toHaveText("9940");
	});

	test("Tab on the last row leaves the grid as usual", async ({ page }) => {
		await runReadings(page);
		await page.locator(".pd-studio-grid").evaluate((grid) => grid.scrollTo(0, grid.scrollHeight));
		await rowNumbered(page, 10000).focus();

		await page.keyboard.press("Tab");

		await expect(page.locator(".pd-studio-grid :focus")).toHaveCount(0);
	});
});

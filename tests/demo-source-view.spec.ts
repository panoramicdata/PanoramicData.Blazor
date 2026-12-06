import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor, and the source is fetched from GitHub.
const expect = baseExpect.configure({ timeout: 20000 });

const sourceFiles = (page: Page) =>
	page.locator(".source-files-list .nav-link");

// The first line of the source the visible editor shows.
const shownSource = (page: Page) =>
	page.evaluate(() => {
		type Editor = { getContainerDomNode(): HTMLElement; getValue(): string };
		type Monaco = { editor: { getEditors(): Editor[] } };
		const monaco = (window as unknown as { monaco?: Monaco }).monaco;
		const editor = monaco?.editor
			.getEditors()
			.find((e) => document.body.contains(e.getContainerDomNode()));
		return editor?.getValue().split(/\r?\n/)[0] ?? "";
	});

test.describe("DemoSourceView: a page opened on its Source tab", () => {
	test.describe.configure({ timeout: 90000 });

	test("a direct link to the Source tab shows that page's source", async ({
		page,
	}) => {
		await page.goto("/pdsplitter?tab=source");

		await expect(sourceFiles(page)).toContainText([
			"PDSplitterPage.razor",
			"_Host.cshtml",
		]);
		await expect.poll(() => shownSource(page)).toBe('@page "/pdsplitter"');
	});

	test("going back to a page on its Source tab shows that page's source", async ({
		page,
	}) => {
		await page.goto("/pdform");
		const sourceTab = page.locator(".nav-pills .nav-link", {
			hasText: "Source",
		});

		// The tab is prerendered before Blazor is interactive, so a first click can be lost.
		await expect(async () => {
			await sourceTab.click({ timeout: 2000 });
			await expect(sourceFiles(page).first()).toBeVisible({ timeout: 3000 });
		}).toPass({ timeout: 30000 });
		await page.getByRole("link", { name: "PDSplitter", exact: true }).click();
		await expect(page.getByRole("heading", { name: "PDSplitter" })).toBeVisible();

		await page.goBack();

		await expect(sourceFiles(page).first()).toHaveText("PDFormPage.razor");
		await expect.poll(() => shownSource(page)).toBe('@page "/pdform"');
	});
});

import { test, expect as baseExpect, type Locator, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

// The demo's File menu opens on mouse enter. A real pointer reaches its items through the menu's top edge; a jump
// straight from the button onto an item reads as leaving the drop-down, which closes it.
async function openFileMenu(page: Page): Promise<Locator> {
	await page.goto("/pdtoolbar");
	await page.locator(".pdtoolbardropdown button.dropdown-toggle").first().hover();
	const menu = page.locator(".dropdown-menu.show").first();
	await expect(menu).toBeVisible();
	await menu.hover({ position: { x: 5, y: 2 } });
	return menu;
}

async function openViewMenu(page: Page): Promise<Locator> {
	await page.goto("/pdtoolbar");
	const view = page.locator(".pdtoolbardropdown", { has: page.locator("button.dropdown-toggle", { hasText: "View" }) });
	await view.locator("button.dropdown-toggle").click();
	const menu = view.locator(".dropdown-menu.show");
	await expect(menu).toBeVisible();
	return menu;
}

function parentRow(menu: Locator, text: string): Locator {
	return menu.locator("tr.pddropdownmenuitem-parent", { hasText: text }).first();
}

function submenuOf(row: Locator): Locator {
	return row.locator(":scope > td > .pddropdownsubmenu");
}

// Visible to Playwright is not enough: a menu that clips its content still reports a clipped submenu as visible
async function isDrawnOnTop(submenu: Locator): Promise<boolean> {
	return submenu.evaluate((element) => {
		const row = element.querySelector("tr.pddropdownmenuitem")!.getBoundingClientRect();
		const hit = document.elementFromPoint(row.x + row.width / 2, row.y + row.height / 2);
		return !!hit && element.contains(hit);
	});
}

// Rendered width against the width its text needs, unrounded: scrollWidth rounds, so a part cut by a fraction of a
// pixel, which still shows an ellipsis, would pass
async function partWidths(row: Locator, selector: string) {
	return row.locator(selector).evaluate((part) => {
		const range = document.createRange();
		range.selectNodeContents(part);
		return { shown: part.getBoundingClientRect().width, needed: range.getBoundingClientRect().width };
	});
}

test.describe("PDToolbarDropdown submenus", () => {
	test("Hovering Recent Files opens its submenu beside the File menu", async ({ page }) => {
		const menu = await openFileMenu(page);
		const recent = parentRow(menu, "Recent Files");

		await recent.hover();
		const submenu = submenuOf(recent);
		await expect(submenu).toBeVisible();

		const rowBox = (await recent.boundingBox())!;
		const submenuBox = (await submenu.boundingBox())!;
		expect(submenuBox.x).toBeGreaterThanOrEqual(rowBox.x + rowBox.width - 2);
		expect(await isDrawnOnTop(submenu)).toBe(true);
	});

	test("The submenu stays open while the pointer crosses another item", async ({ page }) => {
		const menu = await openFileMenu(page);
		const recent = parentRow(menu, "Recent Files");
		await recent.hover();
		const submenu = submenuOf(recent);
		await expect(submenu).toBeVisible();

		await menu.locator("tr.pddropdownmenuitem", { hasText: "Save As" }).hover();
		await submenu.locator("tr.pddropdownmenuitem", { hasText: "/Reports/" }).hover();

		await page.waitForTimeout(500);
		await expect(submenu).toBeVisible();
	});

	test("Clicking Recent Files keeps the File menu open", async ({ page }) => {
		const menu = await openFileMenu(page);
		const recent = parentRow(menu, "Recent Files");

		await recent.click();

		await page.waitForTimeout(300);
		await expect(menu).toBeVisible();
		await expect(submenuOf(recent)).toBeVisible();
	});

	test("Choosing a recent file closes the menu and reports its key", async ({ page }) => {
		const menu = await openFileMenu(page);
		const recent = parentRow(menu, "Recent Files");
		await recent.hover();

		await submenuOf(recent).locator("tr.pddropdownmenuitem", { hasText: "/Reports/" }).click();

		await expect(page.locator(".dropdown-menu.show")).toHaveCount(0);
		await expect(page.locator(".event-view")).toContainText("recent:/Reports/Monthly/Customers/Summary.docx");
	});

	test("A long path keeps its file name whole and shortens the folders between", async ({ page }) => {
		const menu = await openFileMenu(page);
		const recent = parentRow(menu, "Recent Files");
		await recent.hover();
		const longPath =
			"D:\\Source\\PanoramicData.Blazor\\PanoramicData.Blazor.Demo\\Pages\\Documentation\\Examples\\PDToolbarSubmenuExample.razor";
		const row = submenuOf(recent).locator("tr.pddropdownmenuitem", { hasText: "PDToolbarSubmenuExample" });
		await expect(row).toBeVisible();

		const end = await partWidths(row, ".pddropdownmenuitem-path-end");
		const middle = await partWidths(row, ".pddropdownmenuitem-path-middle");
		expect(end.shown).toBeGreaterThanOrEqual(end.needed - 0.1);
		expect(middle.shown).toBeLessThan(middle.needed);
		await expect(row).toHaveAttribute("title", longPath);
	});

	test("A submenu opens to the left at the right edge of the window", async ({ page }) => {
		const menu = await openViewMenu(page);
		const zoom = parentRow(menu, "Zoom");

		await zoom.hover();
		const submenu = submenuOf(zoom);
		await expect(submenu).toBeVisible();

		await expect(submenu).toHaveClass(/pddropdownsubmenu-start/);
		const box = (await submenu.boundingBox())!;
		expect(box.x + box.width).toBeLessThanOrEqual(page.viewportSize()!.width);

		// Beside the menu, not over it
		const rowBox = (await zoom.boundingBox())!;
		expect(box.x + box.width).toBeLessThanOrEqual(rowBox.x + 2);
		expect(await isDrawnOnTop(submenu)).toBe(true);
	});

	test("A second-level submenu opens from the first", async ({ page }) => {
		const menu = await openViewMenu(page);
		const zoom = parentRow(menu, "Zoom");
		await zoom.hover();
		const preset = parentRow(submenuOf(zoom), "Preset");
		await preset.hover();

		await submenuOf(preset).locator("tr.pddropdownmenuitem", { hasText: "200%" }).click();

		await expect(page.locator(".event-view")).toContainText("zoom-200");
	});

	test("At the right-hand edge a second level keeps opening to the left, clear of the menu", async ({ page }) => {
		const menu = await openViewMenu(page);
		const zoom = parentRow(menu, "Zoom");
		await zoom.hover();
		const preset = parentRow(submenuOf(zoom), "Preset");
		await preset.hover();
		const presetSubmenu = submenuOf(preset);
		await expect(presetSubmenu).toBeVisible();

		const box = (await presetSubmenu.boundingBox())!;
		const zoomBox = (await submenuOf(zoom).boundingBox())!;
		expect(box.x + box.width).toBeLessThanOrEqual(zoomBox.x + 2);
		expect(await isDrawnOnTop(presetSubmenu)).toBe(true);
	});

	test("Escape in a second-level submenu closes the menu without errors", async ({ page }) => {
		const errors: string[] = [];
		page.on("pageerror", (error) => errors.push(error.message));
		const menu = await openViewMenu(page);
		const zoom = parentRow(menu, "Zoom");
		await zoom.hover();
		await parentRow(submenuOf(zoom), "Preset").click();

		await page.keyboard.press("Escape");

		await expect(page.locator(".dropdown-menu.show")).toHaveCount(0);
		expect(errors).toEqual([]);
	});

	test("With room on neither side a submenu stays in the window and keeps file names whole", async ({ page }) => {
		await page.setViewportSize({ width: 1024, height: 768 });
		const menu = await openFileMenu(page);
		const recent = parentRow(menu, "Recent Files");
		await recent.hover();
		const submenu = submenuOf(recent);
		await expect(submenu).toBeVisible();

		const box = (await submenu.boundingBox())!;
		expect(box.x).toBeGreaterThanOrEqual(0);
		expect(box.x + box.width).toBeLessThanOrEqual(1024);
		const row = submenu.locator("tr.pddropdownmenuitem", { hasText: "PDToolbarSubmenuExample" });
		const end = await partWidths(row, ".pddropdownmenuitem-path-end");
		expect(end.shown).toBeGreaterThanOrEqual(end.needed - 0.1);
	});

	test("A greyed parent opens nothing", async ({ page }) => {
		const menu = await openViewMenu(page);
		const panels = parentRow(menu, "Panels");

		await expect(panels).toHaveClass(/disabled/);
		await expect(panels).toHaveAttribute("title", "No panels to show");
		await expect(panels.locator(".pddropdownsubmenu")).toHaveCount(0);
	});
});

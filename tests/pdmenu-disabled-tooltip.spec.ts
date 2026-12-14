import { test, expect as baseExpect, type Locator } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

// A browser shows a title only for the element under the pointer, so a disabled item with a tooltip must be the one hit
async function hitAtCentre(row: Locator) {
	return row.evaluate((element) => {
		const box = element.getBoundingClientRect();
		const hit = document.elementFromPoint(box.x + 20, box.y + box.height / 2);
		const style = getComputedStyle(element);
		return {
			hitsTheRow: !!hit && element.contains(hit),
			title: hit?.closest("[title]")?.getAttribute("title") ?? null,
			pointerEvents: style.pointerEvents,
			cursor: style.cursor,
		};
	});
}

test.describe("Disabled menu items with a tooltip", () => {
	test("PDContextMenu: the disabled item with a tooltip takes the pointer, without looking hovered", async ({ page }) => {
		await page.goto("/pdcontextmenu");
		await page.locator(".demo-context-area").first().click({ button: "right", position: { x: 20, y: 20 } });
		const menu = page.locator(".pdcontextmenu").first();
		await expect(menu).toBeVisible();

		// The demo disables an item each time the menu opens, with a tooltip saying why
		const disabled = menu.locator(".pdcontextmenuitem.disabled[title]");
		expect(await hitAtCentre(disabled)).toEqual({
			hitsTheRow: true,
			title: "Not available this time: open the menu again for another choice",
			pointerEvents: "auto",
			cursor: "default",
		});

		await disabled.hover();
		const menuBackground = await menu.evaluate((element) => getComputedStyle(element).backgroundColor);
		await expect(disabled).toHaveCSS("background-color", menuBackground);
	});

	test("PDContextMenu: a disabled item without a tooltip still takes no pointer", async ({ page }) => {
		await page.goto("/pdcontextmenu");
		await page.locator(".demo-context-area").first().click({ button: "right", position: { x: 20, y: 20 } });
		const menu = page.locator(".pdcontextmenu").first();
		await expect(menu).toBeVisible();

		// The demo's one disabled item, as it would be without its tooltip
		const disabled = menu.locator(".pdcontextmenuitem.disabled");
		await disabled.evaluate((element) => element.removeAttribute("title"));
		const result = await hitAtCentre(disabled);
		expect(result.hitsTheRow).toBe(false);
		expect(result.pointerEvents).toBe("none");
	});

	test("PDToolbarDropdown: the disabled item with a tooltip takes the pointer", async ({ page }) => {
		await page.goto("/pdtoolbar");

		// The demo's File menu opens on mouse enter; its Save item is disabled, with a tooltip
		await page.locator(".pdtoolbardropdown button.dropdown-toggle").first().hover();
		const save = page.locator(".dropdown-menu.show tr.pddropdownmenuitem.disabled");
		await expect(save).toBeVisible();

		expect(await hitAtCentre(save)).toEqual({
			hitsTheRow: true,
			title: "Nothing to save yet",
			pointerEvents: "auto",
			cursor: "default",
		});
	});
});

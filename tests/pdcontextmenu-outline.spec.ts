import { test, expect as baseExpect, type Locator, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

const looks = ["Default", "Gear Pop-up", "Soft Shadow", "Large Corners"];
const backgrounds = ["Light", "Dark"];

// The width of each row's own side edges: none, as the menu draws the outline, whatever a row's state
async function rowSideEdges(menu: Locator) {
	return new Set(await menu.locator(":scope > *").evaluateAll((rows) =>
		rows.map((row) => {
			const style = getComputedStyle(row);
			return `${style.borderLeftWidth} ${style.borderRightWidth}`;
		})));
}

async function outline(menu: Locator) {
	return menu.evaluate((element) => {
		const style = getComputedStyle(element);
		return {
			edges: [style.borderTopWidth, style.borderRightWidth, style.borderBottomWidth, style.borderLeftWidth].join(" "),
			colours: new Set([style.borderTopColor, style.borderRightColor, style.borderBottomColor, style.borderLeftColor]).size,
			colour: style.borderLeftColor,
			radius: style.borderTopLeftRadius,
			shadow: style.boxShadow,
			background: style.backgroundColor,
		};
	});
}

async function openLook(page: Page, look: string, background: string) {
	await page.goto("/pdcontextmenu");
	const options = page.locator(".demo-look-options");
	await options.getByRole("button", { name: look, exact: true }).click();
	await options.getByRole("button", { name: background, exact: true }).click();
	await expect(page.locator(".demo-look")).toHaveAttribute("data-bs-theme", background.toLowerCase());
	await page.locator(".demo-look-area").click({ button: "right", position: { x: 20, y: 20 } });
	const menu = page.locator(".demo-look .pdcontextmenu");
	await expect(menu).toBeVisible();
	return menu;
}

test.describe("PDContextMenu outline", () => {
	for (const look of looks) {
		for (const background of backgrounds) {
			test(`${look} on ${background}: one outline, unbroken at a disabled row under the pointer`, async ({ page }) => {
				const menu = await openLook(page, look, background);

				// The demo disables an item each time the menu opens, with a tooltip, so the item takes the pointer: move to it
				const box = (await menu.locator(".pdcontextmenuitem.disabled").first().boundingBox())!;
				await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);

				const style = await outline(menu);
				expect(style.edges).toBe("1px 1px 1px 1px");
				expect(style.colours).toBe(1);
				expect(await rowSideEdges(menu)).toEqual(new Set(["0px 0px"]));
			});
		}
	}

	for (const colorScheme of ["light", "dark"] as const) {
		test(`a menu with nothing set looks as before on a ${colorScheme} page`, async ({ page }) => {
			await page.emulateMedia({ colorScheme });
			await page.goto("/pdcontextmenu");
			await page.locator(".demo-context-area").first().click({ button: "right", position: { x: 20, y: 20 } });
			const menu = page.locator(".pdcontextmenu").first();
			await expect(menu).toBeVisible();

			expect(await outline(menu)).toEqual({
				edges: "1px 1px 1px 1px",
				colours: 1,
				colour: colorScheme === "light" ? "rgba(0, 0, 0, 0.125)" : "rgba(255, 255, 255, 0.15)",
				radius: "4px",
				shadow: "none",
				background: colorScheme === "light" ? "rgb(255, 255, 255)" : "rgb(43, 47, 51)",
			});
			expect(await rowSideEdges(menu)).toEqual(new Set(["0px 0px"]));
		});
	}
});

import { test, expect as baseExpect, type Locator } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

async function box(locator: Locator) {
	await expect(locator).toBeVisible();
	return (await locator.boundingBox())!;
}

const middle = (area: { y: number; height: number }) => area.y + area.height / 2;

test.describe("PDWidget header actions", () => {
	test("share the row and spacing of the widget's own buttons", async ({ page }) => {
		await page.goto("/pdwidget");
		const widget = page.locator("#header-actions-demo");
		const pin = await box(widget.getByTitle("Pin"));
		const exportButton = await box(widget.getByTitle("Export"));
		const edit = await box(widget.getByTitle("Edit widget"));

		expect(middle(pin)).toBeCloseTo(middle(edit), 0);
		expect(middle(exportButton)).toBeCloseTo(middle(edit), 0);
		expect(exportButton.x - (pin.x + pin.width)).toBeCloseTo(edit.x - (exportButton.x + exportButton.width), 0);
	});

	for (const editing of [false, true]) {
		test(`stay clear of the dashboard's tile buttons ${editing ? "in edit mode" : "in view mode"}`, async ({ page }) => {
			await page.goto("/pddashboard");
			await page.getByLabel("ShowMaximize", { exact: true }).check();
			if (editing) {
				await page.getByTitle("Edit dashboard").click();
			}

			const tile = page.locator(".pd-dashboard-tile", { has: page.getByTitle("Check now") });
			const action = await box(tile.getByTitle("Check now"));
			const buttons = await box(tile.locator(".pd-dashboard-tile-toolbar"));

			await expect(tile.locator(".pd-dashboard-tile-toolbar button")).toHaveCount(editing ? 2 : 1);
			expect(action.x + action.width).toBeLessThanOrEqual(buttons.x);

			// Every button in the corner is on one line, whichever component draws it
			const corner = [...await tile.locator(".pd-dashboard-tile-toolbar button").all(), ...await tile.locator(".pd-widget-configure").all()];
			for (const button of corner) {
				expect(Math.abs(middle(await box(button)) - middle(action))).toBeLessThanOrEqual(0.5);
			}

			// The pointer reaches the host's button: nothing is drawn over it
			await tile.getByTitle("Check now").click();
			await expect(page.getByText("CheckNow").first()).toBeVisible();
		});
	}
});

import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

const movingKeys = ["ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "PageUp", "PageDown", "Home", "End"];

async function openFaders(page: Page) {
	await page.goto("/pdfader", { waitUntil: "commit", timeout: 90000 });
	const fader = page.locator("#fader-horizontal-examples").getByRole("slider", { name: "Horizontal" });
	await fader.waitFor({ timeout: 90000 });
	await fader.scrollIntoViewIfNeeded();
	return fader;
}

test.describe("PDFader: horizontal orientation (#456)", () => {
	test.describe.configure({ timeout: 180000 });

	test("a horizontal fader is a horizontal slider, and its keys move it without scrolling", async ({ page }) => {
		const fader = await openFaders(page);
		await expect(fader).toHaveAttribute("aria-orientation", "horizontal");
		const box = (await fader.boundingBox())!;
		expect(box.width).toBeGreaterThan(box.height);

		// The fader is prerendered before Blazor is interactive, so a first key can be lost.
		await expect(async () => {
			await fader.focus();
			await fader.press("Home");
			await expect(fader).toHaveAttribute("aria-valuenow", "-10", { timeout: 2000 });
		}).toPass({ timeout: 90000 });
		await expect.poll(() => page.locator("#fader-horizontal-examples .pd-fader").first()
			.evaluate((element) => "_pdFaderKeys" in element)).toBe(true);

		await fader.press("ArrowRight");
		await expect(fader).toHaveAttribute("aria-valuenow", "-9");
		await fader.press("End");
		await expect(fader).toHaveAttribute("aria-valuenow", "10");
		await fader.press("ArrowLeft");
		await expect(fader).toHaveAttribute("aria-valuenow", "9");

		await page.evaluate(() => {
			const seen: [string, boolean][] = [];
			(window as unknown as { seenKeys: typeof seen }).seenKeys = seen;
			document.addEventListener("keydown", (event) => seen.push([event.key, event.defaultPrevented]));
		});
		for (const key of movingKeys) {
			await fader.press(key);
		}
		await fader.press("Tab");

		const seen = await page.evaluate(() => (window as unknown as { seenKeys: [string, boolean][] }).seenKeys);
		expect(seen).toEqual([...movingKeys.map((key) => [key, true]), ["Tab", false]]);
		await expect(fader).not.toBeFocused();
	});

	test("dragging a horizontal fader's grip to the right raises it, and the grip follows the pointer", async ({ page }) => {
		const fader = await openFaders(page);
		await expect(async () => {
			await fader.focus();
			await fader.press("Home");
			await expect(fader).toHaveAttribute("aria-valuenow", "-10", { timeout: 2000 });
		}).toPass({ timeout: 90000 });

		// The grip starts at the left end; drag it half the travel (130 px on a 150 px fader) to the right
		const box = (await fader.boundingBox())!;
		const y = box.y + (box.height / 2);
		await page.mouse.move(box.x + 10, y);
		await page.mouse.down();
		await page.mouse.move(box.x + 40, y, { steps: 5 });
		await page.mouse.move(box.x + 75, y, { steps: 5 });
		await page.mouse.up();

		await expect(fader).toHaveAttribute("aria-valuenow", "0");
		const grip = fader.locator("rect[rx]");
		const gripBox = (await grip.boundingBox())!;
		expect(Math.abs((gripBox.x + (gripBox.width / 2)) - (box.x + 75))).toBeLessThan(2);
	});

	test("a fader without the keyboard enabled is not a tab stop and ignores keys", async ({ page }) => {
		await page.goto("/pdfader", { waitUntil: "commit", timeout: 90000 });
		const enabled = page.getByRole("slider", { name: "Left", exact: true });
		const fader = page.getByRole("slider", { name: "Right", exact: true });
		await fader.waitFor({ timeout: 90000 });
		await expect(fader).toHaveAttribute("aria-orientation", "vertical");
		await expect(fader).not.toHaveAttribute("tabindex", /.*/);

		// Once the page is interactive (the keyboard-enabled fader answers), a key at the other fader changes nothing
		await expect(async () => {
			await enabled.focus();
			await enabled.press("Home");
			await expect(enabled).toHaveAttribute("aria-valuenow", "-10", { timeout: 2000 });
		}).toPass({ timeout: 90000 });
		await enabled.press("End");
		await expect(fader).toHaveAttribute("aria-valuenow", "10");
		await fader.focus();
		await expect(fader).not.toBeFocused();
		await fader.dispatchEvent("keydown", { key: "Home" });
		await page.waitForTimeout(1000);
		await expect(fader).toHaveAttribute("aria-valuenow", "10");
	});

	test("a vertical fader is a vertical slider that the up arrow raises", async ({ page }) => {
		await page.goto("/pdfader", { waitUntil: "commit", timeout: 90000 });
		const fader = page.getByRole("slider", { name: "Left", exact: true });
		await fader.waitFor({ timeout: 90000 });
		await expect(fader).toHaveAttribute("aria-orientation", "vertical");
		await expect(async () => {
			await fader.focus();
			await fader.press("Home");
			await expect(fader).toHaveAttribute("aria-valuenow", "-10", { timeout: 2000 });
		}).toPass({ timeout: 90000 });
		await fader.press("ArrowUp");
		await expect(fader).toHaveAttribute("aria-valuenow", "-9");
	});
});

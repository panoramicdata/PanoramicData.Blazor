import { test, expect as baseExpect, type Locator, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

// Opens a colour picker, retrying because the button is prerendered before Blazor is interactive
async function openPicker(picker: Locator) {
	const popup = picker.locator(".pd-color-picker-popup");
	await expect(async () => {
		if (!(await popup.isVisible())) {
			await picker.locator(".pd-color-picker-button").click();
		}
		await expect(popup).toBeVisible({ timeout: 2000 });
		await expect(popup).toHaveCSS("position", "fixed", { timeout: 2000 });
	}).toPass({ timeout: 120000 });
	return popup;
}

// Whether every corner of the element is what the page shows at that point, so nothing clips or covers it
async function isFullyShown(page: Page, element: Locator) {
	return element.evaluate((popup) => {
		const rect = popup.getBoundingClientRect();
		const inset = 3;
		const corners = [
			[rect.left + inset, rect.top + inset],
			[rect.right - inset, rect.top + inset],
			[rect.left + inset, rect.bottom - inset],
			[rect.right - inset, rect.bottom - inset],
		];
		return corners.every(([x, y]) => popup.contains(document.elementFromPoint(x, y)));
	});
}

// The mixing desk page is slow to prerender (tens of seconds on a cold server), so wait for the document to arrive
// rather than for its load event
async function openDesk(page: Page) {
	await page.goto("/pdmixingdesk", { waitUntil: "commit", timeout: 90000 });
	// The page streams in, so wait for every strip before measuring the desk
	await expect(page.locator(".demo-popup-desk .pd-color-picker-container")).toHaveCount(16, { timeout: 90000 });
}

test.describe("PDMixingDesk: popups inside a scrolling desk (#455)", () => {
	test.use({ viewport: { width: 1200, height: 900 } });
	test.describe.configure({ timeout: 300000 });

	test("the last strip's colour picker opens in full, to the left, and the desk still scrolls", async ({ page }) => {
		await openDesk(page);
		const desk = page.locator(".demo-popup-desk");
		await desk.scrollIntoViewIfNeeded();

		await expect(desk).toHaveCSS("overflow-x", "auto");
		const scrolls = await desk.evaluate((element) => element.scrollWidth > element.clientWidth);
		expect(scrolls).toBe(true);

		await desk.evaluate((element) => { element.scrollLeft = element.scrollWidth; });
		const picker = desk.locator(".pd-color-picker-container").last();
		const popup = await openPicker(picker);

		const box = (await popup.boundingBox())!;
		const anchor = (await picker.boundingBox())!;
		const viewport = page.viewportSize()!;
		expect(box.x).toBeGreaterThanOrEqual(0);
		expect(box.x + box.width).toBeLessThanOrEqual(viewport.width);
		expect(box.y + box.height).toBeLessThanOrEqual(viewport.height);
		// There is no room to the right of the last strip, so it lines up with the picker's right edge instead
		expect(Math.abs(box.x + box.width - (anchor.x + anchor.width))).toBeLessThan(1);
		expect(await isFullyShown(page, popup)).toBe(true);
	});

	test("the first strip's colour picker opens where it always has, below the picker and aligned to it", async ({ page }) => {
		await openDesk(page);
		const desk = page.locator(".demo-popup-desk");
		await desk.scrollIntoViewIfNeeded();
		const picker = desk.locator(".pd-color-picker-container").first();
		const popup = await openPicker(picker);

		const box = (await popup.boundingBox())!;
		const anchor = (await picker.boundingBox())!;
		const gap = await popup.evaluate((element) => parseFloat(getComputedStyle(element).marginTop));
		expect(Math.abs(box.x - anchor.x)).toBeLessThan(1);
		expect(Math.abs(box.y - (anchor.y + anchor.height + gap))).toBeLessThan(1);
		expect(await isFullyShown(page, popup)).toBe(true);
	});

	for (const height of [450, 260]) {
		test(`in a ${height} px high window the popup stays on screen with its buttons reachable`, async ({ page }) => {
			await page.setViewportSize({ width: 1200, height });
			await openDesk(page);
			const desk = page.locator(".demo-popup-desk");
			await desk.scrollIntoViewIfNeeded();
			const picker = desk.locator(".pd-color-picker-container").first();
			const popup = await openPicker(picker);

			const box = (await popup.boundingBox())!;
			expect(box.y).toBeGreaterThanOrEqual(0);
			expect(box.y + box.height).toBeLessThanOrEqual(height);
			expect(await isFullyShown(page, popup)).toBe(true);

			// When the popup is taller than the window it scrolls inside itself
			const ok = popup.getByRole("button", { name: "OK" });
			await ok.scrollIntoViewIfNeeded();
			const okBox = (await ok.boundingBox())!;
			expect(okBox.y).toBeGreaterThanOrEqual(box.y);
			expect(okBox.y + okBox.height).toBeLessThanOrEqual(box.y + box.height + 1);
		});
	}

	for (const style of ["transform: translate(30px, 40px)", "transform: scale(0.8)", "filter: blur(0px)"]) {
		test(`inside an ancestor with ${style} the popup still opens below the picker`, async ({ page }) => {
			await openDesk(page);
			const desk = page.locator(".demo-popup-desk");
			// A style sheet rule, as Blazor may replace the desk's elements while the page becomes interactive
			await page.addStyleTag({ content: `*:has(> .demo-popup-desk) { ${style}; transform-origin: 0 0; }` });
			await desk.scrollIntoViewIfNeeded();
			const picker = desk.locator(".pd-color-picker-container").first();
			const popup = await openPicker(picker);

			const box = (await popup.boundingBox())!;
			const anchor = (await picker.boundingBox())!;
			// The margin is drawn at the ancestor's scale, as everything else inside it is
			const scale = anchor.height / (await picker.evaluate((element) => (element as HTMLElement).offsetHeight));
			const gap = scale * await popup.evaluate((element) => parseFloat(getComputedStyle(element).marginTop));
			expect(Math.abs(box.x - anchor.x)).toBeLessThan(1);
			expect(Math.abs(box.y - (anchor.y + anchor.height + gap))).toBeLessThan(1);
		});
	}

	test("a popup taller than the window keeps its own scroll position while it is scrolled", async ({ page }) => {
		await page.setViewportSize({ width: 1200, height: 260 });
		await openDesk(page);
		const desk = page.locator(".demo-popup-desk");
		await desk.scrollIntoViewIfNeeded();
		const picker = desk.locator(".pd-color-picker-container").first();
		const popup = await openPicker(picker);
		await expect(popup).toHaveCSS("overflow-y", "auto");

		const box = (await popup.boundingBox())!;
		await page.mouse.move(box.x + (box.width / 2), box.y + (box.height / 2));
		await page.mouse.wheel(0, 120);
		await page.waitForTimeout(500);
		const scrollTop = await popup.evaluate((element) => element.scrollTop);
		expect(scrollTop).toBeGreaterThan(0);
	});

	test("an open popup follows its picker as the desk scrolls", async ({ page }) => {
		await openDesk(page);
		const desk = page.locator(".demo-popup-desk");
		await desk.scrollIntoViewIfNeeded();
		const picker = desk.locator(".pd-color-picker-container").nth(1);
		const popup = await openPicker(picker);

		await desk.evaluate((element) => { element.scrollLeft = 40; });
		await expect.poll(async () => {
			const box = (await popup.boundingBox())!;
			const anchor = (await picker.boundingBox())!;
			return Math.round(box.x - anchor.x);
		}).toBe(0);
	});
});

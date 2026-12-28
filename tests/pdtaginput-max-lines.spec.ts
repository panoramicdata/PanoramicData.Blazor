import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

// The Many Tags demo: six long column names in a 250px box, without MaxLines and with it at 1
const unlimitedBox = (page: Page) => page.locator(".pd-taginput-demo-columns .pd-taginput").nth(0);
const box = (page: Page) => page.locator(".pd-taginput-demo-columns .pd-taginput").nth(1);
const control = (page: Page) => box(page).locator(".pd-taginput-control");
const count = (page: Page) => box(page).locator(".pd-taginput-more");
const input = (page: Page) => box(page).locator(".pd-taginput-input");
const listed = (page: Page) => box(page).locator(".pd-taginput-all li");
const shownTags = (page: Page) => box(page).locator(".pd-taginput-tag:visible");
const focusedName = (page: Page) => page.evaluate(() => document.activeElement?.getAttribute("aria-label"));

async function open(page: Page) {
	await page.goto("/pdtaginput");
	await expect(count(page)).toHaveAttribute("data-count", "5");
}

const heightOf = (page: Page) => control(page).evaluate((element: HTMLElement) => element.offsetHeight);

test.describe("PDTagInput with MaxLines", () => {
	test("keeps to one line, with the typing space on it", async ({ page }) => {
		await open(page);

		const unlimited = await unlimitedBox(page).locator(".pd-taginput-control").evaluate((e: HTMLElement) => e.offsetHeight);
		expect(await heightOf(page)).toBeLessThan(unlimited / 3);
		await expect(shownTags(page)).toHaveCount(1);
		const [whole, tag, more, typing] = await Promise.all([control(page), shownTags(page), count(page), input(page)].map((part) => part.boundingBox()));
		expect(tag!.x + tag!.width).toBeLessThanOrEqual(more!.x);
		expect(more!.x + more!.width).toBeLessThanOrEqual(typing!.x);
		expect(typing!.width).toBeGreaterThan(50);
		expect(typing!.x + typing!.width).toBeLessThanOrEqual(whole!.x + whole!.width);
	});

	test("shows more tags as there is more room, and no count once all fit", async ({ page }) => {
		await open(page);

		await page.selectOption("#tagDemoWidth", { label: "900 px" });
		await expect(count(page)).toHaveAttribute("data-count", "2");
		await expect(shownTags(page)).toHaveCount(4);

		await page.selectOption("#tagDemoMaxLines", "2");
		await expect(count(page)).toBeHidden();
		await expect(shownTags(page)).toHaveCount(6);

		await page.selectOption("#tagDemoWidth", { label: "250 px" });
		await expect(count(page)).toHaveAttribute("data-count", "5");

		await page.selectOption("#tagDemoMaxLines", "0");
		await expect(shownTags(page)).toHaveCount(6);
		await expect(count(page)).toHaveCount(0);
	});

	test("keeps as much typing space as the host asks for", async ({ page }) => {
		await open(page);
		await page.addStyleTag({ content: ".pd-taginput-demo-columns { --pd-taginput-input-min-width: 300px; }" });

		await page.selectOption("#tagDemoWidth", { label: "900 px" });

		await expect(count(page)).toHaveAttribute("data-count", "4");
		expect((await input(page).boundingBox())!.width).toBeGreaterThanOrEqual(300);
	});

	test("hides no tag to keep typing space once nothing can be added", async ({ page }) => {
		await open(page);
		await page.selectOption("#tagDemoWidth", { label: "900 px" });
		await page.selectOption("#tagDemoMaxLines", "2");

		for (const name of ["AccessPointUptime", "ClientsOnline", "NoiseFloor", "PacketLossPercent"]) {
			await input(page).fill(name);
			await input(page).press("Enter");
			await expect(box(page).getByTitle(name)).toHaveCount(1);
		}

		await expect(shownTags(page)).toHaveCount(10);
		await expect(count(page)).toBeHidden();
	});

	test("never changes height as the page loads, or as tags come and go", async ({ page }) => {
		await page.addInitScript(() => {
			const heights = new Set<number>();
			Object.assign(window, { heights });
			const sample = () => {
				const element = document.querySelectorAll<HTMLElement>(".pd-taginput-demo-columns .pd-taginput-control")[1];
				if (element) {
					heights.add(element.offsetHeight);
				}

				requestAnimationFrame(sample);
			};
			requestAnimationFrame(sample);
		});
		await open(page);

		await input(page).fill("NoiseFloor");
		await input(page).press("Enter");
		await expect(count(page)).toHaveAttribute("data-count", "6");
		await count(page).click();
		await expect.poll(() => focusedName(page)).toBe("Remove PerClientBandwidthLimitDown");
		await page.keyboard.press("Delete");
		await expect(count(page)).toHaveAttribute("data-count", "5");

		expect(await page.evaluate(() => [...(window as unknown as { heights: Set<number> }).heights])).toHaveLength(1);
	});

	test("lists every tag from the keyboard, moves through them and removes them", async ({ page }) => {
		await open(page);
		await input(page).focus();
		await page.keyboard.press("ArrowLeft");
		await expect(count(page)).toBeFocused();

		await page.keyboard.press("ArrowDown");
		await expect(listed(page)).toHaveCount(6);
		await expect.poll(() => focusedName(page)).toBe("Remove PerClientBandwidthLimitDown");
		await page.keyboard.press("ArrowDown");
		expect(await focusedName(page)).toBe("Remove PerClientBandwidthLimitUp");
		await page.keyboard.press("End");
		expect(await focusedName(page)).toBe("Remove SignalToNoiseRatio");
		await page.keyboard.press("Home");
		expect(await focusedName(page)).toBe("Remove PerClientBandwidthLimitDown");

		await page.keyboard.press("Delete");
		await expect(listed(page)).toHaveCount(5);
		await expect.poll(() => focusedName(page)).toBe("Remove PerClientBandwidthLimitUp");

		await page.keyboard.press("Escape");
		await expect(listed(page)).toHaveCount(0);
		await expect(count(page)).toBeFocused();
		await page.keyboard.press("ArrowRight");
		await expect(input(page)).toBeFocused();
	});

	test("Backspace opens the list at the last tag, held down or not, and a second press removes it", async ({ page }) => {
		await open(page);
		await input(page).focus();

		for (let i = 0; i < 6; i++) {
			await page.keyboard.down("Backspace");
			await page.waitForTimeout(50);
		}

		await page.keyboard.up("Backspace");
		await expect(listed(page)).toHaveCount(6);
		await expect.poll(() => focusedName(page)).toBe("Remove SignalToNoiseRatio");

		await page.keyboard.press("Backspace");
		await expect(listed(page)).toHaveCount(5);

		await page.keyboard.press("Escape");
		await expect(listed(page)).toHaveCount(0);
		await expect(input(page)).toBeFocused();
		await expect(box(page).locator(".pd-taginput-dropdown")).toHaveCount(0);
	});

	test("a key pressed before the server has answered the last one goes where it should", async ({ page }) => {
		// Everything sent to the server waits a fifth of a second
		await page.addInitScript(() => {
			const send = WebSocket.prototype.send;
			WebSocket.prototype.send = function (this: WebSocket, data: Parameters<typeof send>[0]) {
				setTimeout(() => this.readyState === WebSocket.OPEN && send.call(this, data), 200);
			};
		});
		await open(page);
		await count(page).click();
		await expect.poll(() => focusedName(page)).toBe("Remove PerClientBandwidthLimitDown");

		await page.keyboard.press("End");
		await page.keyboard.press("Delete");
		expect(await focusedName(page)).toBe("Remove ChannelUtilization");
		await expect(listed(page)).toHaveCount(5);

		await page.keyboard.press("Home");
		await page.keyboard.press("Delete");
		await page.keyboard.press("Escape");
		await expect(listed(page)).toHaveCount(0);
		await expect(count(page)).toBeFocused();

		// Gone before the list opens, so the list does not take the focus back
		await count(page).click();
		await page.locator("#tagDemoWidth").focus();
		await page.waitForTimeout(600);
		await expect(listed(page)).toHaveCount(0);
		await expect(page.locator("#tagDemoWidth")).toBeFocused();
	});

	test("choosing something else closes the list", async ({ page }) => {
		await open(page);
		await count(page).click();
		await expect(listed(page)).toHaveCount(6);

		await page.locator("h1").first().click();
		await expect(listed(page)).toHaveCount(0);

		await count(page).click();
		await expect.poll(() => focusedName(page)).toBe("Remove PerClientBandwidthLimitDown");
		await page.keyboard.press("Tab");
		await expect(listed(page)).toHaveCount(0);
	});

	test("measures itself when a hidden box is shown", async ({ page }) => {
		await open(page);
		const area = page.locator(".pd-taginput-demo-columns");

		await area.evaluate((element: HTMLElement) => element.style.setProperty("display", "none"));
		await page.selectOption("#tagDemoWidth", { label: "900 px" });
		await area.evaluate((element: HTMLElement) => element.style.removeProperty("display"));

		await expect(count(page)).toHaveAttribute("data-count", "2");
	});

	test("lists the tags of a read-only box, with nothing to remove", async ({ page }) => {
		await open(page);
		await page.locator("#tagDemoReadOnly").check();
		await expect(input(page)).toHaveCount(0);

		await count(page).click();

		await expect(listed(page)).toHaveCount(6);
		await expect(listed(page).getByRole("button")).toHaveCount(0);
		await expect(box(page).locator(".pd-taginput-all")).toBeFocused();
		await page.keyboard.press("Escape");
		await expect(listed(page)).toHaveCount(0);
	});
});

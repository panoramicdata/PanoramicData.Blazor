import { test, expect, type Locator, type Page } from "@playwright/test";

// On a slow connection a pointer can lift, or leave the timeline, before the server has handled its press.
// bUnit has no pointer capture, so this runs in a browser, with messages to the server held back.

const latency = 300;

type DelayedWindow = { messageDelay: number };

// init script: holds back each message to the server for as long as window.messageDelay says, if it says so
function delayMessagesToServer() {
	const delayed = window as unknown as DelayedWindow;
	delayed.messageDelay = 0;
	const send = WebSocket.prototype.send;
	WebSocket.prototype.send = function (this: WebSocket, data) {
		if (delayed.messageDelay === 0) {
			send.call(this, data);
			return;
		}

		setTimeout(() => {
			if (this.readyState === WebSocket.OPEN) {
				send.call(this, data);
			}
		}, delayed.messageDelay);
	};
}

const slowDown = (page: Page) =>
	page.evaluate((delay) => {
		(window as unknown as DelayedWindow).messageDelay = delay;
	}, latency);

const errorBar = (page: Page) => page.locator("#blazor-error-ui");

// an absence can only be observed over a window: long enough for a failed capture to reach the server and back
const settle = (page: Page) => page.waitForTimeout(latency * 4);

const highlight = (plot: Locator) =>
	plot.locator("> rect:not(.tl-selection-handle)");

// opens the demo timeline with its data loaded; returns the page position of a visible column. The data is
// random but starts in 2015, so columns 22 onwards are always after the "Disable Before" date, November 2016
async function openTimeline(page: Page) {
	await page.goto("/pdtimeline");
	// the live timeline selects a range once the page is connected
	await expect(page.getByText(/Rolling selection: \d/)).toBeVisible();
	await page.getByRole("button", { name: "Set Data" }).click();
	const plot = page.locator(".pd-timeline .tl-plot-area").nth(1);
	await expect(highlight(plot)).toHaveCount(1);

	await plot.scrollIntoViewIfNeeded();
	const box = await plot.boundingBox();
	if (!box) {
		throw new Error("The timeline has no plot area");
	}

	await slowDown(page);
	return {
		plot,
		top: box.y,
		column: (index: number) => ({
			x: box.x + index * 20 + 10,
			y: box.y + box.height / 2,
		}),
	};
}

// checks which columns are highlighted
async function expectHighlight(plot: Locator, first: number, count: number) {
	await expect(highlight(plot)).toHaveAttribute("x", `${first * 20}`);
	await expect(highlight(plot)).toHaveAttribute("width", `${count * 20}`);
}

test.describe("PDTimeline pointer handling on a slow connection", () => {
	test.use({ hasTouch: true, viewport: { width: 1600, height: 1000 } });
	test.beforeEach(({ page }) => page.addInitScript(delayMessagesToServer));

	test("a tap that lifts before it is handled selects its column", async ({
		page,
	}) => {
		const timeline = await openTimeline(page);
		const target = timeline.column(24);

		await page.touchscreen.tap(target.x, target.y);

		await expect(page.getByText("SelectionChangeEnd")).toHaveCount(1);
		await expectHighlight(timeline.plot, 24, 1);
		await settle(page);
		await expect(errorBar(page)).toBeHidden();
	});

	test("a drag released outside the timeline before it is handled is over", async ({
		page,
	}) => {
		const timeline = await openTimeline(page);
		const from = timeline.column(23);
		const to = timeline.column(25);

		await page.mouse.move(from.x, from.y);
		await page.mouse.down();
		await page.mouse.move(to.x, timeline.top - 60, { steps: 4 });
		await page.mouse.up();
		await settle(page);
		await page.mouse.move(timeline.column(28).x, from.y, { steps: 4 });
		await settle(page);

		await expect(page.getByText("SelectionChangeEnd")).toHaveCount(1);
		await expectHighlight(timeline.plot, 23, 3);
	});

	test("tapping a PDRange handle that lifts before it is handled raises no error", async ({
		page,
	}) => {
		await page.goto("/pdrange");
		await page.waitForLoadState("networkidle");
		await slowDown(page);

		await page.locator("rect.handle.start").first().tap();
		await settle(page);

		await expect(errorBar(page)).toBeHidden();
	});
});

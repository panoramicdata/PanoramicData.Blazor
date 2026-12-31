import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

async function openPage(page: Page) {
	await page.goto("/pdcalendar");
	// The page is prerendered, so wait until it is listening.
	await expect
		.poll(() => page.locator(".pdcal").first().evaluate((el) => "_pdKeys" in el))
		.toBe(true);
}

const toggle = (page: Page, name: string) => page.locator(".calendar-settings-bar").getByRole("button", { name });

const group = (page: Page, name: string) => page.getByRole("group", { name: `${name} settings` });

/** Opens a group of settings, as they are all closed to begin with. */
async function openGroup(page: Page, name: string) {
	await toggle(page, name).click();
	await expect(group(page, name)).toBeVisible();
	return group(page, name);
}

test.describe("PDCalendar: the demo page's settings", () => {
	test("the settings start closed on one line, and each group opens and closes on its own", async ({ page }) => {
		await page.setViewportSize({ width: 1920, height: 950 });
		await openPage(page);
		const names = ["Calendar", "Content", "Overlaps", "Buttons", "Wording"];
		const tops = new Set<number>();
		for (const name of names) {
			await expect(toggle(page, name)).toHaveAttribute("aria-expanded", "false");
			await expect(group(page, name)).toBeHidden();
			tops.add((await toggle(page, name).boundingBox())?.y ?? -1);
		}
		expect(tops.size).toBe(1);

		await toggle(page, "Buttons").click();
		await expect(group(page, "Buttons")).toBeVisible();
		await expect(toggle(page, "Buttons")).toHaveAttribute("aria-expanded", "true");
		await expect(group(page, "Wording")).toBeHidden();

		await toggle(page, "Wording").click();
		await toggle(page, "Buttons").click();
		await expect(group(page, "Wording")).toBeVisible();
		await expect(group(page, "Buttons")).toBeHidden();
	});

	test("the host's own content is drawn, with the items still beside their hours", async ({ page }) => {
		await openPage(page);
		const breakfast = page.locator(".pdcal-week-column").first().locator(".pdcal-item", { hasText: "Breakfast" }).first();
		const gap = async () => {
			const six = await page.locator(".pdcal-week-body .pdcal-week-row").nth(6).locator(".pdcal-slot").first().boundingBox();
			return Math.abs(((await breakfast.boundingBox())?.y ?? 0) - (six?.y ?? 99));
		};
		expect(await gap()).toBeLessThan(2);
		const plainHeight = (await page.locator(".pdcal-week-header").first().boundingBox())?.height ?? 0;

		await (await openGroup(page, "Content")).getByRole("button", { name: "All of the Examples" }).click();

		await expect(page.locator(".pdcal-week-day-header").first()).toContainText(/\d+ shows/);
		await expect(page.locator(".pdcal-week-items")).toContainText("into the next day");
		await expect(page.locator(".pdcal-slot").nth(50)).toContainText(/\d/);
		expect((await page.locator(".pdcal-week-header").first().boundingBox())?.height).toBeGreaterThan(plainHeight + 10);
		expect(await gap()).toBeLessThan(2);
	});

	test("an hour takes the host's colour, at the weekend too", async ({ page }) => {
		await openPage(page);

		await (await openGroup(page, "Content")).getByLabel("SlotCssClassSelector").check();

		// 03:00 has one show every night, on Monday and on Saturday alike.
		const three = page.locator(".pdcal-week-body .pdcal-week-row").nth(3).locator(".pdcal-slot");
		await expect(three.nth(0)).toHaveCSS("background-color", "rgba(255, 193, 7, 0.12)");
		await expect(three.nth(5)).toHaveCSS("background-color", "rgba(255, 193, 7, 0.12)");
	});

	test("shows past the limit are one block, outlined when it is clicked, and the rest stay beside it", async ({ page }) => {
		await openPage(page);
		const overlaps = await openGroup(page, "Overlaps");
		await overlaps.getByLabel("MaxItemsSideBySide").selectOption("2");
		const monday = page.locator(".pdcal-week-column").first();
		const block = monday.locator(".pdcal-overlap");

		await expect(block).toHaveCount(1);
		await expect(block).toContainText("3 items");
		await expect(monday.locator(".pdcal-item", { hasText: "Lunchtime" })).toHaveCount(0);
		const afternoons = await monday.locator(".pdcal-item", { hasText: "Afternoons" }).boundingBox();
		expect(afternoons?.x).toBeGreaterThan(((await block.boundingBox())?.x ?? 0) + 20);

		await block.click();

		await expect(block).toHaveClass(/pdcal-item-selected/);
		await expect(block).toHaveCSS("outline-style", "solid");
		await expect(overlaps).toContainText("Selected: 3 shows, 3 at once: Lunchtime, News at Noon, Phone-in");

		await overlaps.getByLabel("MaxItemsSideBySide").selectOption("0");
		await expect(page.locator(".pdcal-overlap")).toHaveCount(0);
		await expect(monday.locator(".pdcal-item", { hasText: "Lunchtime" })).toHaveCount(1);
		await expect(overlaps).not.toContainText("Selected:");
	});

	test("the names in a block are readable, not squashed to fit", async ({ page }) => {
		await page.setViewportSize({ width: 3000, height: 1100 });
		await openPage(page);
		const overlaps = await openGroup(page, "Overlaps");
		await overlaps.getByLabel("MaxItemsSideBySide").selectOption("2");
		await overlaps.getByLabel("OverlapTemplate").check();
		const block = page.locator(".pdcal-overlap").first();
		await expect(block).toContainText("3 at once");

		for (const name of ["Lunchtime", "News at Noon", "Phone-in"]) {
			await expect(block).toContainText(name);
		}
		// How far below the block each part ends, or -1 for one that is not even as tall as a line.
		const cutOff = () =>
			block.evaluate((el) =>
				[...el.children].map((line) => {
					const isSquashed = line.getBoundingClientRect().height < parseFloat(getComputedStyle(line).lineHeight) - 1;
					return isSquashed ? -1 : Math.max(0, Math.round(line.getBoundingClientRect().bottom - el.getBoundingClientRect().bottom));
				}),
			);
		expect(await cutOff()).toEqual([0, 0, 0]);

		// With less room, only the time at the end is out of sight.
		await page.setViewportSize({ width: 1920, height: 1050 });
		await expect.poll(async () => (await cutOff())[0]).toBe(0);
		const [, names, time] = await cutOff();
		expect(names).toBe(0);
		expect(time).toBeGreaterThan(0);

		// A part that hides what does not fit is one the browser would otherwise squash.
		await page.addStyleTag({ content: ".pdcal-overlap > * { overflow: hidden; }" });
		expect(await cutOff()).toEqual([0, names, time]);
	});

	test("a block nobody handles opens the agenda of its day", async ({ page }) => {
		await openPage(page);
		const overlaps = await openGroup(page, "Overlaps");
		await overlaps.getByLabel("MaxItemsSideBySide").selectOption("2");
		await overlaps.getByLabel("OnOverlapSelected").uncheck();

		await page.locator(".pdcal-overlap").first().click();

		await expect(page.locator(".pdcal").first()).toHaveClass(/pdcal-view-agenda/);
		await expect(page.locator(".pdcal-agenda-date").first()).toContainText("Monday");
	});

	test("the labels of the grid are not selected as text, and the title is", async ({ page }) => {
		await openPage(page);
		await (await openGroup(page, "Content")).getByRole("button", { name: "All of the Examples" }).click();
		await expect(page.locator(".pdcal-week-day-header").first()).toContainText("shows");
		const selected = async (selector: string) => {
			await page.evaluate(() => getSelection()?.removeAllRanges());
			await page.locator(selector).first().dblclick();
			return page.evaluate(() => getSelection()?.toString().trim());
		};

		for (const label of [".pdcal-weekday-name", ".pdcal-week-day-header .badge", ".pdcal-hour-label >> text=08:00"]) {
			expect(await selected(label), label).toBe("");
		}
		expect(await selected(".pdcal-title")).not.toBe("");

		await page.locator(".pdcal-view-button", { hasText: "Month" }).first().click();
		await expect(page.locator(".pdcal-month")).toBeVisible();
		for (const label of [".pdcal-weekday", ".pdcal-month .pdcal-day-number"]) {
			expect(await selected(label), label).toBe("");
		}
	});

	test("content that fails on one day leaves the rest, and the page, as they were", async ({ page }) => {
		await openPage(page);
		const content = await openGroup(page, "Content");
		await content.getByRole("button", { name: "All of the Examples" }).click();
		await expect(page.locator(".pdcal-week-day-header").nth(2)).toContainText("shows");

		await content.getByLabel("Fail on Wednesdays").check();

		await expect(page.locator(".pdcal-week-day-header").nth(2)).not.toContainText("shows");
		await expect(page.locator(".pdcal-week-day-header").nth(2)).toContainText("Wed");
		await expect(page.locator(".pdcal-week-day-header").nth(3)).toContainText("shows");
		await expect(page.locator(".pdcal-week-column").nth(2).locator(".pdcal-item-title").first()).toBeVisible();
		await page.locator(".pdcal-next").first().click();
		await expect(page.locator(".pdcal-week-day-header").nth(3)).toContainText("shows");
		await expect(page.locator("#blazor-error-ui")).toBeHidden();
	});

	test("a button's class and icon are those chosen, until it is put back as it comes", async ({ page }) => {
		await openPage(page);
		const buttons = await openGroup(page, "Buttons");
		const today = page.locator(".pdcal-today-button").first();

		await buttons.getByLabel("TodayCssClass").selectOption("btn btn-sm btn-primary");
		await buttons.getByLabel("TodayIconCssClass").selectOption("fas fa-calendar-day");

		await expect(today).toHaveClass("btn btn-sm btn-primary pdcal-today-button");
		await expect(today.locator("i.fa-calendar-day")).toBeVisible();

		await buttons.getByRole("button", { name: "As It Comes" }).click();

		await expect(today).toHaveClass("btn btn-sm btn-outline-secondary pdcal-today-button");
		await expect(today.locator("i")).toHaveCount(0);
	});

	test("buttons with only icons keep their names", async ({ page }) => {
		await openPage(page);

		await (await openGroup(page, "Buttons")).getByRole("button", { name: "Icons Only" }).click();

		const week = page.locator(".pdcal").first().getByRole("button", { name: "Week", exact: true });
		await expect(week).toHaveAttribute("title", "Week");
		await expect(week.locator("i")).toBeVisible();
		expect((await week.boundingBox())?.width).toBeLessThan(40);
	});

	test("wording is what is typed, and survives a change to the buttons", async ({ page }) => {
		await openPage(page);
		const wording = await openGroup(page, "Wording");
		const today = page.locator(".pdcal-today-button").first();

		await wording.getByLabel("TodayText").fill("Now");
		await wording.getByLabel("TodayText").press("Enter");
		await wording.getByLabel("RangeText").fill("{0} until {1}");
		await wording.getByLabel("RangeText").press("Enter");

		await expect(today).toHaveText("Now");
		await expect(page.locator(".pdcal-title").first()).toContainText(" until ");
		await expect(page.locator(".pdcal-week-items .pdcal-item-time", { hasText: "06:00 until 09:00" }).first()).toBeVisible();

		await (await openGroup(page, "Buttons")).getByRole("button", { name: "Filled" }).click();
		await expect(today).toHaveClass(/btn-primary/);
		await expect(today).toHaveText("Now");

		await wording.getByRole("button", { name: "As It Comes" }).click();
		await expect(today).toHaveText("Today");
		await expect(today).toHaveClass(/btn-primary/);
	});

	test("wording whose placeholder is broken leaves the page running", async ({ page }) => {
		await openPage(page);
		const wording = await openGroup(page, "Wording");
		const range = wording.getByLabel("RangeText");

		await range.fill("{0");
		await range.press("Enter");
		await wording.getByLabel("TodayText").fill("Now");
		await wording.getByLabel("TodayText").press("Enter");

		await expect(page.locator(".pdcal-today-button").first()).toHaveText("Now");
		await expect(page.locator(".pdcal-title").first()).toContainText(" to ");
		await expect(page.locator("#blazor-error-ui")).toBeHidden();
	});
});

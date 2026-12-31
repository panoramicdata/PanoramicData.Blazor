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
		const names = ["Calendar", "Buttons", "Wording"];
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

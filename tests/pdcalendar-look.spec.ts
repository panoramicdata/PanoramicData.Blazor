import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

async function openPage(page: Page) {
	await page.goto("/pdcalendar");
	await expect(page.locator(".pdcal-week-items .pdcal-item").first()).toBeAttached();
	// The page is prerendered, so wait until it is listening.
	await expect
		.poll(() => page.locator(".pdcal").first().evaluate((el) => "_pdKeys" in el))
		.toBe(true);
}

/** Sets variables as an app would: in a rule for something around the calendar. */
const set = (page: Page, variables: string) => page.addStyleTag({ content: `.calendar-demo { ${variables} }` });

test.describe("PDCalendar: colours and sizes", () => {
	test("each colour can be set from around the calendar", async ({ page }) => {
		await openPage(page);
		await set(
			page,
			"--pd-calendar-accent: rgb(1, 2, 3); --pd-calendar-weekend: rgb(4, 5, 6); --pd-calendar-today-bg: rgb(7, 8, 9); --pd-calendar-today-fg: rgb(10, 11, 12); --pd-calendar-today-radius: 3px; --pd-calendar-border: rgb(13, 14, 15)",
		);

		await expect(page.locator(".pdcal-slot.pdcal-weekend").first()).toHaveCSS("background-color", "rgb(4, 5, 6)");
		const today = page.locator(".pdcal-today .pdcal-day-number").first();
		await expect(today).toHaveCSS("background-color", "rgb(7, 8, 9)");
		await expect(today).toHaveCSS("color", "rgb(10, 11, 12)");
		await expect(today).toHaveCSS("border-radius", "3px");
		await expect(page.locator(".pdcal-week-scroll").first()).toHaveCSS("border-top-color", "rgb(13, 14, 15)");
		const item = page.locator(".pdcal-week-items .pdcal-item", { hasText: "Mornings" }).first();
		await item.click();
		await expect(item).toHaveCSS("outline-color", "rgb(1, 2, 3)");
	});

	test("the highlighted hour and the selected item each have a look of their own", async ({ page }) => {
		await openPage(page);
		await set(
			page,
			"--pd-calendar-highlight-color: rgb(1, 2, 3); --pd-calendar-highlight-width: 4px; --pd-calendar-highlight-style: dashed; --pd-calendar-highlight-bg: rgb(4, 5, 6); --pd-calendar-selected-color: rgb(7, 8, 9); --pd-calendar-selected-width: 3px; --pd-calendar-selected-style: dotted; --pd-calendar-selected-bg: rgb(10, 11, 12)",
		);

		const item = page.locator(".pdcal-week-items .pdcal-item", { hasText: "Mornings" }).first();
		await item.click();
		await expect(item).toHaveCSS("outline", "rgb(7, 8, 9) dotted 3px");
		await expect(item).toHaveCSS("box-shadow", /rgb\(10, 11, 12\).* inset/);

		await page.locator(".pdcal-week").first().focus();
		const highlight = await page.locator(".pdcal-slot.pdcal-focused").first().evaluate((el) => {
			const style = getComputedStyle(el, "::after");
			return [style.outline, style.outlineOffset, style.boxShadow];
		});
		expect(highlight[0]).toBe("rgb(1, 2, 3) dashed 4px");
		expect(highlight[1]).toBe("-4px");
		expect(highlight[2]).toMatch(/rgb\(4, 5, 6\).* inset/);
	});

	test("sizes can be set, and the items stay beside their hours", async ({ page }) => {
		await openPage(page);
		await set(
			page,
			"--pd-calendar-axis-width: 9rem; --pd-calendar-header-height: 6rem; --pd-calendar-item-radius: 9px; --pd-calendar-item-border: 2px solid rgb(1, 2, 3)",
		);

		const item = page.locator(".pdcal-week-column").first().locator(".pdcal-item", { hasText: "Mornings" });
		await expect(item).toHaveCSS("border-radius", "9px");
		await expect(item).toHaveCSS("border-top", "2px solid rgb(1, 2, 3)");
		const box = await item.boundingBox();
		const nine = await page.locator(".pdcal-week-body .pdcal-week-row").nth(9).locator(".pdcal-slot").first().boundingBox();
		expect(Math.abs((box?.x ?? 0) - (nine?.x ?? 99))).toBeLessThan(2);
		expect(Math.abs((box?.y ?? 0) - (nine?.y ?? 99))).toBeLessThan(2);
		expect((await page.locator(".pdcal-axis-corner").first().boundingBox())?.width).toBe(144);
	});

	test("the lowest part that stays at the top casts a shadow on the hours, which can be taken away", async ({ page }) => {
		await openPage(page);
		const headings = page.locator(".pdcal-week-header").first();
		await expect(headings).toHaveCSS("box-shadow", /rgba\(0, 0, 0, 0\.28\) 0px 4px 8px -2px/);

		await page.locator(".calendar-settings-bar").getByRole("button", { name: "All Day" }).click();
		await page.getByLabel("AllDaySelector").selectOption("long");
		await expect(page.locator(".pdcal-all-day")).toHaveCSS("box-shadow", /4px 8px/);
		await expect(headings).toHaveCSS("box-shadow", "none");

		await set(page, "--pd-calendar-sticky-shadow: none");
		await expect(page.locator(".pdcal-all-day")).toHaveCSS("box-shadow", "none");
	});

	test("an hour with a colour of its own keeps it under the mouse", async ({ page }) => {
		await openPage(page);
		await page.addStyleTag({ content: ".busy-hour { --pd-calendar-slot-bg: rgb(53, 101, 173); }" });
		// An empty hour, clear of the items.
		const slot = page.locator(".pdcal-week-body .pdcal-week-row").nth(10).locator(".pdcal-slot").first();
		await slot.evaluate((el) => el.classList.add("busy-hour"));
		const box = await slot.boundingBox();

		await page.mouse.move((box?.x ?? 0) + (box?.width ?? 0) - 12, (box?.y ?? 0) + 20);

		await expect.poll(() => slot.evaluate((el) => el.matches(":hover"))).toBe(true);
		await expect(slot).toHaveCSS("background-color", "rgb(53, 101, 173)");
	});

	test("the badges can be read where Bootstrap is older than 5.2, which has no text-bg classes", async ({ page }) => {
		await openPage(page);
		const read = async (selector: string) => {
			const badge = page.locator(selector).first();
			await expect(badge).toBeVisible();
			return badge.evaluate((el) => {
				el.classList.remove("text-bg-warning", "text-bg-primary");
				const style = getComputedStyle(el);
				return [style.color, style.backgroundColor];
			});
		};

		await page.locator(".pdcal-view-button", { hasText: "Agenda" }).first().click();
		expect(await read(".pdcal-agenda-date .badge")).toEqual(["rgb(255, 255, 255)", "rgb(13, 110, 253)"]);

		await page.locator(".calendar-settings-bar").getByRole("button", { name: "Calendar", exact: true }).click();
		await page.getByRole("button", { name: "Show the Clock Change Week" }).click();
		expect(await read(".pdcal-day-length")).toEqual(["rgb(0, 0, 0)", "rgb(255, 193, 7)"]);
	});

	for (const width of [1920, 1280, 800]) {
		test(`the note on a day of 25 hours has room in its heading: ${width}`, async ({ page }) => {
			await page.setViewportSize({ width, height: 1000 });
			await openPage(page);
			await page.locator(".calendar-settings-bar").getByRole("button", { name: "Calendar" }).click();
			await page.getByRole("button", { name: "Show the Clock Change Week" }).click();
			const note = page.locator(".pdcal-day-length");
			await expect(note).toHaveText("25 hours");

			const [above, below, left, right] = await note.evaluate((el) => {
				const box = el.getBoundingClientRect();
				const day = (el.closest(".pdcal-week-day-header") as HTMLElement).getBoundingClientRect();
				return [box.top - day.top, day.bottom - box.bottom, box.left - day.left, day.right - box.right];
			});
			expect(Math.min(above, below)).toBeGreaterThanOrEqual(2);
			expect(Math.min(left, right)).toBeGreaterThanOrEqual(0);

			// With room for it beside the number, the day and its number are where they are on the day before.
			const [dayBefore, day] = await page.locator(".pdcal-week-day-header").evaluateAll((days) =>
				days.slice(-2).map((heading) => {
					const middle = heading.getBoundingClientRect().left + heading.getBoundingClientRect().width / 2;
					return [".pdcal-weekday-name", ".pdcal-day-number"].flatMap((part) => {
						const box = (heading.querySelector(part) as HTMLElement).getBoundingClientRect();
						return [box.top, box.left + box.width / 2 - middle];
					});
				}),
			);
			if (width >= 1200) {
				expect(Math.max(...(day ?? []).map((place, i) => Math.abs(place - (dayBefore?.[i] ?? 0))))).toBeLessThan(1.5);
			}
		});
	}
});

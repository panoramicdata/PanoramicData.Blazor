import { test, expect as baseExpect, type Locator, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

const lightItem = "rgb(219, 231, 253)";
const darkItem = "rgb(29, 53, 87)";

const handledKeys = [
	"ArrowDown",
	"ArrowUp",
	"ArrowLeft",
	"ArrowRight",
	"PageUp",
	"PageDown",
	"Home",
	" ",
	"Enter",
];

async function openWeek(page: Page) {
	await page.goto("/pdcalendar");
	await expect(page.locator(".pdcal-week-items .pdcal-item").first()).toBeAttached();
	// The calendar is prerendered, so wait until its script is listening.
	await expect
		.poll(() => page.locator(".pdcal").first().evaluate((el) => "_pdKeys" in el))
		.toBe(true);
	// The settings above it leave part of it out of sight, or under the demo site's chat button.
	await page.locator(".pdcal").first().evaluate((el) => el.scrollIntoView({ behavior: "instant" }));
}

/** The colour of an item that sets none of its own, on a page set up as given. */
async function plainItemColour(page: Page, theme: string | null, scheme = "") {
	return page.evaluate(
		([chosen, colourScheme]) => {
			const root = document.documentElement;
			if (chosen) {
				root.setAttribute("data-bs-theme", chosen);
			} else {
				root.removeAttribute("data-bs-theme");
			}
			root.style.colorScheme = colourScheme ?? "";
			const item = document.querySelector<HTMLElement>(".pdcal-week-items .pdcal-item");
			item?.style.setProperty("--pd-calendar-item-bg", "var(--pd-calendar-default-item-bg)");
			return item ? getComputedStyle(item).backgroundColor : "no item";
		},
		[theme, scheme] as const,
	);
}

/** The sides of an element that show an outline on the screen: other things may be drawn over one that is set. */
async function outlinedSides(page: Page, element: Locator) {
	const box = await element.boundingBox();
	const accent = await page.locator(".pdcal").first().evaluate((el) => {
		const probe = document.createElement("i");
		probe.style.color = "var(--pd-calendar-default-accent)";
		el.append(probe);
		const colour = getComputedStyle(probe).color;
		probe.remove();
		return colour;
	});
	const picture = (await page.screenshot()).toString("base64");
	return page.evaluate(
		async ({ box, accent, picture }) => {
			const image = new Image();
			image.src = `data:image/png;base64,${picture}`;
			await image.decode();
			const canvas = document.createElement("canvas");
			canvas.width = image.width;
			canvas.height = image.height;
			const context = canvas.getContext("2d");
			if (!context || !box) {
				return [];
			}
			context.drawImage(image, 0, 0);
			const wanted = (accent.match(/\d+/g) ?? []).map(Number);
			const isAccent = (x: number, y: number) => {
				const found = context.getImageData(Math.round(x), Math.round(y), 1, 1).data;
				return wanted.every((value, i) => Math.abs(value - (found[i] ?? 0)) < 12);
			};
			// Three quarters along each side, clear of the dot of the current time, and a little to either side of the edge.
			const near = [-3, -2, -1, 0, 1, 2, 3];
			const across = box.x + box.width * 0.75;
			const down = box.y + box.height * 0.75;
			return [
				near.some((d) => isAccent(box.x + d, down)) ? "left" : "",
				near.some((d) => isAccent(box.x + box.width + d, down)) ? "right" : "",
				near.some((d) => isAccent(across, box.y + d)) ? "top" : "",
				near.some((d) => isAccent(across, box.y + box.height + d)) ? "bottom" : "",
			].filter(Boolean);
		},
		{ box, accent, picture },
	);
}

const allSides = ["left", "right", "top", "bottom"];

test.describe("PDCalendar: week view", () => {
	test("every item shows its name, however short it is", async ({ page }) => {
		await page.goto("/pdcalendar");
		await expect(page.locator(".pdcal-week-items .pdcal-item").first()).toBeAttached();

		const hidden = await page.locator(".pdcal-week-items .pdcal-item").evaluateAll((items) =>
			items
				.map((item) => {
					const title = item.querySelector<HTMLElement>(".pdcal-item-title");
					return `${title?.textContent}: ${title?.clientHeight}px`;
				})
				.filter((text) => Number.parseInt(text.split(": ").pop() ?? "", 10) < 14),
		);

		expect(hidden).toEqual([]);
	});

	test("items follow the page's theme, not the operating system's", async ({ page }) => {
		await page.emulateMedia({ colorScheme: "dark" });
		await page.goto("/pdcalendar");
		await expect(page.locator(".pdcal-week-items .pdcal-item").first()).toBeAttached();

		expect(await plainItemColour(page, "light"), "a page set to light").toBe(lightItem);
		expect(await plainItemColour(page, null, "light"), "a light page with no theme attribute").toBe(lightItem);

		await page.emulateMedia({ colorScheme: "light" });
		expect(await plainItemColour(page, "dark"), "a page set to dark").toBe(darkItem);
		expect(await plainItemColour(page, null, "dark"), "a dark page with no theme attribute").toBe(darkItem);
	});

	test("the keys the calendar handles do not scroll it, and Tab still moves on", async ({ page }) => {
		await openWeek(page);
		const week = page.locator(".pdcal-week").first();
		await week.focus();
		await page.evaluate(() => {
			const seen: [string, boolean][] = [];
			(window as unknown as { seenKeys: typeof seen }).seenKeys = seen;
			document.addEventListener("keydown", (event) => seen.push([event.key, event.defaultPrevented]));
		});

		for (const key of handledKeys) {
			await week.press(key === " " ? "Space" : key);
		}
		await week.press("Tab");

		const seen = await page.evaluate(() => (window as unknown as { seenKeys: [string, boolean][] }).seenKeys);
		expect(seen).toEqual([...handledKeys.map((key) => [key, true]), ["Tab", false]]);
		await expect(week).not.toBeFocused();
	});

	test("the highlighted hour stays in view as the arrow keys move it", async ({ page }) => {
		await openWeek(page);
		const week = page.locator(".pdcal-week").first();
		const highlighted = page.locator(".pdcal-slot.pdcal-focused").first();
		await week.focus();

		const placeInView = () =>
			highlighted.evaluate((slot) => {
				const scroller = slot.closest(".pdcal-week-scroll")?.getBoundingClientRect();
				const header = document.querySelector(".pdcal-week-header")?.getBoundingClientRect();
				const hour = slot.getBoundingClientRect();
				const above = hour.top < (header?.bottom ?? 0) - 1;
				const below = hour.bottom > (scroller?.bottom ?? 0) + 1;
				return `${slot.id.split("-").pop()} ${above ? "above" : below ? "below" : "in view"}`;
			});

		// After every press: an hour behind the headings is in view as far as the browser is concerned.
		for (let hour = 1; hour <= 23; hour++) {
			await week.press("ArrowDown");
			await expect.poll(placeInView).toBe(`${hour} in view`);
		}

		for (let hour = 22; hour >= 0; hour--) {
			await week.press("ArrowUp");
			await expect.poll(placeInView).toBe(`${hour} in view`);
		}
	});

	for (const [view, cell] of [
		["Week", ".pdcal-slot"],
		["Month", ".pdcal-month .pdcal-day"],
	] as const) {
		test(`the first click on an empty place outlines it, with no key pressed: ${view}`, async ({ page }) => {
			await page.setViewportSize({ width: 1280, height: 1100 });
			await openWeek(page);
			await page.locator(".pdcal-view-button", { hasText: view }).first().click();
			await expect(page.locator(cell).first()).toBeAttached();
			// The last one in sight whose top right corner, beside a day's number, is clear. Today's is highlighted to begin with.
			const findEmpty = () =>
				page.locator(cell).evaluateAll((places) => {
					const scroller = places[0]?.closest(".pdcal-week-scroll")?.getBoundingClientRect();
					const lowest = Math.min(scroller?.bottom ?? window.innerHeight, window.innerHeight) - 4;
					const isEmpty = (place: Element) => {
						const box = place.getBoundingClientRect();
						const inSight = box.top > 0 && box.bottom < lowest;
						return inSight && document.elementFromPoint(box.right - 10, box.top + 10) === place && !place.classList.contains("pdcal-focused");
					};
					return places.filter(isEmpty).pop()?.id ?? "";
				});
			// None is clear until the calendar has loaded, as it is covered until then.
			await expect.poll(findEmpty).not.toBe("");
			const id = await findEmpty();
			const place = page.locator(`#${id}`);
			const box = await place.boundingBox();

			await page.mouse.click((box?.x ?? 0) + (box?.width ?? 0) - 10, (box?.y ?? 0) + 10);

			await expect(place).toHaveClass(/pdcal-focused/);
			await page.mouse.move(5, 5);
			await expect.poll(() => outlinedSides(page, place)).toEqual(allSides);
		});
	}

	test("the highlighted hour is outlined over an item that covers it", async ({ page }) => {
		await openWeek(page);
		const week = page.locator(".pdcal-week").first();
		await week.focus();
		// Every night of the demo has one item from 02:00 to 06:00, the width of the day.
		for (const _ of ["01", "02", "03"]) {
			await week.press("ArrowDown");
		}
		const highlighted = page.locator(".pdcal-slot.pdcal-focused").first();
		await expect(highlighted).toHaveAttribute("id", /-3$/);

		await expect.poll(() => outlinedSides(page, highlighted)).toEqual(allSides);
	});

	test("a highlighted hour does not stop a click on the item over it", async ({ page }) => {
		await openWeek(page);
		const week = page.locator(".pdcal-week").first();
		await week.focus();
		for (const _ of ["01", "02", "03"]) {
			await week.press("ArrowDown");
		}
		const highlighted = page.locator(".pdcal-slot.pdcal-focused").first();
		await expect(highlighted).toHaveAttribute("id", /-3$/);
		// Shown in full, so no longer being scrolled to.
		await expect.poll(() => outlinedSides(page, highlighted)).toEqual(allSides);
		const box = await highlighted.boundingBox();

		await page.mouse.click((box?.x ?? 0) + 40, (box?.y ?? 0) + 24);

		await expect(page.locator(".pdcal-week-items .pdcal-item-selected")).toContainText("Through the Night");
	});

	test("a selected item is outlined on every side, beside others and at the edge", async ({ page }) => {
		// Tall enough that the demo site's chat button is clear of Sunday's items.
		await page.setViewportSize({ width: 1280, height: 1100 });
		await openWeek(page);
		for (const day of [3, 6]) {
			const item = page.locator(".pdcal-week-column").nth(day).getByText("Through the Night").locator("..");
			await page.locator(".pdcal-week-scroll").first().evaluate((el) => el.scrollTo(0, 0));
			await item.click();
			await expect(item).toHaveClass(/pdcal-item-selected/);
			await page.mouse.move(5, 5);

			await expect.poll(() => outlinedSides(page, item), `day ${day}`).toEqual(allSides);
		}
	});

	test("a long name with no spaces wraps, rather than being cut off at the edge", async ({ page }) => {
		await openWeek(page);
		const title = page.locator(".pdcal-week-column").first().locator(".pdcal-item", { hasText: "Mornings" }).locator(".pdcal-item-title");

		const [width, room, lines] = await title.evaluate((el) => {
			el.textContent = "Executive_Capacity_And_Availability_Review_2026";
			const item = el.parentElement as HTMLElement;
			return [el.scrollWidth, item.clientWidth, Math.round(el.getBoundingClientRect().height / parseFloat(getComputedStyle(el).lineHeight))];
		});

		expect(width).toBeLessThanOrEqual(room);
		expect(lines).toBeGreaterThan(1);
	});

	test("a key pressed on an item is left to the browser", async ({ page }) => {
		await openWeek(page);
		const item = page.locator(".pdcal-week-items .pdcal-item").first();
		await item.focus();
		const prevented = await item.evaluate((el) => {
			const event = new KeyboardEvent("keydown", { key: "Enter", bubbles: true, cancelable: true });
			el.dispatchEvent(event);
			return event.defaultPrevented;
		});

		expect(prevented).toBe(false);
	});
});

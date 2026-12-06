import { test, expect as baseExpect } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

const turningKeys = [
	"ArrowUp",
	"ArrowDown",
	"ArrowLeft",
	"ArrowRight",
	"PageUp",
	"PageDown",
];

test.describe("PDKnob: angle mode keys", () => {
	test("the keys that turn the dial do not scroll the page, and Tab still moves on", async ({
		page,
	}) => {
		await page.goto("/pdknob");
		const dial = page.getByRole("slider", { name: "Angle" });
		const start = await dial.getAttribute("aria-valuenow");

		// The dial is prerendered before Blazor is interactive, so a first key can be lost.
		await expect(async () => {
			await dial.focus();
			await dial.press("ArrowRight");
			await expect(dial).not.toHaveAttribute("aria-valuenow", start ?? "", {
				timeout: 2000,
			});
		}).toPass({ timeout: 30000 });
		await expect
			.poll(() => dial.evaluate((element) => "_pdKnobAngleKeys" in element))
			.toBe(true);

		await page.evaluate(() => {
			const seen: [string, boolean][] = [];
			(window as unknown as { seenKeys: typeof seen }).seenKeys = seen;
			document.addEventListener("keydown", (event) =>
				seen.push([event.key, event.defaultPrevented]),
			);
		});
		for (const key of turningKeys) {
			await dial.press(key);
		}
		await dial.press("Tab");

		const seen = await page.evaluate(
			() => (window as unknown as { seenKeys: [string, boolean][] }).seenKeys,
		);
		expect(seen).toEqual([
			...turningKeys.map((key) => [key, true]),
			["Tab", false],
		]);
		await expect(dial).not.toBeFocused();
	});
});

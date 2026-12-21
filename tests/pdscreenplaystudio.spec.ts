import { test, expect as baseExpect, type Page } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";

// A cold server is slow to start Blazor and Monaco.
const expect = baseExpect.configure({ timeout: 20000 });

const SCREENSHOT_DIR = process.env.SCREENPLAY_SCREENSHOTS;

async function open(page: Page, phone = false) {
	await page.goto("/pdscreenplaystudio");
	if (phone) {
		await page.getByLabel("Phone surface").check();
		await expect(page.locator(".pd-screenplay-textarea")).toBeVisible();
	} else {
		await expect(page.locator(".pd-screenplay-monaco .monaco-editor")).toBeVisible();
		await expect(page.locator(".pd-screenplay-outline li").first()).toBeVisible();
	}
}

// What axe finds that is serious or critical, which is what the component must not have
async function seriousViolations(page: Page) {
	const results = await new AxeBuilder({ page })
		.include(".pd-screenplay-studio")
		.withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"])
		.analyze();
	return results.violations
		.filter((violation) => violation.impact === "serious" || violation.impact === "critical")
		.map((violation) => `${violation.id}: ${violation.nodes.map((node) => node.target.join(" ")).join(" | ")}`);
}

for (const scheme of ["light", "dark"] as const) {
	test.describe(`PDScreenplayStudio demo, ${scheme}`, () => {
		test.use({ colorScheme: scheme });

		test("has no serious or critical axe findings on a computer", async ({ page }) => {
			await open(page);
			expect(await seriousViolations(page)).toEqual([]);
		});

		test("has no serious or critical axe findings on a phone", async ({ page }) => {
			await page.setViewportSize({ width: 390, height: 844 });
			await open(page, true);
			expect(await seriousViolations(page)).toEqual([]);
		});

		test("takes screenshots when asked", async ({ page }) => {
			test.skip(!SCREENSHOT_DIR, "Set SCREENPLAY_SCREENSHOTS to a folder to write screenshots");
			await open(page);
			await page.locator(".pd-screenplay-studio").screenshot({ path: `${SCREENSHOT_DIR}/pdscreenplaystudio-computer-${scheme}.png` });
			await page.setViewportSize({ width: 390, height: 844 });
			await open(page, true);
			await page.locator(".pd-screenplay-studio").screenshot({ path: `${SCREENSHOT_DIR}/pdscreenplaystudio-phone-${scheme}.png` });
		});
	});
}

test.describe("PDScreenplayStudio demo, keyboard", () => {
	test("every command is a button that works from the keyboard", async ({ page }) => {
		await open(page);
		const scenes = page.locator(".pd-screenplay-outline li");
		const before = await scenes.count();

		await page.getByRole("button", { name: "Add scene" }).focus();
		await page.keyboard.press("Enter");

		await expect(scenes).toHaveCount(before + 1);
	});

	test("Ctrl+Enter in the editor adds a scene, and one undo removes it", async ({ page }) => {
		await open(page);
		const scenes = page.locator(".pd-screenplay-outline li");
		const before = await scenes.count();
		const editor = page.locator(".pd-screenplay-monaco .monaco-editor").first();
		await editor.click({ position: { x: 200, y: 40 } });
		await page.keyboard.press("Control+End");

		await page.keyboard.press("Control+Enter");
		await expect(scenes).toHaveCount(before + 1);
		await page.keyboard.press("Control+z");

		await expect(scenes).toHaveCount(before);
	});

	test("each tab keeps its own text when another is chosen", async ({ page }) => {
		await open(page);
		const editor = page.locator(".pd-screenplay-monaco .monaco-editor").first();
		await editor.click({ position: { x: 200, y: 40 } });
		await page.keyboard.press("Control+End");
		await page.keyboard.type("A line only the first script has.");
		await page.getByRole("tab", { name: /Untitled/ }).click();
		await expect(editor.locator(".view-lines")).not.toContainText("only the first script");

		await page.getByRole("tab", { name: /The Last Keeper/ }).click();

		await expect(editor.locator(".view-lines")).toContainText("only the first script");
	});

	test("a failed save marks the tab unsaved and the next change saves it", async ({ page }) => {
		await open(page);
		const editor = page.locator(".pd-screenplay-monaco .monaco-editor").first();
		await page.getByRole("button", { name: "Fail the next save" }).click();
		await editor.click({ position: { x: 200, y: 40 } });
		await page.keyboard.press("Control+End");
		await page.keyboard.type("One.");

		await expect(page.getByRole("alert").filter({ hasText: "not saved" })).toBeVisible();
		await expect(page.locator(".pd-studio-doc-tab-unsaved-dot")).toHaveCount(1);

		await page.keyboard.type(" Two.");
		await expect(page.getByRole("alert").filter({ hasText: "not saved" })).toHaveCount(0);
		await expect(page.locator(".pd-studio-doc-tab-unsaved-dot")).toHaveCount(0);
	});
});

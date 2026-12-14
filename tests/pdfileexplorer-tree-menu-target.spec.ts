import { test, expect as baseExpect, type Page } from "@playwright/test";

// A cold server is slow to start Blazor.
const expect = baseExpect.configure({ timeout: 15000 });

// The demo's explorer, with a right-click in the tree marking the folder for the tree's menu
async function openMarkingExplorer(page: Page) {
	await page.goto("/pdfileexplorer");
	await expect(folder(page, "CDrive")).toBeVisible();
	await page.getByLabel("Tree marks the folder for its menu").check();
}

function folder(page: Page, name: string) {
	return page.locator(".pdfileexplorer .pdtree .pdtreenode_content", { hasText: name }).first();
}

function marked(page: Page) {
	return page.locator(".pdfileexplorer .pdtree .pdtreenode_content.menu-target");
}

function openMenu(page: Page) {
	return page.locator(".pdcontextmenu.show");
}

test.describe("PDFileExplorer table right-click", () => {
	test("with the table option, a file row's menu offers Paste for the open folder once something is copied", async ({ page }) => {
		const row = (name: string) => page.locator(".pdfileexplorer tr.pdtablerow", { hasText: name }).first();
		await page.goto("/pdfileexplorer?path=%2FCDrive%2FTemp");
		await expect(row("4bytes.tmp")).toBeVisible();
		await page.getByLabel("Table selects the row").check();

		await row("4bytes.tmp").click({ button: "right" });
		await expect(openMenu(page)).toBeVisible();
		await expect(openMenu(page).locator(".pdcontextmenuitem", { hasText: "Paste" })).toHaveCount(0);
		await openMenu(page).locator(".pdcontextmenuitem", { hasText: "Copy" }).click();
		await row("empty.tmp").click({ button: "right" });

		await expect(row("empty.tmp")).toHaveClass(/selected/);
		await expect(openMenu(page).locator(".pdcontextmenuitem", { hasText: "Paste" })).toBeVisible();
		await expect(openMenu(page).locator(".pdcontextmenuitem", { hasText: "New Folder" })).toBeVisible();
	});
});

test.describe("PDFileExplorer tree menu target", () => {
	test("a right-click marks the folder and leaves the open folder selected", async ({ page }) => {
		await openMarkingExplorer(page);

		await folder(page, "CDrive").click({ button: "right" });

		await expect(openMenu(page)).toBeVisible();
		await expect(marked(page)).toHaveCount(1);
		await expect(folder(page, "CDrive")).toHaveClass(/menu-target/);
		await expect(page.locator(".pdfileexplorer .pdtree .pdtreenode_content.selected")).toHaveText("/");
	});

	test("Escape closes the menu and clears the mark", async ({ page }) => {
		await openMarkingExplorer(page);
		await folder(page, "CDrive").click({ button: "right" });
		await expect(openMenu(page)).toBeVisible();
		await expect(marked(page)).toHaveCount(1);

		await page.keyboard.press("Escape");

		await expect(openMenu(page)).toHaveCount(0);
		await expect(marked(page)).toHaveCount(0);
	});

	test("a click elsewhere closes the menu and clears the mark", async ({ page }) => {
		await openMarkingExplorer(page);
		await folder(page, "CDrive").click({ button: "right" });
		await expect(openMenu(page)).toBeVisible();
		await expect(marked(page)).toHaveCount(1);

		await page.locator("h1").first().click();

		await expect(openMenu(page)).toHaveCount(0);
		await expect(marked(page)).toHaveCount(0);
	});

	test("a right-click on another folder while the menu is open moves the mark", async ({ page }) => {
		await openMarkingExplorer(page);
		await folder(page, "CDrive").click({ button: "right" });
		await expect(openMenu(page)).toBeVisible();
		await expect(folder(page, "CDrive")).toHaveClass(/menu-target/);

		await folder(page, "DDrive").click({ button: "right" });

		await expect(openMenu(page)).toBeVisible();
		await expect(marked(page)).toHaveCount(1);
		await expect(folder(page, "DDrive")).toHaveClass(/menu-target/);
	});

	test("New Folder on a marked folder renames the new folder in place and leaves the open folder open", async ({ page }) => {
		await openMarkingExplorer(page);
		await folder(page, "DDrive").click({ button: "right" });

		await openMenu(page).locator(".pdcontextmenuitem", { hasText: "New Folder" }).click();

		const box = page.locator(".pdfileexplorer .pdtree input.pdtreenode_edit");
		await expect(box).toBeVisible();
		await expect(box).toBeFocused();
		await expect(box).toHaveValue(/^New Folder/);
		await expect(page.locator(".pdfileexplorer .pdtree .pdtreenode_content.selected")).toHaveText("/");
		await expect(page).toHaveURL(/path=%2F$/);

		await page.keyboard.press("Escape");
		await expect(box).toHaveCount(0);
	});

	test("choosing an item acts on the marked folder, then clears the mark", async ({ page }) => {
		await openMarkingExplorer(page);
		await folder(page, "DDrive").click({ button: "right" });

		await openMenu(page).locator(".pdcontextmenuitem", { hasText: "Copy" }).click();

		await expect(page.getByText("Tree menu: Copy on /DDrive")).toBeVisible();
		await expect(marked(page)).toHaveCount(0);
		await expect(page.locator(".pdfileexplorer .pdtree .pdtreenode_content.selected")).toHaveText("/");
	});
});

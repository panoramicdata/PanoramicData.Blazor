// The demo site's own theme, which App.razor sets from the operating system's preference
export function isDarkTheme() {
	return document.documentElement.getAttribute("data-bs-theme") === "dark";
}

import { test, expect } from "@playwright/test";

test("keyboard navigation and responsive validation", async ({ page }) => {
	await page.goto("/");
	await expect(
		page.getByRole("heading", { name: "Welcome back" }),
	).toBeVisible();
	await page.keyboard.press("Tab");
	await expect(page.getByLabel("Workspace ID")).toBeFocused();
	await page.keyboard.press("Enter");
	await expect(page.getByRole("alert")).toHaveCount(3);
	expect(
		await page.evaluate(
			() => document.documentElement.scrollWidth <= window.innerWidth,
		),
	).toBeTruthy();
});

test("sign in through the API and revoke the session", async ({ page }) => {
	const password = process.env.WORKORA_FIXTURE_PASSWORD;
	test.skip(!password, "Needs the development fixture");
	await page.goto("/auth/login");
	await page.getByLabel("Workspace ID").fill("demo");
	await page.getByLabel("Work email").fill("member@example.test");
	await page.locator("#password").fill(password!);
	await page.getByRole("button", { name: "Sign in" }).click();
	await expect(
		page.getByRole("heading", { name: "Example Studio" }),
	).toBeVisible();
	await page.reload();
	await page.getByRole("button", { name: "Sign out of all sessions" }).click();
	await expect(
		page.getByRole("heading", { name: "Welcome back" }),
	).toBeVisible();
});

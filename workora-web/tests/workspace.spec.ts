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

test("account settings hide owner controls from ordinary members", async ({
	page,
}) => {
	const password = process.env.WORKORA_FIXTURE_PASSWORD;
	test.skip(!password, "Needs development fixture");
	await page.goto("/");
	await page.getByRole("button", { name: "Forgot password?" }).click();
	await page.getByText("I have a reset code").click();
	await expect(page.getByLabel("Reset code")).toBeVisible();
	await page.getByText("Back to sign in").click();
	await page.getByLabel("Workspace ID").fill("demo");
	await page.getByLabel("Work email").fill("member@example.test");
	await page.locator("#password").fill(password!);
	await page.getByRole("button", { name: "Sign in" }).click();
	await page.getByText("Account and administration").click();
	await expect(page.getByText("Active sessions")).toBeVisible();
	await expect(page.getByRole("button", { name: "Roles" })).toHaveCount(0);
	await page.getByLabel("Display name").fill("Workora test member");
	await page.getByText("Save profile").click();
	await expect(page.getByText("Profile updated.")).toBeVisible();
	await expect(page.getByLabel("Display name")).toHaveValue(
		"Workora test member",
	);
	expect(
		await page.evaluate(
			() => document.documentElement.scrollWidth <= innerWidth,
		),
	).toBeTruthy();
	await page.getByText("Extend current session").click();
	await expect(
		page.getByText("Session renewed for up to ten minutes."),
	).toBeVisible();
	await page.getByText("Sign out here").click();
	await expect(page.getByText("Welcome back")).toBeVisible();
});

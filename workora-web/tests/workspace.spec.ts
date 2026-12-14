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
	await expect(page).toHaveURL(/\/app\/dashboard$/);
	await page.reload();
	await expect(page.getByText("Workspace ID · demo")).toBeVisible();
	await expect(
		page.getByRole("heading", { name: "Current session" }),
	).toBeVisible();
	await expect(
		page.getByRole("heading", { name: "Company announcements" }),
	).toBeVisible();
	expect(
		await page.evaluate(
			() => document.documentElement.scrollWidth <= window.innerWidth,
		),
	).toBeTruthy();
	await page.getByRole("button", { name: "Refresh dashboard" }).click();
	await page.getByRole("link", { name: /My profile/ }).click();
	await page.getByRole("button", { name: "Change password" }).click();
	await page.getByRole("button", { name: "Cancel" }).click();
	await page.getByRole("link", { name: /Dashboard/ }).click();
	await page.getByRole("link", { name: /Manage account/ }).click();
	await page.getByRole("button", { name: "Sign out of all sessions" }).click();
	await expect(
		page.getByRole("heading", { name: "Welcome back" }),
	).toBeVisible();
});

test("dashboard handles denial, recovery and session expiry", async ({
	page,
}) => {
	let status = 403;
	await page.route("**/api/v1/dashboard/summary", (route) =>
		route.fulfill({
			status,
			json:
				status === 200
					? {
							company: "Demo",
							workspace: "demo",
							signedInAt: null,
							expiresAt: null,
							announcements: [
								{
									title: "Office update",
									content: "Welcome",
									publishAt: "2026-12-14T00:00:00Z",
								},
							],
						}
					: {},
		}),
	);
	await page.goto("/app/dashboard");
	await expect(page.getByRole("alert")).toHaveText("Access denied.");
	status = 503;
	await page.getByRole("button", { name: "Try again" }).click();
	await expect(page.getByRole("alert")).toHaveText(
		"Could not reach your workspace.",
	);
	status = 200;
	await page.getByRole("button", { name: "Try again" }).click();
	await expect(page.getByText("Office update")).toBeVisible();
	status = 401;
	await page.getByRole("button", { name: "Refresh dashboard" }).click();
	await expect(page).toHaveURL(/\/auth\/login$/);
	await expect(page.getByText("Office update")).toHaveCount(0);
});

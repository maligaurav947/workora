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
	await page.getByRole("link", { name: /Employee self-service/ }).click();
	await page.reload();
	await expect(page.getByText("Review queue")).toHaveCount(0);
	await page
		.getByLabel("What do you need?")
		.fill("Employment letter " + test.info().project.name);
	await page.getByRole("button", { name: "Submit request" }).click();
	await expect(page.getByText("Request submitted.")).toBeVisible();
	await expect(
		page.getByText("Employment letter " + test.info().project.name),
	).toBeVisible();
	await expect(page.getByText("My request report")).toBeVisible();
	expect(
		await page.evaluate(
			() => document.documentElement.scrollWidth <= innerWidth,
		),
	).toBeTruthy();
	await page.getByLabel("From", { exact: true }).fill("2001-01-01");
	await page.getByLabel("Through").fill("2001-01-31");
	await page.getByRole("button", { name: "Apply dates" }).click();
	await expect(page.getByText("Total requests · 0")).toBeVisible();
	await page.getByRole("link", { name: /Dashboard/ }).click();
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
	await page.getByRole("link", { name: /My profile/ }).click();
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

test("workforce self-service keeps HR and payroll preparation private", async ({
	page,
}) => {
	const password = process.env.WORKORA_FIXTURE_PASSWORD;
	test.skip(
		!password || process.env.WORKORA_WORKFORCE_UI !== "yes",
		"Requires workforce-fixture.sql",
	);
	await page.goto("/");
	await page.getByLabel("Workspace ID").fill("demo");
	await page.getByLabel("Work email").fill("member@example.test");
	await page.locator("#password").fill(password!);
	await page.getByRole("button", { name: "Sign in" }).click();
	await expect(page.getByText("No publications yet.")).toBeVisible();
	await expect(
		page.getByRole("link", { name: "Reports", exact: true }),
	).toHaveCount(0);
	await page.getByRole("link", { name: "Open updates" }).click();
	await expect(
		page.getByRole("heading", { name: "Notification center" }),
	).toBeVisible();
	await page.getByRole("link", { name: /Dashboard/ }).click();
	await expect(page.getByText("Publish a policy or notice")).toHaveCount(0);
	await expect(page.getByText("Download summary CSV")).toHaveCount(0);
	await page.getByRole("link", { name: /Workforce and payroll/ }).click();
	await page.reload();
	await expect(
		page.getByRole("heading", { name: "Synthetic Member" }),
	).toBeVisible();
	await expect(page.getByText("Add employee")).toHaveCount(0);
	await expect(page.getByText("Import employees", { exact: true })).toHaveCount(
		0,
	);
	await page.getByText("Birthday privacy").click();
	await page.getByLabel("Month and day (MM-DD)").fill("02-29");
	await page.getByRole("button", { name: "Share month and day" }).click();
	await expect(page.getByText("Changes saved.")).toBeVisible();
	await page.reload();
	await page.getByText("Birthday privacy").click();
	await expect(page.getByLabel("Month and day (MM-DD)")).toHaveValue("02-29");
	await page.getByRole("button", { name: "Stop sharing" }).click();
	await expect(page.getByText("Changes saved.")).toBeVisible();
	for (const [tab, heading] of [
		["Attendance", "Shifts and attendance"],
		["Leave", "Leave and holidays"],
		["Payroll", "Payroll"],
	]) {
		await page.getByRole("button", { name: tab, exact: true }).click();
		await expect(
			page.getByRole("heading", { name: new RegExp(heading) }).first(),
		).toBeVisible();
		expect(
			await page.evaluate(
				() => document.documentElement.scrollWidth <= innerWidth,
			),
		).toBeTruthy();
	}
	await expect(page.getByText("Create frozen draft")).toHaveCount(0);
	await expect(
		page.getByText("No visible payslip for this period."),
	).toBeVisible();
});

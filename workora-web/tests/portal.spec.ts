import { test, expect } from "@playwright/test";

test("HR workspace navigation and directory for 100 employees", async ({
	page,
}, info) => {
	const rights = ["employees.manage", "attendance.manage"];
	const employees = Array.from({ length: 100 }, (_, i) => ({
		id: String(i + 1),
		code: `EMP-${String(i + 1).padStart(5, "0")}`,
		name: `Member ${i + 1}`,
		joined: "2024-01-10",
		active: i !== 99,
		details: { managerId: i ? "1" : null, departmentId: i % 2 ? "dev" : "hr" },
	}));
	await page.route("**/api/v1/dashboard/summary", (r) =>
		r.fulfill({
			json: {
				company: "Example Studio",
				workspace: "demo",
				announcements: [],
				rights,
			},
		}),
	);
	await page.route("**/api/v1/workforce?*", (r) =>
		r.fulfill({
			json: {
				rights,
				employees,
				org: [
					{ id: "dev", name: "Engineering", kind: "departments" },
					{ id: "hr", name: "People", kind: "departments" },
				],
				employeeId:
					new URL(r.request().url()).searchParams.get("employeeId") ?? "1",
				docs: [],
				history: [
					{ effectiveUtc: "2026-01-01", name: "Test history", active: true },
				],
				shifts: [
					{
						id: "s",
						day: "2026-01-12",
						startUtc: "2026-01-12T08:00:00Z",
						endUtc: "2026-01-12T16:00:00Z",
						events: [],
						hours: {
							minutes: 470,
							late: 10,
							early: 0,
							extra: 0,
							open: false,
							last: "out",
						},
					},
				],
				reviewQueue: [{employeeId:"2",kind:"Overtime",oldest:"2026-01-12",count:1}],
				requests: new URL(r.request().url()).searchParams.get("employeeId")==="2"
					? [{id:"overtime",kind:"Overtime",day:"2026-01-12",status:"Pending",minutes:30,canReview:true}] : [],
				types: [],
				holidays: [],
				calendar: [],
			},
		}),
	);
	await page.route("**/api/v1/workforce/overview?*", (r) =>
		r.fulfill({
			json: {
				metrics: {
					"Opted-in birthdays on date": 2,
					"Active employees now": 99,
					"Pending attendance this month": 3,
					"Present on date": 90,
					"Late arrivals on date": 10,
					"Absent on date": 4,
				},
				canExport: true,
				departments: { Engineering: 49, People: 50 },
				holidays: [],
				publications: [],
			},
		}),
	);
	await page.goto("/app/dashboard");
	await expect(page.getByText("Headcount by department")).toBeVisible();
	await expect(page.getByText("Active staff", { exact: true })).toBeVisible();
	await expect(
		page.getByText("Pending this month", { exact: true }),
	).toBeVisible();
	await expect(
		page.getByText("Opted-in birthdays", { exact: true }),
	).toBeVisible();
	expect(
		await page.evaluate(
			() => document.documentElement.scrollWidth <= innerWidth,
		),
	).toBeTruthy();
	const mobile = info.project.name === "mobile";
	async function visit(name: string) {
		if (mobile) await page.getByRole("button", { name: "Open menu" }).click();
		await page
			.getByRole("navigation", { name: "Main navigation" })
			.getByRole("link", { name, exact: true })
			.click();
	}
	if (!mobile) {
		await page.getByRole("button", { name: "Collapse sidebar" }).click();
		await page.getByRole("button", { name: "Expand sidebar" }).click();
	}
	await page.getByLabel("Color theme").selectOption("dark");
	await visit("Employees");
	await page.reload();
	await expect(page.getByLabel("Color theme")).toHaveValue("dark");
	const directory = page.getByRole("region", { name: "Employee directory" });
	await expect(directory.getByText("100 of 100")).toBeVisible();
	await expect(
		page.getByRole("heading", { level: 1, name: "Employees" }),
	).toBeVisible();
	await expect(directory.locator(".initials").first()).toHaveText("M1");
	if (mobile)
		expect(
			await directory
				.locator(".table-wrap")
				.evaluate((node) => node.scrollWidth <= node.clientWidth),
		).toBeTruthy();
	await expect(
		page.getByText("Import employees", { exact: true }),
	).toBeVisible();
	await directory.getByText("Reporting hierarchy").click();
	await directory.getByRole("button", { name: "99 reports →" }).click();
	await expect(directory.getByText("99 direct reports")).toBeVisible();
	await directory.getByText("Reporting hierarchy").click();
	await directory.getByLabel("Next page").click();
	await directory
		.getByRole("button", { name: "Member 12", exact: true })
		.click();
	await expect(page.getByRole("heading", { name: "Member 12" })).toBeVisible();
	await page.getByRole("button", { name: "History", exact: true }).click();
	await expect(page.getByText("Employment history")).toBeVisible();
	await directory.getByLabel("Department").selectOption("dev");
	await expect(directory.getByText("50 of 100")).toBeVisible();
	await directory.getByLabel("Status").selectOption("inactive");
	await expect(directory.getByText("1 of 100", { exact: true })).toBeVisible();
	await directory.getByRole("searchbox").fill("missing");
	await expect(directory.getByText(/No matching employees/)).toBeVisible();
	await directory.getByRole("searchbox").fill("EMP-00100");
	await expect(
		directory.getByRole("button", { name: "Member 100", exact: true }),
	).toBeVisible();
	expect(
		await page.evaluate(
			() => document.documentElement.scrollWidth <= innerWidth,
		),
	).toBeTruthy();
	await directory.getByRole("button", {name:"Clear filters"}).click();
	await expect(directory.getByText("100 of 100")).toBeVisible();
	await visit("Attendance");
	const report = page.getByRole("region", { name: "Monthly attendance" });
	await expect(report).toContainText("7h 50m");
	await report.getByLabel("Show shifts").selectOption("open");
	await expect(report).toContainText("0 of 1 shifts");
	await page.getByText("Pending reviews · 1").click();
	await page.getByLabel("Find a pending review").fill("overtime");
	await page.getByRole("button", { name: /Review Overtime for Member 2 ·/ }).click();
	await expect(page.locator('[data-review="Overtime"]')).toBeFocused();
	await visit("Reports");
	await expect(
		page.getByRole("link", { name: "Download Excel" }),
	).toBeVisible();
	await expect(
		page.getByRole("button", { name: "Print / Save PDF" }),
	).toBeVisible();
	await expect(page.getByText("Attendance on selected date")).toBeVisible();
	await visit("Documents");
	await expect(page.getByText("Policies and notices")).toBeVisible();
});

test("pending owner gets security guidance without a management menu", async ({
	page,
}) => {
	await page.route("**/api/v1/dashboard/summary", (r) =>
		r.fulfill({
			json: {
				company: "Demo",
				workspace: "demo",
				announcements: [],
				rights: [],
				setupRequired: true,
			},
		}),
	);
	await page.route("**/api/v1/workforce/overview?*", (r) =>
		r.fulfill({
			json: { metrics: {}, departments: {}, holidays: [], publications: [] },
		}),
	);
	await page.goto("/app/dashboard");
	await expect(
		page.getByRole("link", { name: /Open security settings/ }),
	).toHaveAttribute("href", "/app/settings");
	await expect(page.getByRole("link", { name: "Administration" })).toHaveCount(
		0,
	);
});

test("recruiter submits a typed internal hiring request", async ({ page }) => {
	await page.route("**/api/v1/dashboard/summary", (r) =>
		r.fulfill({
			json: {
				company: "Example Studio",
				workspace: "demo",
				rights: ["recruitment.request"],
				announcements: [],
			},
		}),
	);
	await page.route("**/api/v1/employee-services*", (r) =>
		r.fulfill({
			json: {
				canRequestHiring: true,
				hiringPlan: [
					{ title: "Engineer", pending: 2, approved: 3 },
					{ title: "Accountant", pending: 1, approved: 0 },
				],
				requests: [],
				notifications: [],
				inbox: null,
				report: [],
				from: "2026-01-01",
				to: "2026-01-31",
			},
		}),
	);
	await page.route("**/api/v1/requests", (r) => r.fulfill({ status: 204 }));
	await page.goto("/app/services");
	const plan = page.getByRole("region", {name: "My hiring plan"});
	await expect(plan.getByRole("status")).toHaveText("3 approved · 3 pending");
	const filter = plan.getByRole("searchbox");
	await filter.fill("ENGINE");
	await expect(plan.getByRole("status")).toHaveText("3 approved · 2 pending");
	await expect(plan.getByText("Accountant")).toHaveCount(0);
	await filter.fill("unknown");
	await expect(plan.getByRole("status")).toContainText("No matching titles");
	await filter.clear();
	await expect(plan.getByText("Accountant")).toBeVisible();
	expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
	await page.getByLabel("Request type").selectOption("hiring");
	await page.getByLabel("Job title", { exact: true }).fill("Engineer");
	await page.getByLabel("Number of positions").fill("2");
	await page.getByLabel("Business justification").fill("New team");
	const submitted = page.waitForRequest("**/api/v1/requests");
	await page.getByRole("button", { name: "Submit request" }).click();
	expect((await submitted).postDataJSON()).toMatchObject({
		jobTitle: "Engineer",
		headcount: 2,
		details: "New team",
	});
	await expect(page.getByText("Request submitted.")).toBeVisible();
});

test("appearance follows the device, persists and respects page permissions", async ({page}) => {
	await page.route("**/api/v1/dashboard/summary", r => r.fulfill({json:{
		company:"Example Studio", workspace:"demo", rights:[], announcements:[]
	}}));
	await page.route("**/api/v1/workforce/overview?*", r => r.fulfill({json:{
		metrics:{}, departments:{}, holidays:[], publications:[]
	}}));
	await page.emulateMedia({colorScheme:"dark", reducedMotion:"reduce"});
	await page.goto("/app/dashboard");
	const picker = page.getByLabel("Color theme");
	await expect(picker).toHaveValue("system");
	const surface = page.locator(".portal-bar");
	if ((page.viewportSize()?.width ?? 0) > 920) {
		await page.getByRole("button",{name:"Collapse sidebar"}).click();
		await page.reload();
		await expect(page.locator(".portal")).toHaveClass(/compact/);
		await page.getByRole("button",{name:"Expand sidebar"}).click();
	}
	await expect(surface).toHaveCSS("background-color","rgb(21, 39, 53)");
	await page.emulateMedia({colorScheme:"light"});
	await expect(surface).toHaveCSS("background-color","rgb(255, 255, 255)");
	await picker.selectOption("dark");
	await page.reload();
	await expect(surface).toHaveCSS("background-color","rgb(21, 39, 53)");
	await page.keyboard.press("Control+k");
	const finder = page.getByRole("dialog",{name:"Find a page"});
	const input = finder.getByLabel("Search pages");
	await expect(input).toBeFocused();
	await expect(finder.getByRole("link",{name:/Reports/})).toHaveCount(0);
	await page.keyboard.press("ArrowDown");
	await expect(finder.getByRole("link").first()).toBeFocused();
	await page.keyboard.press("ArrowDown");
	await expect(finder.getByRole("link").nth(1)).toBeFocused();
	await page.keyboard.press("ArrowUp");
	await page.keyboard.press("ArrowUp");
	await expect(input).toBeFocused();
	await input.fill("nonsense");
	await expect(finder.getByText(/No pages found/)).toBeVisible();
	await page.keyboard.press("Escape");
	await expect(finder).toBeHidden();
	await page.getByRole("button",{name:"Find a page"}).click();
	await expect(input).toHaveValue("");
	await input.fill("documents");
	await page.keyboard.press("Enter");
	await expect(page).toHaveURL(/\/app\/documents$/);
	await expect(page.getByRole("heading",{name:"Documents"})).toBeVisible();
});

test("login and recovery use the same accessible theme", async ({page}) => {
	await page.route("**/api/v1/dashboard/summary", r=>r.fulfill({status:401}));
	await page.goto("/auth/login");
	await page.getByLabel("Color theme").selectOption("light");
	await page.getByRole("button",{name:"Forgot password?"}).click();
	await expect(page.getByRole("heading",{name:"Forgot password?"})).toBeVisible();
	await expect(page.locator(".auth-shell")).toHaveCSS("color","rgb(18, 45, 64)");
	await page.getByLabel("Color theme").selectOption("dark");
	await expect(page.locator(".auth-shell")).toHaveCSS("color","rgb(240, 246, 250)");
	await page.getByText("Back to sign in").click();
	await expect(page.getByLabel("Color theme")).toHaveValue("dark");
});

test("all workspace routes fit a narrow or desktop viewport and preserve company color", async ({ page }, info) => {
	const mobile = info.project.name === "mobile";
	if (mobile) await page.setViewportSize({width:320,height:760});
	const rights = ["employees.manage","leave.manage","attendance.manage","payroll.prepare","recruitment.request","requests.review","company.edit"];
	const company = "North Coast International Engineering Services";
	await page.route("**/api/v1/**", (route) => {
		const path = new URL(route.request().url()).pathname.split("/").pop();
		const responses:Record<string,unknown> = {
			summary:{company,workspace:"demo",theme:"plum",rights,announcements:[]},
			overview:{metrics:{"Active employees now":100},departments:{Engineering:100},holidays:[],publications:[],canExport:true},
			administration:{secure:true,rights,legalName:company,theme:"plum",items:[],roles:[],users:[],permissions:[]},
			profile:{displayName:"Demo",email:"demo@example.test",emailConfirmed:true,twoFactorEnabled:true},
			sessions:[],
			"employee-services":{canRequestHiring:true,requests:[],inbox:[],notifications:[],report:[],from:"2026-01-01",to:"2026-01-31"},
			workforce:{rights,employees:[{name:"Demo Employee",id:"1",code:"EMP-001",active:true,joined:"2025-01-01"}],employeeId:"1",docs:[],history:[],org:[],shifts:[],requests:[],types:[],holidays:[],calendar:[],report:[],reviewQueue:[]},
		};
		return route.fulfill({json:responses[path ?? ""] ?? []});
	});
	for (const route of ["dashboard","employees","attendance","leave","payroll","documents","reports","services","notifications","settings","profile"]) {
		await page.goto("/app/"+route);
		await expect(page.locator(".portal-content h1").first()).toBeVisible();
		await expect(page.getByText(/Loading (profile|workforce|overview|requests|settings|updates)…/)).toHaveCount(0);
		if(route === "services") await page.getByLabel("Request type").selectOption("hiring");
		if(route === "profile") await page.getByRole("button",{name:"Change password"}).click();
		await expect(page.locator(".portal")).toHaveAttribute("data-brand","plum");
		expect(await page.locator(".portal").evaluate(el=>getComputedStyle(el).getPropertyValue("--brand").trim().toLowerCase())).toBe("#833a76");
		expect(await page.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth),route).toBeTruthy();
	}
});

test("session and illustration load independently with reduced motion", async ({page}) => {
	await page.emulateMedia({reducedMotion:"reduce",colorScheme:"dark"});
	const session = Promise.withResolvers<void>();
	const image = Promise.withResolvers<void>();
	await page.route("**/api/v1/dashboard/summary", async r => {
		await session.promise;
		await r.fulfill({status:401});
	});
	await page.route("**/workora-city.svg", async r => {
		await image.promise;
		await r.abort();
	});
	await page.goto("/auth/login",{waitUntil:"domcontentloaded"});
	await expect(page.locator(".sk-form .sk-field").first()).toBeVisible();
	await expect(page.locator(".sk-body")).toHaveCSS("animation-name","none");
	await expect(page.locator(".skyline[data-state=pending]")).toBeVisible();
	session.resolve();
	await expect(page.getByLabel("Workspace ID")).toBeVisible();
	await expect(page.locator(".sk")).toHaveCount(0);
	image.resolve();
	await expect(page.locator(".skyline")).toHaveCount(0);
	await expect(page.getByText("Workora",{exact:true})).toBeVisible();
});

test("report skeleton clears on failure and empty retry", async ({page}) => {
	const response = Promise.withResolvers<void>();
	await page.route("**/api/v1/dashboard/summary", r=>r.fulfill({json:{
		company:"Demo",workspace:"demo",rights:[],announcements:[]
	}}));
	let failed = false;
	await page.route("**/api/v1/workforce/overview?*", async r=>{
		await response.promise;
		if (!failed) {
			failed = true;
			return r.fulfill({status:503});
		}
		return r.fulfill({json:{metrics:{},departments:{},holidays:[],publications:[]}});
	});
	await page.goto("/app/reports");
	await expect(page.locator(".sk-reports .sk-chart")).toBeVisible();
	expect(await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
	response.resolve();
	await expect(page.getByRole("alert")).toContainText("unavailable");
	await expect(page.locator(".sk")).toHaveCount(0);
	await page.getByRole("button",{name:"Retry"}).click();
	await expect(page.getByText(/Workforce reports require/)).toBeVisible();
	await expect(page.locator(".sk")).toHaveCount(0);
});

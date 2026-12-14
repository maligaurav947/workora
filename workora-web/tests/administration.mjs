// Destructive only to a disposable, freshly seeded development fixture. Never use hosted data.
import { request } from "playwright";
import { randomUUID, randomBytes, createHmac } from "node:crypto";
import { readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";
import { setTimeout as delay } from "node:timers/promises";
import assert from "node:assert/strict";
const folder = process.env.Mail__Pickup;
const password = process.env.WORKORA_FIXTURE_PASSWORD;
assert(folder && password && process.env.DISPOSABLE_WORKORA === "yes");
const email = "member@example.test";
const context = () =>
	request.newContext({
		baseURL:
			"https://localhost:" + Number(process.env.TEST_PORT ?? 7242) + "/api/v1/",
		ignoreHTTPSErrors: true,
		extraHTTPHeaders: { "X-Workora": "web" },
	});
const client = await context();
const second = await context();
async function call(path, data, status = 200, agent = client) {
	const r = await agent.fetch(path, {
		method: data ? "POST" : "GET",
		data,
		maxRedirects: 0,
	});
	assert.equal(r.status(), status, path + " returned " + r.status());
	console.log(path, status);
	if (status === 200 || status === 201) return r.json();
}
async function token(recipient, subject) {
	for (let i = 0; i < 50; i++) {
		for (const file of readdirSync(folder)) {
			const message = readFileSync(join(folder, file), "utf8").split("\n");
			if (message[0] === recipient && message[1] === subject)
				return message.at(-1);
		}
		await delay(200);
	}
	throw new Error("No test message");
}
function totp(secret, offset) {
	const bits = [...secret]
		.map((c) =>
			"ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"
				.indexOf(c)
				.toString(2)
				.padStart(5, "0"),
		)
		.join("");
	const key = Buffer.from(
		bits.match(/.{8}/g).map((s) => Number.parseInt(s, 2)),
	);
	const counter = Buffer.alloc(8);
	counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000) + offset));
	const digest = createHmac("sha1", key).update(counter).digest();
	return String(
		(digest.readUInt32BE(digest[19] & 15) & 0x7fffffff) % 1000000,
	).padStart(6, "0");
}
const login = { workspace: "demo", email, password };
const admin = "administration";
await call("auth/login", login, 204);
await call(admin + "/audit", null, 403);
await call(admin + "/register", { name: "Rejected", slug: "rejected" }, 403);
await call("auth/send-verification", {}, 202);
const proof = { token: await token(email, "Verify email") };
await call("auth/verify-email", proof, 204);
await call("auth/verify-email", proof, 400);
const { secret } = await call("auth/mfa/setup", { password });
const code = totp(secret, -1);
await call("auth/mfa/verify", { code, password: "" }, 204);
await call("auth/me", null, 401);
await call("auth/login", { ...login, code }, 401);
await call("auth/login", { ...login, code: totp(secret, 0) }, 204);
const company = { name: "Integration Studio", slug: "integration" };
await call(admin + "/register", company, 201);
await call(admin + "/roles", { name: "Escalate", grants: [] }, 403);
await delay(61000);
await call(
	"auth/login",
	{ ...login, workspace: company.slug, code: totp(secret, 0) },
	204,
	second,
);
const owner = (path, data, status) => call(admin + path, data, status, second);
const info = await owner("");
await owner("/company", { name: "Renamed", version: info.version }, 204);
await owner("/company", { name: "Stale", version: info.version }, 409);
for (const kind of ["departments", "branches", "locations", "designations"]) {
	await owner("/items/" + kind, { name: "Alpha" }, 204);
	const row = (await owner("")).items.find((x) => x.kind === kind);
	await owner("/items/" + kind, { ...row, name: "Beta", active: false }, 204);
}
await owner(
	"/roles",
	{ name: "Invalid", grants: ["settings.roles.manage"] },
	400,
);
await owner("/roles", { name: "Editor", grants: ["departments.manage"] }, 204);
const invited = "new@example.test";
await owner("/users", { email: invited }, 202);
const snapshot = await owner("");
const member = snapshot.users.find((m) => m.email === invited);
await owner(
	"/access",
	{
		id: member.id,
		active: true,
		roleId: snapshot.roles[0].id,
		version: member.version,
	},
	204,
);
assert((await owner("/audit")).some((e) => e.action === "membership.updated"));
const outsider = await call(admin);
assert(!outsider.users && !outsider.roles && !outsider.items.length);
const third = await context();
const reset = {
	email: invited,
	password: "Ax!9" + randomBytes(20).toString("hex"),
	token: await token(invited, "Reset password"),
};
await call("auth/reset-password", reset, 204, third);
await call("auth/reset-password", reset, 400, third);
await call(
	"auth/login",
	{ email: invited, password: reset.password, workspace: company.slug },
	204,
	third,
);
const submission = { id: randomUUID(), details: "Request employment letter" };
const services = "employee-services";
const action = "requests/" + submission.id;
await call("requests", submission, 204, third);
await call("requests", submission, 204, third);
await call(action + "/approve", {}, 403, third);
assert.equal((await call(services)).requests.length, 0);
assert.equal((await call(services, null, 200, third)).inbox, null);
const queue = await call(services, null, 200, second);
assert.equal(queue.inbox.length, 1);
assert.equal(queue.inbox[0].id, submission.id);
assert.deepEqual(queue.report, [{ status: "Pending", count: 1 }]);
await call(action + "/approve", {}, 204, second);
await call(action + "/reject", {}, 409, second);
await call("notifications/" + submission.id + "/read", {}, 404, second);
const mine = await call(services, null, 200, third);
assert.equal(mine.notifications[0].status, "Approved");
assert.equal(mine.company, false);
assert.deepEqual(mine.report, [{ status: "Approved", count: 1 }]);
await call("notifications/" + submission.id + "/read", {}, 204, third);
assert.equal((await call(services, null, 200, third)).notifications.length, 0);
await call(admin + "/items/departments", { name: "Needs MFA" }, 403, third);
const enrolled = await call(
	"auth/mfa/setup",
	{ password: reset.password },
	200,
	third,
);
await call(
	"auth/mfa/verify",
	{ code: totp(enrolled.secret, -1), password: "" },
	204,
	third,
);
await call(
	"auth/login",
	{
		email: invited,
		password: reset.password,
		workspace: company.slug,
		code: totp(enrolled.secret, 0),
	},
	204,
	third,
);
await call(admin + "/items/departments", { name: "Delegated" }, 204, third);
await call(admin + "/items/branches", { name: "Denied" }, 403, third);
await call(admin + "/audit", null, 403, third);
await owner("/roles", { ...snapshot.roles[0], grants: [] }, 204);
await call(admin + "/items/departments", { name: "Revoked" }, 403, third);
await call("auth/forgot-password", { email }, 202);
await call(
	"auth/reset-password",
	{
		email,
		password: reset.password,
		token: await token(email, "Reset password"),
	},
	204,
	third,
);
await call("auth/me", null, 401);
await call("auth/me", null, 401, second);
await Promise.all([client.dispose(), second.dispose(), third.dispose()]);

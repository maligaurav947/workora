import { expect, test } from "vitest";
import { parseBatch } from "./Batch";
import type { State } from "./model";
const fixture = {
	employees: [{ id: "id", code: "EMP-1", active: true }],
	org: [
		{ name: "Design", id: "d", kind: "departments" },
		{ name: "Artist", id: "a", kind: "designations" },
	],
	types: [{ id: "flex", name: "Flexible" }],
} as unknown as State;

test("imports a member with a comma in their name from tab-separated columns", () => {
	expect(
		parseBatch(
			"employee",
			"test@example.test\tDoe, Sam\t2026-03-08\tDesign\tArtist",
			fixture,
		)[0],
	).toMatchObject({ departmentId: "d", designationId: "a", name: "Doe, Sam" });
});
test("roster keeps local work dates and explicit offsets", () => {
	expect(
		parseBatch(
			"shift",
			"EMP-1,2026-03-08T22:00+05:30,2026-03-09T06:00+05:30,10,yes",
			fixture,
		)[0],
	).toMatchObject({ day: "2026-03-08", employeeId: "id", remote: true });
	expect(() =>
		parseBatch(
			"shift",
			"EMP-1,2026-03-08T22:00,2026-03-09T06:00,10,no",
			fixture,
		),
	).toThrow();
});
test("leave batches reject unknown codes and impossible dates", () => {
	expect(() =>
		parseBatch("expire", "EMP-1,Flexible,2026-02-30,0.5", fixture),
	).toThrow();
	expect(() =>
		parseBatch("accrue", "UNKNOWN,Flexible,2026-02-28,1", fixture),
	).toThrow();
	expect(
		parseBatch("accrue", "EMP-1,Flexible,2026-02-28,0.5", fixture)[0],
	).toMatchObject({ units: 0.5, typeId: "flex" });
});
test("draft rows require all reviewed inputs", () => {
	expect(() =>
		parseBatch("run", "EMP-1,2026-04,22,360,April", fixture),
	).toThrow();
	expect(
		parseBatch(
			"run",
			"EMP-1,2026-04,22,360,April,50,10,2,3,4,5,6,7",
			fixture,
		)[0],
	).toMatchObject({
		day: "2026-04-01",
		adjustments: { bonus: 50, settlement: 7, tds: 5 },
	});
});

import { expect, test } from "vitest";
import { navigation } from "./Portal";
import { directoryPage } from "../features/workforce/EmployeeList";

function labels(...rights: string[]) {
	return navigation(rights).flatMap((group) =>
		group.items.map((item) => item[1]),
	);
}
test("member navigation does not advertise company or payroll tools", () => {
	const items = labels();
	expect(items).toContain("Payslips");
	expect(items).toContain("Security");
	for (const label of ["Reports", "Payroll", "Administration", "Employees"])
		expect(items).not.toContain(label);
});
test("HR, attendance and payroll navigation reflect separate grants", () => {
	expect(labels("employees.manage")).toContain("Employees");
	expect(labels("attendance.manage")).toContain("Reports");
	expect(labels("payroll.prepare")).toContain("Payroll");
	expect(labels("payroll.prepare")).not.toContain("Reports");
});
test("directory paging clamps after records disappear and status matches exactly", () => {
	const employees = Array.from({ length: 100 }, (_, i) => ({
		name: `Test ${i}`,
		code: `EMP-${i}`,
		joined: "2026-01-01",
		id: String(i),
		active: i !== 99,
	}));
	expect(directoryPage(employees, "", "", "active", 99).rows).toHaveLength(9);
	expect(directoryPage(employees, " emp-99 ", "", "inactive", 0).rows).toEqual([
		employees[99],
	]);
	expect(directoryPage(employees, "", "", "inactive", 1).page).toBe(0);
});

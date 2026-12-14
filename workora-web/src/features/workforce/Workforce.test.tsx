// @vitest-environment jsdom
import {
	cleanup,
	fireEvent,
	render,
	screen,
	waitFor,
} from "@testing-library/react";
import { afterEach, expect, test, vi } from "vitest";
import { Payroll } from "./Payroll";
import { Leave } from "./Time";
import type { State } from "./model";
const base: State = {
	rights: [],
	own: false,
	employeeId: "1",
	employees: [],
	org: [],
	docs: [],
	history: [],
	calendar: [],
	requests: [],
	types: [],
	holidays: [],
	shifts: [],
	device: false,
	vault: false,
	geofence: false,
	report: null,
};
afterEach(cleanup);
test("payroll input amounts are explicit and scoped to the selected month", async () => {
	const send = vi.fn().mockResolvedValue(undefined);
	render(
		<Payroll
			month="2025-05"
			send={send}
			data={{
				...base,
				rights: ["payroll.prepare"],
				salary: {
					month: "2025-05-01",
					currency: "INR",
					basic: 4000,
					allowance: 400,
				},
			}}
		/>,
	);
	const submit = screen.getByText("Create frozen draft");
	fireEvent.click(submit);
	expect(send).not.toHaveBeenCalled();
	const inputs = submit.closest("form")?.querySelectorAll("input");
	for (const input of inputs ?? [])
		fireEvent.change(input, {
			target: {
				value:
					(
						{
							reference: "Trial",
							minimumMinutes: "240",
							divisor: "4",
							pf: "75",
						} as Record<string, string>
					)[input.name] ?? "0",
			},
		});
	fireEvent.click(submit);
	await waitFor(() =>
		expect(send).toHaveBeenCalledWith(
			"run",
			expect.objectContaining({
				day: "2025-05-01",
				minimumMinutes: 240,
				divisor: 4,
				adjustments: expect.objectContaining({ pf: 75 }),
			}),
		),
	);
});
test("employee cannot prepare own pay or approve own leave", () => {
	const send = vi.fn();
	const data = {
		...base,
		rights: ["payroll.prepare", "leave.manage"],
		own: true,
		requests: [
			{
				id: "2",
				kind: "Leave",
				status: "Pending",
				day: "2025-05-03",
				minutes: 0,
				canReview: false,
			},
		],
	};
	render(
		<>
			<Leave month="2025-05" data={data} send={send} />
			<Payroll month="2025-05" data={data} send={send} />
		</>,
	);
	expect(screen.queryByText("Approve")).toBeNull();
	expect(screen.queryByText("Salary version")).toBeNull();
	expect(screen.getByText("Cancel leave")).toBeTruthy();
});

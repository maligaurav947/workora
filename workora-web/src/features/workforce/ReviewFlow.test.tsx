// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";
import { ReviewQueue } from "./ReviewQueue";
import { Payroll } from "./Payroll";
import type { State } from "./model";

afterEach(cleanup);

const data: State = {
	rights: ["attendance.manage"], employeeId: "a", own: false,
	employees: [{id:"a",name:"Asha",active:true,code:"E-1",joined:"2025-01-01"}],
	reviewQueue: [{employeeId:"a", kind:"Overtime", count:2, oldest:"2025-03-01"}],
	docs: [], report:null, device:false, geofence:false, vault:false, org:null,
	history:[], shifts:[], calendar:[], holidays:[], types:[], requests:[],
};

it("opens only the selected employee and request kind, with no decision", () => {
	const open = vi.fn();
	const view = render(<ReviewQueue data={data} leave={false} open={open}/>);
	fireEvent.click(screen.getByText("Pending reviews · 2"));
	const search = screen.getByLabelText("Find a pending review");
	fireEvent.change(search, {target:{value:"missing"}});
	expect(screen.getByText("No matching reviews.")).toBeTruthy();
	fireEvent.change(search, {target:{value:"E-1"}});
	fireEvent.click(screen.getByRole("button", {name:/Review Overtime for Asha/}));
	expect(open).toHaveBeenCalledWith("a", "Overtime");
	view.rerender(<ReviewQueue data={{...data,rights:[]}} leave={false} open={open}/>);
	expect(view.container.textContent).toBe("");
});

it("prevents starting a payroll draft while workforce decisions are pending", () => {
	const payroll = {...data, rights:["payroll.prepare"], salary:{basic:1000,allowance:0,currency:"USD",month:"2025-03-01"}};
	const send = vi.fn();
	const view = render(<Payroll data={{...payroll,payrollBlockedByRequests:true}} month="2025-03" send={send}/>);
	expect(screen.queryByText("Create frozen draft")).toBeNull();
	view.rerender(<Payroll data={payroll} month="2025-03" send={send}/>);
	expect(screen.getByText("Create frozen draft")).toBeTruthy();
	expect(send).not.toHaveBeenCalled();
});

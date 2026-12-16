import { expect, it } from "vitest";
import { reviewsFor } from "./ReviewQueue";
import type { PendingReview } from "./model";

const staff = [{id:"a",name:"Ada",code:"EMP-001",active:true,joined:"2025-01-01"}];
const rows: PendingReview[] = [
	{employeeId:"a",kind:"Correction",count:1,oldest:"2025-05-01"},
	{employeeId:"a",kind:"Leave",count:3,oldest:"2025-05-02"},
	{employeeId:"a",kind:"Overtime",count:2,oldest:"2025-05-03"},
];

it("keeps the two review lists separate and retains work date order", () => {
	expect(reviewsFor(rows,false,"",staff).map(row=>row.kind)).toEqual(["Correction","Overtime"]);
	expect(reviewsFor(rows,true," EMP-001 ",staff).map(row=>row.count)).toEqual([3]);
});
it("matches names and request kinds without displaying unknown employees", () => {
	expect(reviewsFor(rows,false,"Ada",staff)).toHaveLength(2);
	expect(reviewsFor(rows,false,"over",staff)[0].count).toBe(2);
	expect(reviewsFor(rows,true,"",[])).toHaveLength(0);
	expect(reviewsFor(rows,true,"",[{...staff[0],active:false}])).toHaveLength(0);
});

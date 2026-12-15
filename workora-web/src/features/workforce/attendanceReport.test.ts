import { it, expect } from "vitest";
import { attendanceReport } from "./attendanceReport";
const shift = {
	minutes: 510,
	late: 12,
	early: 0,
	extra: 30,
	open: false,
	last: "out",
};
it("excludes open shifts and counts pending clock-outs separately", () => {
	expect(
		attendanceReport([shift, { ...shift, open: true, last: "break" }]),
	).toEqual({
		...{ minutes: 510, late: 12, early: 0, extra: 30 },
		open: 1,
		recorded: 1,
		lateDays: 1,
		earlyDays: 0,
	});
});
it("includes approved corrected time without treating empty shifts as absences", () => {
	const blank = {
		minutes: 0,
		late: 0,
		early: 0,
		extra: 0,
		open: false,
		last: null,
	};
	expect(
		attendanceReport([
			blank,
			{ ...blank, minutes: 240 },
			{ ...shift, early: 10 },
		]),
	).toMatchObject({ minutes: 750, recorded: 2, earlyDays: 1, early: 10 });
});

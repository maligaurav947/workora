import { expect, it } from "vitest";
import { reportCsv } from "./Overview";

it("separates current headcount from dated measures and quotes department names", () => {
	const csv = reportCsv("2026-01-15", {
		metrics: { "Present on date": 3 },
		departments: { "  =1+1": 4, 'Sales, "Global"': 7 },
		editor: false,
		publications: [],
		holidays: [],
	});
	expect(csv).toContain('"2026-01-15","Summary","Present on date","3"');
	expect(csv).toContain('"Current department","\'  =1+1","4"');
	expect(csv).toContain('"Sales, ""Global"""');
});

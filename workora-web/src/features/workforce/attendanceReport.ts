import type { Props } from "./model";

type Hours = Props["data"]["shifts"][number]["hours"];
export function attendanceReport(rows: Hours[]) {
	const total = {
		minutes: 0,
		late: 0,
		early: 0,
		extra: 0,
		open: 0,
		recorded: 0,
		lateDays: 0,
		earlyDays: 0,
	};
	for (const row of rows) {
		if (row.open) {
			total.open++;
			continue;
		}
		if (!row.last && !row.minutes) continue;
		total.recorded++;
		total.minutes += row.minutes;
		total.extra += row.extra;
		total.late += row.late;
		total.early += row.early;
		if (row.late > 0) total.lateDays++;
		if (row.early > 0) total.earlyDays++;
	}
	return total;
}

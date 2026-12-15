import {
	Users,
	UserCheck,
	UserMinus,
	Clock3,
	CalendarClock,
	CalendarCheck,
} from "lucide-react";

type Metrics = Record<string, number>;
const keyFigures = [
	["Active employees now", "Active staff", Users, "staff"],
	["Present on date", "Present", UserCheck, "present"],
	["Absent on date", "Absent", UserMinus, "absent"],
	["Late arrivals on date", "Late arrivals", Clock3, "late"],
	["Pending leave this month", "Pending leave", CalendarClock, "late"],
	[
		"Approved leave requests this month",
		"Leave approved",
		CalendarCheck,
		"present",
	],
] as const;
function visible(metrics: Metrics) {
	return keyFigures.filter(([key]) => metrics[key] !== undefined).slice(0, 4);
}

export function Highlights({ metrics }: { metrics: Metrics }) {
	const items = visible(metrics);
	if (!items.length) return null;
	return (
		<dl className="highlights">
			{items.map(([key, label, Icon, tone]) => (
				<div key={key} data-tone={tone}>
					<dt>
						<Icon aria-hidden="true" size={19} />
						{label}
					</dt>
					<dd>
						{metrics[key].toLocaleString()}
						<small>
							{key.endsWith("now")
								? "Current"
								: key.endsWith("month")
									? "Selected month"
									: "Selected date"}
						</small>
					</dd>
				</div>
			))}
		</dl>
	);
}

export function OtherMetrics({ metrics }: { metrics: Metrics }) {
	const main = visible(metrics);
	const more = Object.entries(metrics).filter(
		([key]) => !main.some(([k]) => k === key),
	);
	if (!more.length) return null;
	const groups = ["Pending this month", "Monthly activity", "On this date"];
	return (
		<div className="breakdown">
			{groups.map((title, index) => {
				const rows = more.filter(
					([key]) =>
						(key.startsWith("Pending ")
							? 0
							: key.endsWith("on date")
								? 2
								: 1) === index,
				);
				if (!rows.length) return null;
				return (
					<div key={title}>
						<h3>{title}</h3>
						<dl>
							{rows.map(([key, value]) => (
								<div key={key}>
									<dt>
										{key
											.replace(/ (this month|on date)$/, "")
											.replace("Pending attendance", "Attendance")
											.replace("Pending leave", "Leave")}
									</dt>
									<dd>{value.toLocaleString()}</dd>
								</div>
							))}
						</dl>
					</div>
				);
			})}
		</div>
	);
}

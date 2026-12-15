import {
	Bell,
	CalendarDays,
	ChartColumn,
	Clock3,
	FileText,
	Inbox,
	Settings2,
	Users,
	Wallet,
	UserRound,
	KeyRound,
} from "lucide-react";

const pages = {
	Employees: [Users, "View employee profiles and reporting relationships."],
	Attendance: [Clock3, "Review shifts, recorded time and attendance requests."],
	Leave: [CalendarDays, "Check leave balances, requests and holidays."],
	Payroll: [
		Wallet,
		"Review salary details and payslips for the selected month.",
	],
	Reports: [ChartColumn, "Explore workforce metrics for the selected date."],
	Documents: [FileText, "Read company notices and acknowledge policies."],
	"Employee self-service": [Inbox, "Submit a request and track its progress."],
	"Notification center": [Bell, "Review updates to your requests."],
	Settings: [Settings2, "Manage your account and workspace access."],
	Profile: [UserRound, "Manage your password, account and sessions."],
	"Change password": [KeyRound, "Choose a new password for your account."],
} as const;
export type PageName = keyof typeof pages;
export function PageHeading({ title }: { title: PageName }) {
	const [Icon, description] = pages[title];
	return (
		<div className="page-heading">
			<div className="page-symbol" aria-hidden="true">
				<Icon size={23} />
			</div>
			<div>
				<h1>{title}</h1>
				<p>{description}</p>
			</div>
		</div>
	);
}

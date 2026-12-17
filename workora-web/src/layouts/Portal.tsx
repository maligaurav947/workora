import { useEffect, useRef, useState, type ReactNode } from "react";
import { NavLink, Link, useLocation } from "react-router-dom";
import {
	Bell,
	Building2,
	CalendarDays,
	ChartColumn,
	ChevronLeft,
	ChevronRight,
	Clock3,
	FileText,
	House,
	Inbox,
	Menu,
	Settings2,
	Users,
	Wallet,
	UserRound,
	X,
} from "lucide-react";
import type { Summary } from "../services/baseApi";
import { Brand } from "../components/Brand";
import { ThemePicker, useTheme } from "../components/Theme";
import { PageFinder } from "../components/PageFinder";
import "./portal.css";

export function navigation(rights: string[]) {
	const manage = rights.includes("employees.manage");
	const reporting =
		manage ||
		rights.includes("leave.manage") ||
		rights.includes("attendance.manage");
	return [
		{
			label: "Workspace",
			items: [
				["dashboard", "Overview", House],
				["services", "Requests", Inbox],
				["notifications", "Notifications", Bell],
			],
		},
		{
			label: "Workforce",
			items: [
				["employees", manage ? "Employees" : "Employee profile", Users],
				["attendance", "Attendance", Clock3],
				["leave", "Leave & holidays", CalendarDays],
				[
					"payroll",
					rights.some((x) => x.startsWith("payroll.")) ? "Payroll" : "Payslips",
					Wallet,
				],
				["documents", "Documents", FileText],
				...(reporting ? [["reports", "Reports", ChartColumn] as const] : []),
			],
		},
		{
			label: "Account",
			items: [
				["settings", rights.length ? "Administration" : "Security", Settings2],
				["profile", "Profile", UserRound],
			],
		},
	] as const;
}

export function Portal({
	summary,
	children,
}: {
	summary: Summary;
	children: ReactNode;
}) {
	const { pathname } = useLocation();
	const [compact, toggle] = useState(() => {
		try { return localStorage.getItem("workora.sidebar") === "compact"; }
		catch { return false; }
	});
	function switchRail() {
		toggle(!compact);
		try { localStorage.setItem("workora.sidebar", compact ? "full" : "compact"); }
		catch { /* A blocked preference store only affects persistence. */ }
	}
	const { preference: theme } = useTheme();
	const modal = useRef<HTMLDialogElement>(null);
	const content = useRef<HTMLDivElement>(null);
	const groups = navigation(summary.rights ?? []);
	const current =
		pathname === "/app/workforce" ? "employees" : pathname.split("/").at(-1);
	const title =
		groups.flatMap((g) => [...g.items]).find(([id]) => id === current)?.[1] ??
		"Workspace";
	useEffect(() => {
		document.title = `${title} · Workora`;
		modal.current?.close();
		content.current?.focus({ preventScroll: true });
		window.scrollTo(0, 0);
	}, [title]);
	function nav(collapsed: boolean) {
		return (
			<nav aria-label="Main navigation">
				{groups.map((g) => (
					<div key={g.label}>
						{!collapsed && <div className="group-label">{g.label}</div>}
						{g.items.map(([id, label, Icon]) => (
							<NavLink
								key={id}
								to={`/app/${id}`}
								title={label}
								aria-label={label}
								onClick={() => modal.current?.close()}
								className={() => (id === current ? "selected" : "")}
							>
								<Icon size={19} aria-hidden />
								{!collapsed && label}
							</NavLink>
						))}
					</div>
				))}
			</nav>
		);
	}
	return (
		<div
			className={compact ? "portal compact" : "portal"}
			data-theme={theme}
			data-brand={summary.theme ?? "teal"}
		>
			<a className="skip-work" href="#workspace-content">Skip to page content</a>
			<div className="rail">
				<div className="rail-top">
					{!compact && <Brand />}
					<button
						type="button"
						aria-label={compact ? "Expand sidebar" : "Collapse sidebar"}
						aria-expanded={!compact}
						onClick={switchRail}
					>
						{compact ? <ChevronRight /> : <ChevronLeft />}
					</button>
				</div>
				{nav(compact)}
			</div>
			<dialog ref={modal} aria-label="Workspace menu">
				<div className="rail-top">
					<Brand />
					<button
						type="button"
						aria-label="Close menu"
						onClick={() => modal.current?.close()}
					>
						<X />
					</button>
				</div>
				{nav(false)}
			</dialog>
			<div className="portal-body">
				<div className="portal-bar">
					<button
						type="button"
						className="mobile-trigger"
						aria-label="Open menu"
						onClick={() => modal.current?.showModal()}
					>
						<Menu />
					</button>
					<Building2 className="org-icon" size={19} />
					<b title={summary.company}>{summary.company}</b>
					<PageFinder pages={groups.flatMap((group) => group.items.map(([id,label,Icon]) => ({ id, label, Icon, section: group.label })))} />
					<ThemePicker />
					<Link aria-label="Open updates" to="/app/notifications">
						<Bell size={19} />
					</Link>
					<Link aria-label="My profile" to="/app/profile">
						<UserRound size={20} />
					</Link>
				</div>
				<div id="workspace-content" ref={content} tabIndex={-1} className="portal-content">
					{children}
				</div>
			</div>
		</div>
	);
}

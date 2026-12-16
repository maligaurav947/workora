import { CalendarDays, Clock3, Plus } from "lucide-react";
import { Overview } from "./Overview";
import { Link } from "react-router-dom";

import type { Summary } from "../../services/baseApi";
import "./dashboard.css";

function LocalTime({ value }: { value: string | null }) {
	return value ? (
		<time dateTime={value}>
			{new Date(value).toLocaleString(undefined, {
				dateStyle: "medium",
				timeStyle: "short",
			})}
		</time>
	) : (
		<>Unavailable</>
	);
}

export function Dashboard({
	summary,
	refreshing,
	refresh,
}: {
	summary: Summary;
	refreshing: boolean;
	refresh: () => void;
}) {
	return (
		<div className="overview home">
			<div className="workspace-heading">
				<div>
					<p>Workspace ID · {summary.workspace}</p>
					<h1>{summary.company}</h1>
				</div>
				<div className="shortcuts">
					<Link to="/app/attendance"><Clock3 size={17} aria-hidden="true"/>View shifts</Link>
					<Link to="/app/leave"><CalendarDays size={17} aria-hidden="true"/>View leave</Link>
					<Link className="request-link" to="/app/services"><Plus size={18} aria-hidden="true"/>Employee self-service</Link>
				</div>
			</div>
			{summary.setupRequired && (
				<section className="setup-message">
					<h2>Activate your assigned permissions</h2>
					<p>
						Verify your email and enable two-factor authentication to access
						your assigned tools.
					</p>
					<Link to="/app/settings">Open security settings →</Link>
				</section>
			)}
			<Overview refreshing={refreshing} />
			<div className="panels">
				<section aria-label="Company announcements">
					<div className="panel-title">
						<h2>Company announcements</h2>
						<button
							type="button"
							onClick={refresh}
							disabled={refreshing}
							aria-label="Refresh dashboard"
						>
							<svg
								aria-hidden="true"
								width="20"
								height="20"
								viewBox="0 0 24 24"
								fill="none"
								stroke="currentColor"
								strokeWidth="2"
							>
								<path d="M21 12a9 9 0 1 1-3-6.7L21 8m0-6v6h-6" />
							</svg>
						</button>
					</div>
					{refreshing && <div role="status">Refreshing…</div>}
					{summary.announcements.length ? (
						<ul>
							{summary.announcements.map((item) => (
								<li key={item.publishAt + item.title}>
									<LocalTime value={item.publishAt} />
									<h3>{item.title}</h3>
									<p>{item.content}</p>
								</li>
							))}
						</ul>
					) : (
						<div className="quiet">
							<svg
								aria-hidden="true"
								width="48"
								height="48"
								viewBox="0 0 48 48"
								stroke="currentColor"
								fill="none"
								strokeWidth="2.5"
								strokeLinejoin="round"
							>
								<path d="M7 19h10L34 10v26l-17-8H7zM17 19v9M11 28l3 10h6l-3-10M39 17q6 6 0 12" />
							</svg>
							<h3>No current announcements</h3>
							<p>Company updates will appear here.</p>
						</div>
					)}
				</section>
				<section aria-label="Current session">
					<h2>Current session</h2>
					<dl>
						<dt>Signed in</dt>
						<dd>
							<LocalTime value={summary.signedInAt} />
						</dd>
						<dt>Session expires</dt>
						<dd>
							<LocalTime value={summary.expiresAt} />
						</dd>
					</dl>
					<Link to="/app/workforce">Workforce and payroll →</Link>
					<Link to="/app/profile">Manage account →</Link>
				</section>
			</div>
		</div>
	);
}

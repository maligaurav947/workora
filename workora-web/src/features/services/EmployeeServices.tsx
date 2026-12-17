import { Skeleton } from "../../components/Skeleton";
import { PageHeading } from "../../components/PageHeading";
import { useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../../services/baseApi";

import { request } from "../administration/Controls";
import "./services.css";

type Row = {
	id: string;
	details: string;
	jobTitle?: string | null;
	headcount?: number | null;
	status: string;
	submittedUtc: string;
};
type HiringRow = { title: string; pending: number; approved: number };

function HiringPlan({ rows }: { rows: HiringRow[] }) {
	const [query, setQuery] = useState("");
	const term = query.trim().toLowerCase();
	const matches = rows.filter(row => row.title.toLowerCase().includes(term));
	const approved = matches.reduce((sum, row) => sum + row.approved, 0);
	const pending = matches.reduce((sum, row) => sum + row.pending, 0);
	return (
		<section className="hiring-plan" aria-label="My hiring plan">
			<h2>My hiring plan</h2>
			<p>Positions I requested within the report dates above. Approval does not publish a job.</p>
			{rows.length === 0 ? (
				<p>No pending or approved hiring requests for these dates.</p>
			) : (
				<>
					<label>
						Filter by job title
						<input type="search" value={query} onChange={e => setQuery(e.target.value)} />
					</label>
					<p role="status">
						{matches.length ? `${approved} approved · ${pending} pending` : "No matching titles. Clear the filter to see all positions."}
					</p>
					{matches.length > 0 && (
						<table aria-label="Positions by job title">
							<thead><tr><th scope="col">Job title</th><th scope="col">Approved</th><th scope="col">Pending</th></tr></thead>
							<tbody>
								{matches.map(row => (
									<tr key={row.title}>
										<th scope="row">{row.title}</th>
										<td>{row.approved}</td><td>{row.pending}</td>
									</tr>
								))}
							</tbody>
						</table>
					)}
				</>
			)}
		</section>
	);
}

type Overview = {
	hiringPlan?: HiringRow[] | null;
	canRequestHiring: boolean;
	settings: { revision: number; dualReview: boolean } | null;
	requests: Row[];
	notifications: {
		id: string;
		details: string;
		jobTitle?: string | null;
		headcount?: number | null;
		status: string;
		decidedUtc: string;
	}[];
	inbox:
		| (Omit<Row, "status"> & { firstStep: boolean; requester: string })[]
		| null;
	report: { status: string; count: number }[];
	company: boolean;
	from: string;
	to: string;
};
const services = api.injectEndpoints({
	endpoints: (builder) => ({
		employeeServices: builder.query<Overview, string>({
			query: (range) => `employee-services${range}`,
			keepUnusedDataFor: 0,
		}),
	}),
});
function when(value: string) {
	return new Date(value).toLocaleString();
}
export function EmployeeServices({
	notificationsOnly = false,
}: {
	notificationsOnly?: boolean;
}) {
	const [range, setRange] = useState("");
	const {
		currentData: data,
		isFetching,
		error,
		refetch,
	} = services.useEmployeeServicesQuery(range, { pollingInterval: 30000 });
	const [hiring, setHiring] = useState(false);
	const [draft, setDraft] = useState({
		id: crypto.randomUUID(),
		details: "",
		jobTitle: "",
		headcount: "1",
	});
	const [busy, setBusy] = useState(false);
	const [message, setMessage] = useState("");
	async function act(path: string, success: string, body?: unknown) {
		if (
			(path.endsWith("/approve") ||
				path.endsWith("/reject") ||
				path === "request-settings") &&
			!window.confirm("Confirm this request decision or approval rule change?")
		)
			return;
		setBusy(true);
		setMessage("");
		try {
			await request(
				path,
				path === "requests"
					? hiring
						? { ...draft, headcount: Number(draft.headcount) }
						: { id: draft.id, details: draft.details }
					: (body ?? {}),
			);
			if (path === "requests")
				setDraft({
					id: crypto.randomUUID(),
					details: "",
					jobTitle: "",
					headcount: "1",
				});
			setMessage(success);
			await refetch();
		} catch (e) {
			setMessage(e instanceof Error ? e.message : "Unable to save. Try again.");
		} finally {
			setBusy(false);
		}
	}
	const total = data?.report.reduce((sum, x) => sum + x.count, 0) ?? 0;
	const notifications = data && (
		<section>
			<h2>Notifications</h2>
			{!data.notifications.length && <p>No unread updates.</p>}
			<ul>
				{data.notifications.map((row) => (
					<li key={row.id}>
						<b>{row.status}</b> · {when(row.decidedUtc)}
						{row.jobTitle && (
							<p>
								<strong>Hiring request · {row.jobTitle}</strong> · Positions:{" "}
								{row.headcount}
							</p>
						)}
						<p>{row.details}</p>
						<button
							type="button"
							disabled={busy}
							onClick={() =>
								act(`notifications/${row.id}/read`, "Marked as read.")
							}
						>
							Mark as read
						</button>
					</li>
				))}
			</ul>
		</section>
	);
	if (notificationsOnly)
		return (
			<div className="overview services">
				<Link to="/app/dashboard">← Dashboard</Link>
				<PageHeading title="Notification center" />
				{error ? (
					<><p role="alert">Unable to load notifications.</p><button type="button" disabled={isFetching} onClick={() => refetch()}>Retry</button></>
				) : (
					(notifications ?? <Skeleton label="Loading updates…" layout="list" />)
				)}
				<p role="status">{message}</p>
			</div>
		);
	return (
		<div className="overview services">
			<div className="panel-title">
				<div>
					<Link to="/app/dashboard">← Dashboard</Link>
					<PageHeading title="Employee self-service" />
				</div>
				<button
					type="button"
					disabled={busy || isFetching}
					onClick={() => refetch()}
				>
					Refresh
				</button>
			</div>
			<div role="status">{busy ? "Saving…" : message}</div>
			{error ? (
				<p role="alert">
					{"status" in error && error.status === 403
						? "Access denied."
						: "Could not load requests. Refresh or sign in again."}
				</p>
			) : !data ? (
				<Skeleton label="Loading requests…" layout="table" />
			) : (
				<>
					{data.settings && (
						<section>
							<h2>Request approval settings</h2>
							<p>
								New general and hiring requests require{" "}
								{data.settings.dualReview
									? "two distinct reviewers"
									: "one reviewer"}
								. Existing requests keep their original rule. Ensure enough
								authorized reviewers are available before changing this setting.
							</p>
							<button
								type="button"
								disabled={busy}
								onClick={() =>
									act(
										"request-settings",
										"Approval rule updated for new requests.",
										{
											revision: data.settings?.revision,
											dualReview: !data.settings?.dualReview,
										},
									)
								}
							>
								{data.settings.dualReview
									? "Require one reviewer"
									: "Require two reviewers"}
							</button>
						</section>
					)}
					<div className="panels">
						<div>
							<section>
								<h2>New request</h2>
								<form
									onSubmit={(e) => {
										e.preventDefault();
										void act("requests", "Request submitted.");
									}}
								>
									{data.canRequestHiring && (
										<label>
											Request type
											<select
												disabled={busy}
												value={hiring ? "hiring" : "general"}
												onChange={(e) => {
													setHiring(e.target.value === "hiring");
													setDraft({
														id: crypto.randomUUID(),
														details: "",
														jobTitle: "",
														headcount: "1",
													});
												}}
											>
												<option value="general">General request</option>
												<option value="hiring">Hiring request</option>
											</select>
										</label>
									)}
									{hiring && (
										<>
											<label>
												Job title
												<input
													required
													disabled={busy}
													maxLength={120}
													value={draft.jobTitle}
													onChange={(e) =>
														setDraft({
															...draft,
															id: crypto.randomUUID(),
															jobTitle: e.target.value,
														})
													}
												/>
											</label>
											<label>
												Number of positions
												<input
													type="number"
													required
													disabled={busy}
													min={1}
													max={2147483647}
													value={draft.headcount}
													onChange={(e) =>
														setDraft({
															...draft,
															id: crypto.randomUUID(),
															headcount: e.target.value,
														})
													}
												/>
											</label>
											<p>
												Approval authorizes an internal requisition. It does not
												publish a job.
											</p>
										</>
									)}
									<label htmlFor="details">
										{hiring ? "Business justification" : "What do you need?"}
									</label>
									<textarea
										id="details"
										rows={3}
										required
										maxLength={500}
										disabled={busy}
										value={draft.details}
										onChange={(e) =>
											setDraft({
												...draft,
												id: crypto.randomUUID(),
												details: e.target.value,
											})
										}
										placeholder={
											hiring
												? "Describe the hiring need"
												: "For example, an employment confirmation letter"
										}
									/>
									<p>
										{hiring ? "Hiring reviewers" : "Company reviewers"} can read
										this request. Leave out confidential information.
									</p>
									<button
										type="submit"
										disabled={
											busy ||
											!draft.details.trim() ||
											(hiring &&
												(!data.canRequestHiring || !draft.jobTitle.trim()))
										}
									>
										Submit request
									</button>
								</form>
							</section>
							{data.inbox && (
								<section>
									<h2>Review queue</h2>
									{!data.inbox.length && <p>No requests awaiting review.</p>}
									<ul>
										{data.inbox.map((row) => (
											<li key={row.id}>
												<b>{row.requester}</b> · {when(row.submittedUtc)}
												{row.jobTitle && (
													<p>
														<strong>Hiring request · {row.jobTitle}</strong> ·
														Positions: {row.headcount}
													</p>
												)}
												<p>{row.details}</p>
												<button
													type="button"
													disabled={busy}
													onClick={() =>
														act(
															`requests/${row.id}/approve`,
															row.firstStep
																? "First approval recorded. Another reviewer must decide."
																: "Request approved.",
														)
													}
												>
													Approve
												</button>
												<button
													type="button"
													disabled={busy}
													onClick={() =>
														act(
															`requests/${row.id}/reject`,
															"Request rejected.",
														)
													}
												>
													Reject
												</button>
											</li>
										))}
									</ul>
								</section>
							)}
							<section>
								<h2>My latest requests</h2>
								{!data.requests.length && <p>No requests submitted yet.</p>}
								<ul>
									{data.requests.map((row) => (
										<li key={row.id}>
											<b>{row.status}</b> · {when(row.submittedUtc)}
											{row.jobTitle && (
												<p>
													<strong>Hiring request · {row.jobTitle}</strong> ·
													Positions: {row.headcount}
												</p>
											)}
											<p>{row.details}</p>
										</li>
									))}
								</ul>
							</section>
						</div>
						<div>
							{notifications}
							<section>
								<h2>{data.company ? "Company" : "My"} request report</h2>
								<p>Submission dates in UTC · up to 366 days</p>
								<form
									onSubmit={(e) => {
										e.preventDefault();
										const f = new FormData(e.currentTarget);
										const from = String(f.get("from")),
											to = String(f.get("to"));
										if (
											from > to ||
											Date.parse(to) - Date.parse(from) > 365 * 86400000
										) {
											setMessage("Choose a valid range of up to 366 days.");
											return;
										}
										setMessage("");
										setRange(`?from=${from}&to=${to}`);
									}}
								>
									<label>
										From
										<input
											type="date"
											name="from"
											required
											defaultValue={data.from}
										/>
									</label>
									<label>
										Through
										<input
											type="date"
											name="to"
											required
											defaultValue={data.to}
										/>
									</label>
									<button type="submit">Apply dates</button>
								</form>
								<h3>Total requests · {total}</h3>
								{["Pending", "Approved", "Rejected"].map((status) => {
									const count =
										data.report.find((x) => x.status === status)?.count ?? 0;
									return (
										<div key={status}>
											{status} · {count}
											<progress
												aria-label={status}
												value={count}
												max={total || 1}
											/>
										</div>
									);
								})}
							</section>
							{data.canRequestHiring && data.hiringPlan && <HiringPlan rows={data.hiringPlan} />}
						</div>
					</div>
				</>
			)}
		</div>
	);
}

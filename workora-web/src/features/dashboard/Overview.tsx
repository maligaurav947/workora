import { Skeleton } from "../../components/Skeleton";
import { Highlights, OtherMetrics } from "./Highlights";
import { useEffect, useState } from "react";
import { Action, Field, request } from "../administration/Controls";

type Publication = {
	departmentId?: string | null;
	id: string;
	title: string;
	body: string;
	kind: "Policy" | "Notice";
	revision: number;
	read: boolean;
	canAcknowledge: boolean;
	readers: number | null;
	publishedUtc: string;
};
type Report = {
	audiences?: { id: string; name: string }[] | null;
	canExport?: boolean;
	metrics: Record<string, number>;
	departments: Record<string, number>;
	editor: boolean;
	holidays: { day: string; name: string }[];
	publications: Publication[];
};

export function reportCsv(day: string, report: Report) {
	const quote = (v: string) =>
		'"' +
		(/^[\s\p{Cc}]*[=+@-]/u.test(v) ? "'" : "") +
		v.replaceAll('"', '""') +
		'"';
	const rows = [["Reference date", "Group", "Measure", "Value"]];
	for (const [group, values] of [
		["Summary", report.metrics],
		["Current department", report.departments],
	] as const) {
		for (const [label, value] of Object.entries(values))
			rows.push([day, group, label, String(value)]);
	}
	return rows.map((row) => row.map(quote).join(",")).join("\r\n");
}

function today() {
	const now = new Date();
	return new Date(now.getTime() - now.getTimezoneOffset() * 60000)
		.toISOString()
		.slice(0, 10);
}

function Bars({
	title,
	values,
}: {
	title: string;
	values: Record<string, number>;
}) {
	const max = Math.max(1, ...Object.values(values));
	return (
		<figure>
			<figcaption>{title}</figcaption>
			{Object.entries(values)
				.sort((a, b) => b[1] - a[1])
				.map(([label, value]) => (
					<div className="bar" key={label}>
						<div>{label}</div>
						<meter aria-label={label} min={0} max={max} value={value} />
						<b>{value}</b>
					</div>
				))}
		</figure>
	);
}
export function Overview({
	refreshing,
	mode = "dashboard",
}: {
	refreshing: boolean;
	mode?: "dashboard" | "reports" | "documents";
}) {
	const [day, select] = useState(today);
	const [revision, reload] = useState(0);
	const [data, set] = useState<Report>();
	const [error, fail] = useState("");
	useEffect(() => {
		let active = true;
		if (!day) set(undefined);
		fail("");
		if (day && !refreshing)
			request<Report>(
				`workforce/overview?day=${encodeURIComponent(day)}&revision=${revision}`,
			)
				.then((r) => {
					if (active) set(r);
				})
				.catch((e) => {
					if (active) fail(e.message);
				});
		return () => {
			active = false;
		};
	}, [day, refreshing, revision]);
	async function save(action: string, input: object) {
		const response = await fetch(`/api/v1/workforce/${action}`, {
			method: "POST",
			headers: {
				"Content-Type": "application/json",
				"X-Workora": "web",
				"Idempotency-Key": crypto.randomUUID(),
			},
			body: JSON.stringify(input),
		});
		if (!response.ok)
			throw new Error(
				response.status === 409
					? "Title already exists or version changed. Refresh and revise the latest version."
					: "Could not save. Refresh and check your access.",
			);
		reload((v) => v + 1);
	}
	function editor(p?: Publication) {
		return (
			<details>
				<summary>
					{p ? "Revise this version" : "Publish a policy or notice"}
				</summary>
				<Action
					label="Publish to company"
					save={(f) =>
						save("publish", {
							version: p?.id,
							departmentId:
								f.get("audience") === "all" ? null : f.get("audience"),
							kind: p?.kind ?? f.get("kind"),
							name: p?.title ?? f.get("title"),
							reference: f.get("body"),
						})
					}
				>
					{!p && (
						<>
							<label>
								Type
								<select name="kind">
									<option>Policy</option>
									<option>Notice</option>
								</select>
							</label>
							<Field name="title" label="Title" limit={100} />
						</>
					)}
					<label>
						Audience
						<select
							name="audience"
							defaultValue={p?.departmentId ?? "all"}
							required
						>
							<option value="all">All company members</option>
							{p?.departmentId &&
								!data?.audiences?.some((d) => d.id === p.departmentId) && (
									<option value={p.departmentId}>
										Inactive department — select an audience
									</option>
								)}
							{data?.audiences?.map((d) => (
								<option key={d.id} value={d.id}>
									{d.name}
								</option>
							))}
						</select>
					</label>
					<label>
						Publication text
						<textarea
							name="body"
							required
							rows={5}
							maxLength={4000}
							defaultValue={p?.body}
						/>
					</label>
				</Action>
			</details>
		);
	}
	return (
		<section
			className={mode === "reports" ? "insights report-print" : "insights"}
			aria-label="Workforce overview"
		>
			{mode !== "documents" && (
				<div className="panel-title">
					<h2>Workforce overview</h2>
					<label>
						Work date{" "}
						<input
							type="date"
							min="1900-01-01"
							max="9900-12-31"
							value={day}
							onChange={(e) => { set(undefined); select(e.target.value); }}
						/>
					</label>
				</div>
			)}
			{error ? (
				<><p role="alert">{error}</p><button type="button" onClick={() => reload(v => v + 1)}>Retry</button></>
			) : !data ? (
				day ? <Skeleton label="Loading overview…" layout={mode} /> : <p role="status">Choose a date.</p>
			) : (
				<>
					{mode === "reports" && !Object.keys(data.metrics).length && (
						<p>
							Workforce reports require a reporting role. Your own request
							report is available in Requests.
						</p>
					)}
					{mode !== "documents" && !!Object.keys(data.metrics).length && (
						<>
							{mode === "dashboard" ? (
								<Highlights metrics={data.metrics} />
							) : (
								<div className="figures">
									{Object.entries(data.metrics).map(([label, value]) => (
										<div key={label}>
											{label}
											<strong>{value.toLocaleString()}</strong>
										</div>
									))}
								</div>
							)}
							<div className="charts">
								{data.metrics["Present on date"] !== undefined && (
									<Bars
										title="Attendance on selected date"
										values={{
											Present: data.metrics["Present on date"],
											Absent: data.metrics["Absent on date"],
											"Late arrivals": data.metrics["Late arrivals on date"],
										}}
									/>
								)}
								{!!Object.keys(data.departments).length && (
									<Bars
										title="Headcount by department"
										values={data.departments}
									/>
								)}
							</div>
							{mode === "dashboard" && <OtherMetrics metrics={data.metrics} />}
							{data.canExport && (
								<div className="export-actions">
									<Action
										label="Download summary CSV"
										save={async () => {
											const report = await request<Report>(
												`workforce/overview?day=${encodeURIComponent(day)}&export=true`,
											);
											const download = document.createElement("a");
											download.download = `workforce-${day}.csv`;
											download.href = URL.createObjectURL(
												new Blob([reportCsv(day, report)], {
													type: "text/csv;charset=utf-8",
												}),
											);
											download.click();
											setTimeout(
												() => URL.revokeObjectURL(download.href),
												1000,
											);
										}}
									/>
									<a
										href={`/api/v1/workforce/summary.xlsx?day=${encodeURIComponent(day)}`}
										download
									>
										Download Excel
									</a>
									{mode === "reports" && (
										<Action
											label="Print / Save PDF"
											save={async () => {
												const checked = await request<Report>(
													`workforce/overview?day=${encodeURIComponent(day)}&export=true`,
												);
												if (
													JSON.stringify([
														checked.metrics,
														checked.departments,
													]) !==
													JSON.stringify([data.metrics, data.departments])
												) {
													set(checked);
													throw new Error(
														"Report updated. Review it before printing.",
													);
												}
												window.print();
											}}
										/>
									)}
								</div>
							)}
						</>
					)}
					{mode === "dashboard" && (
						<>
							<h3>Upcoming holidays</h3>
							{data.holidays.length ? (
								data.holidays.map((h) => (
									<p key={h.day}>
										{h.day} · {h.name}
									</p>
								))
							) : (
								<p>No holidays scheduled from this date.</p>
							)}
						</>
					)}
					{mode !== "reports" && (
						<>
							<h3>Policies and notices</h3>
							{data.editor && editor()}
							{!data.publications.length && <p>No publications yet.</p>}
							{data.publications.map((p) => (
								<details key={p.id}>
									<summary>
										{p.title} · {p.kind} v{p.revision}{" "}
										{p.kind === "Policy" &&
											p.canAcknowledge &&
											(p.read ? "· Acknowledged" : "· Please review")}
									</summary>
									{data.editor && (
										<p>
											Audience ·{" "}
											{p.departmentId
												? (data.audiences?.find((d) => d.id === p.departmentId)
														?.name ?? "Inactive department")
												: "All members"}
										</p>
									)}
									<time>{p.publishedUtc.slice(0, 10)}</time>
									<p style={{ whiteSpace: "pre-wrap" }}>{p.body}</p>
									{p.kind === "Policy" && p.canAcknowledge && !p.read && (
										<Action
											label="Acknowledge this version"
											save={() => save("acknowledge", { id: p.id })}
										/>
									)}
									{data.editor && (
										<>
											{p.kind === "Policy" && (
												<p>Acknowledgments · {p.readers}</p>
											)}
											{editor(p)}
										</>
									)}
								</details>
							))}
						</>
					)}
				</>
			)}
		</section>
	);
}

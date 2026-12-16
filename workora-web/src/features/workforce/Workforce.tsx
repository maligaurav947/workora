import { Skeleton } from "../../components/Skeleton";
import { ReviewQueue } from "./ReviewQueue";
import { PageHeading } from "../../components/PageHeading";
import { Letter } from "./Letter";
import { Batch, Intake } from "./Batch";
import { EmployeeList } from "./EmployeeList";
import { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { Action, Field, request } from "../administration/Controls";
import { Attendance, Leave } from "./Time";
import { Payroll } from "./Payroll";
import {
	type Employee,
	type State,
	type Send,
	type Props,
	dateTime,
} from "./model";
import "./workforce.css";

function RecordForm({
	data,
	send,
	person,
}: {
	data: State;
	send: Send;
	person?: Employee;
}) {
	const details = person?.details;
	return (
		<Action
			label={person ? "Save employee" : "Add employee"}
			save={(f) =>
				send("employee", {
					employeeId: person?.id ?? null,
					email: f.get("email"),
					name: f.get("name"),
					day: f.get("day") ?? person?.joined,
					departmentId: f.get("departments") || null,
					designationId: f.get("designations") || null,
					managerId: f.get("manager") || null,
					version: details?.version,
					active: !person || f.has("active"),
				})
			}
		>
			<Field name="name" label="Full name" value={person?.name} />
			{!person && (
				<>
					<Field
						name="email"
						label="Existing member email"
						type="email"
						limit={254}
					/>
					<Field name="day" label="Joining date" type="date" />
				</>
			)}
			{(["departments", "designations"] as const).map((kind) => (
				<label key={kind}>
					{kind === "departments" ? "Department" : "Designation"}
					<select
						name={kind}
						defaultValue={
							(kind === "departments"
								? details?.departmentId
								: details?.designationId) ?? ""
						}
					>
						<option value="">Unassigned</option>
						{data.org
							?.filter((x) => x.kind === kind)
							.map((x) => (
								<option key={x.id} value={x.id}>
									{x.name}
								</option>
							))}
					</select>
				</label>
			))}
			<label>
				Reporting manager
				<select name="manager" defaultValue={details?.managerId ?? ""}>
					<option value="">Unassigned</option>
					{data.employees
						.filter((x) => x.active && x.id !== person?.id)
						.map((x) => (
							<option key={x.id} value={x.id}>
								{x.name}
							</option>
						))}
				</select>
			</label>
			{person && (
				<label>
					<input type="checkbox" name="active" defaultChecked={person.active} />
					Active
				</label>
			)}
		</Action>
	);
}

function Directory({ data, send }: Props) {
	const e = data.employees.find((x) => x.id === data.employeeId);
	const manage = data.rights.includes("employees.manage");
	const [pane, pick] = useState("Profile");
	const documents =
		data.own || data.rights.includes("employees.documents.manage");
	const sections = [
		"Profile",
		...(data.history.length ? ["History"] : []),
		...(documents ? ["Documents"] : []),
	];
	return (
		<>
			<div>
				<h2>Employee profile</h2>
				{e ? (
					<>
						<h3>{e.name}</h3>
						<p>
							{e.code} · Joined {e.joined} · {e.active ? "Active" : "Inactive"}
						</p>
						<nav aria-label="Profile sections">
							{sections.map((name) => (
								<button
									type="button"
									aria-pressed={pane === name}
									key={name}
									onClick={() => pick(name)}
								>
									{name}
								</button>
							))}
						</nav>
						{pane === "Profile" && (
							<>
								{data.own && (
									<details>
										<summary>Birthday privacy</summary>
										<p>
											Share only your month and day for the HR dashboard
											birthday count. No birth year is stored.
										</p>
										<Action
											label="Share month and day"
											save={(f) =>
												send("birthday", {
													active: true,
													day: `2000-${f.get("md")}`,
												})
											}
										>
											<Field
												label="Month and day (MM-DD)"
												name="md"
												pattern="[0-9]{2}-[0-9]{2}"
												value={
													data.sharedBirthday
														? String(data.sharedBirthday)
																.padStart(4, "0")
																.replace(/^(..)/, "$1-")
														: undefined
												}
											/>
										</Action>
										{data.sharedBirthday && (
											<Action
												label="Stop sharing"
												save={() => send("birthday", { active: false })}
											/>
										)}
									</details>
								)}

								{data.history[0] && (
									<p>
										{[
											data.history[0].department,
											data.history[0].designation,
											data.history[0].manager &&
												`Reports to ${data.history[0].manager}`,
										]
											.filter(Boolean)
											.join(" · ")}
									</p>
								)}
								{manage && (
									<>
										{" "}
										{!data.own && <Letter employeeId={e.id} />}
										<details>
											<summary>Edit profile</summary>
											<RecordForm data={data} person={e} send={send} />
										</details>
									</>
								)}
							</>
						)}
						{pane === "Documents" && documents && (
							<details open>
								<summary>Employee documents</summary>
								{data.uploads && <Intake employeeId={e.id} />}
								{!data.docs.length && <p>No active documents.</p>}
								{data.docs.map((d) => (
									<div key={d.id}>
										<a href={`/api/v1/workforce/documents/${d.id}`}>
											{d.title}
										</a>
										{data.rights.includes("employees.documents.manage") && (
											<Action
												label="Archive"
												save={() => send("archive", { id: d.id })}
											/>
										)}
									</div>
								))}
								{data.rights.includes("employees.documents.manage") &&
									(data.vault ? (
										<Action
											label="Register scanned PDF"
											save={(f) =>
												send("document", {
													name: f.get("title"),
													id: f.get("object"),
												})
											}
										>
											<Field name="title" label="Document title" />
											<Field name="object" label="Private vault object ID" />
										</Action>
									) : (
										<p>The private document vault is not configured.</p>
									))}
							</details>
						)}
						{pane === "History" && data.history.length > 0 && (
							<h3>Employment history</h3>
						)}
						{pane === "History" &&
							data.history.map((row) => (
								<div className="entry" key={row.effectiveUtc}>
									<b>
										{row.name} · {row.active ? "Active" : "Inactive"}
									</b>
									<p>
										{[
											row.department,
											row.designation,
											row.manager && `Reports to ${row.manager}`,
										]
											.filter(Boolean)
											.join(" · ")}
									</p>
									{dateTime(row.effectiveUtc)}
								</div>
							))}
					</>
				) : (
					<p>
						{manage
							? "Add the first employee using an active member account."
							: "No employee profile is linked to your account. Contact your company administrator."}
					</p>
				)}
			</div>
			{manage && (
				<div>
					<h2>New employee</h2>
					<RecordForm data={data} send={send} />
				</div>
			)}
		</>
	);
}

const tabs = ["Employees", "Attendance", "Leave", "Payroll"] as const;
export function Workforce({ tab }: { tab: number }) {
	const [month, setMonth] = useState(() =>
		new Date().toISOString().slice(0, 7),
	);
	const [id, select] = useState("");
	const navigate = useNavigate();
	const [loading, wait] = useState(true);
	const [version, setVersion] = useState(0);
	const [data, setData] = useState<State>();
	const [error, fail] = useState("");
	const [message, notify] = useState("");
	const retry = useRef(new Map<string, string>());
	// biome-ignore lint/correctness/useExhaustiveDependencies: version reloads after committed writes
	useEffect(() => {
		let current = true;
		wait(true);

		fail("");
		const query = new URLSearchParams({ month: `${month}-01` });
		if (id) query.set("employeeId", id);
		request<State>(`workforce?${query}`)
			.then((value) => {
				if (current) {
					setData(value);
					wait(false);
				}
			})
			.catch((e) => {
				if (current) {
					fail(e.message);
					setData(undefined);
					wait(false);
				}
			});
		return () => {
			current = false;
		};
	}, [month, id, version]);
	const send: Send = async (action, values) => {
		if (
			["void", "archive", "advance"].includes(action) &&
			!window.confirm(
				action === "archive"
					? "Archive this employee document?"
					: action === "void"
						? "Void this payroll draft?"
						: "Advance this payslip to the next stage?",
			)
		)
			return;
		const body = JSON.stringify({ employeeId: data?.employeeId, ...values });
		const fingerprint =
			action +
			JSON.stringify({
				employeeId: data?.employeeId,
				...values,
				position: undefined,
			});
		const key = retry.current.get(fingerprint) ?? crypto.randomUUID();
		retry.current.set(fingerprint, key);
		const response = await fetch(`/api/v1/workforce/${action}`, {
			method: "POST",
			body,
			headers: {
				"X-Workora": "web",
				"Content-Type": "application/json",
				"Idempotency-Key": key,
			},
		});
		if (response.status !== 204) {
			const problem = await response.json().catch(() => null);
			throw new Error(
				problem?.detail ??
					(
						{
							401: "Session expired. Sign in again.",
							403: "You cannot perform this action.",
							409: "Duplicate or stale entry. Refresh to check the latest record.",
						} as Record<number, string>
					)[response.status] ??
					"Check the form and try again.",
			);
		}
		retry.current.delete(fingerprint);
		notify("Changes saved.");
		setVersion((x) => x + 1);
	};
	const target = useRef<HTMLDivElement>(null);
	const jump = useRef(false);
	const reviewKind = useRef("");
	const focusReview = useCallback((kind: string) => {
		const row = target.current?.querySelector<HTMLElement>(`[data-review="${kind}"]`) ?? target.current;
		row?.focus();
		row?.scrollIntoView({ block: "center" });
	}, []);
	useEffect(() => {
		if (data && reviewKind.current) {
			focusReview(reviewKind.current);
			reviewKind.current = "";
		}
		if (data && jump.current) {
			target.current?.focus();
			target.current?.scrollIntoView({ block: "start" });
			jump.current = false;
		}
	}, [data, focusReview]);
	const View = [Directory, Attendance, Leave, Payroll][tab];
	return (
		<div className="overview workforce">
			<div className="titlebar">
				<PageHeading title={tabs[tab]} />
				<label>
					Work month
					<input
						type="month"
						value={month}
						onChange={(e) => {
							if (e.target.value) {
								setMonth(e.target.value);
								notify("");
							}
						}}
					/>
				</label>
			</div>
			<nav aria-label="Workforce modules">
				{tabs.map((t, i) => (
					<button
						type="button"
						key={t}
						aria-pressed={tab === i}
						onClick={() => {
							navigate(`/app/${t.toLowerCase()}`);
							notify("");
						}}
					>
						{t}
					</button>
				))}
			</nav>
			{error ? (
				<section>
					<p role="alert">{error}</p>
					<button
						type="button"
						onClick={() => {
							select("");
							setVersion((x) => x + 1);
						}}
					>
						Refresh
					</button>
				</section>
			) : !data ? (
				<Skeleton label="Loading workforce…" layout="table" />
			) : (
				<>
					{!loading && <Batch key={tab} data={data} send={send} tab={tab} />}
					{tab === 0 && data.rights.includes("employees.manage") && (
						<EmployeeList
							data={data}
							open={(employee) => {
								notify("");
								if (employee === data.employeeId) {
									target.current?.focus();
									target.current?.scrollIntoView({ block: "start" });
								} else {
									jump.current = true;
									select(employee);
								}
							}}
						/>
					)}
					{!loading && (tab === 1 || tab === 2) && (
						<ReviewQueue key={tab} data={data} leave={tab === 2} open={(employee, kind) => {
							notify("");
							if (employee === data.employeeId) focusReview(kind);
							else {
								reviewKind.current = kind;
								select(employee);
							}
						}} />
					)}
					{!loading && tab === 3 && data.payrollBlockedByRequests && (
						<p role="status">Payroll preparation is blocked for this employee. Resolve pending workforce requests for the selected month first.</p>
					)}
					{tab !== 0 && data.employees.length > 0 && (
						<label className="picker">
							Employee
							<select
								value={data.employeeId ?? ""}
								onChange={(e) => {
									select(e.target.value);
									notify("");
								}}
							>
								{data.employees.map((e) => (
									<option key={e.id} value={e.id}>
										{e.name} · {e.code.slice(-5)}
									</option>
								))}
							</select>
						</label>
					)}
					{message && <p role="status">{message}</p>}
					<div ref={target} tabIndex={-1} className="workgrid">
						{loading ? (
							<Skeleton label="Loading profile…" layout="profile" />
						) : tab !== 0 && !data.employeeId ? (
							<div>
								<p>Select an employee profile first.</p>
							</div>
						) : (
							<View
								key={data.employeeId}
								data={data}
								send={send}
								month={month}
							/>
						)}
					</div>
				</>
			)}
		</div>
	);
}

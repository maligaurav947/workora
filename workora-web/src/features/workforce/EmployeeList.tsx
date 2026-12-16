import { useState } from "react";
import { ChevronLeft, ChevronRight, Search } from "lucide-react";
import type { Employee, State } from "./model";

const size = 10;
export function directoryPage(
	employees: Employee[],
	query: string,
	department: string,
	status: string,
	index: number,
) {
	const term = query.trim().toLowerCase();
	const matches = employees.filter(
		(e) =>
			(!term || `${e.name} ${e.code}`.toLowerCase().includes(term)) &&
			(!department || e.details?.departmentId === department) &&
			(!status || status === (e.active ? "active" : "inactive")),
	);
	const pages = Math.max(1, Math.ceil(matches.length / size));
	const page = Math.min(index, pages - 1);
	return {
		total: matches.length,
		pages,
		page,
		rows: matches.slice(page * size, (page + 1) * size),
	};
}

function Hierarchy({
	employees,
	open,
}: {
	employees: Employee[];
	open: (id: string) => void;
}) {
	const [root, select] = useState("");
	const children = employees.filter((e) =>
		root ? e.details?.managerId === root : !e.details?.managerId,
	);
	const leader = employees.find((e) => e.id === root);
	return (
		<details className="hierarchy">
			<summary>Reporting hierarchy</summary>
			{leader && (
				<>
					<button
						type="button"
						onClick={() => select(leader.details?.managerId ?? "")}
					>
						← Up one level
					</button>
					<h3>{leader.name}</h3>
				</>
			)}
			<p>
				{children.length} {root ? "direct reports" : "top-level employees"}
			</p>
			<ul>
				{children.map((e) => {
					const count = employees.filter(
						(x) => x.details?.managerId === e.id,
					).length;
					return (
						<li key={e.id}>
							<button type="button" onClick={() => open(e.id)}>
								{e.name}
							</button>
							{count > 0 && (
								<button type="button" onClick={() => select(e.id)}>
									{count} reports →
								</button>
							)}
						</li>
					);
				})}
			</ul>
		</details>
	);
}
export function EmployeeList({
	data,
	open,
}: {
	data: State;
	open: (id: string) => void;
}) {
	const [query, search] = useState("");
	const [dept, filter] = useState("");
	const [status, change] = useState("");
	const [index, go] = useState(0);
	const { total, rows, page, pages } = directoryPage(
		data.employees,
		query,
		dept,
		status,
		index,
	);
	const names = new Map(data.org?.map((o) => [o.id, o.name]));
	return (
		<section className="directory" aria-label="Employee directory">
			<div className="panel-title">
				<h2>Directory</h2>
				<b aria-live="polite">
					{total} of {data.employees.length}
				</b>
			</div>
			<Hierarchy employees={data.employees} open={open} />
			<div className="filters">
				<label>
					<Search size={15} aria-hidden /> Search employees
					<input
						type="search"
						placeholder="Name or employee ID"
						value={query}
						onChange={(e) => {
							search(e.target.value);
							go(0);
						}}
					/>
				</label>
				{data.org && (
					<label>
						Department
						<select
							value={dept}
							onChange={(e) => {
								filter(e.target.value);
								go(0);
							}}
						>
							<option value="">All departments</option>
							{data.org
								.filter((x) => x.kind === "departments")
								.map((o) => (
									<option value={o.id} key={o.id}>
										{o.name}
									</option>
								))}
						</select>
					</label>
				)}
				<label>
					Status
					<select
						value={status}
						onChange={(e) => {
							change(e.target.value);
							go(0);
						}}
					>
						<option value="">All statuses</option>
						<option value="active">Active</option>
						<option value="inactive">Inactive</option>
					</select>
				</label>
			</div>
			{(query || dept || status) && (
				<button type="button" className="clear-directory" onClick={() => {
					search(""); filter(""); change(""); go(0);
				}}>Clear filters</button>
			)}
			<div className="table-wrap">
				<table>
					<thead>
						<tr>
							<th>Employee</th>
							{data.org && <th>Department / role</th>}
							<th>Joined</th>
							<th>Status</th>
						</tr>
					</thead>
					<tbody>
						{rows.map((e) => (
							<tr key={e.id} aria-selected={e.id === data.employeeId}>
								<td className="identity">
									<div aria-hidden="true" className="initials">
										{e.name
											.trim()
											.split(/\s+/)
											.slice(0, 2)
											.map((part) => Array.from(part)[0])
											.join("")
											.toUpperCase()}
									</div>
									<button type="button" onClick={() => open(e.id)}>
										{e.name}
									</button>
									<div>{e.code}</div>
								</td>
								{data.org && (
									<td>
										{names.get(e.details?.departmentId ?? "") ?? "Unassigned"}
										<div>
											{names.get(e.details?.designationId ?? "") ?? "—"}
										</div>
									</td>
								)}
								<td className="join-date">
									<span className="cell-label">Joined </span>
									{e.joined}
								</td>
								<td>
									<b className="badge" data-active={e.active}>
										{e.active ? "Active" : "Inactive"}
									</b>
								</td>
							</tr>
						))}
					</tbody>
				</table>
			</div>
			{!total && <p>No matching employees. Try changing the filters.</p>}
			<div className="pager">
				<button
					type="button"
					aria-label="Previous page"
					disabled={!page}
					onClick={() => go(page - 1)}
				>
					<ChevronLeft />
				</button>
				Page {page + 1} of {pages}
				<button
					type="button"
					aria-label="Next page"
					disabled={page + 1 >= pages}
					onClick={() => go(page + 1)}
				>
					<ChevronRight />
				</button>
			</div>
		</section>
	);
}

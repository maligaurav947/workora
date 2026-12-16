import { useState } from "react";
import type { PendingReview, State } from "./model";

export function reviewsFor(rows: PendingReview[], leave: boolean, search: string, employees: State["employees"]) {
	const staff = new Map(employees.map((employee) => [employee.id, employee]));
	const term = search.trim().toLowerCase();
	return rows.flatMap((row) => {
		const person = staff.get(row.employeeId);
		if (!person?.active || (row.kind === "Leave") !== leave) return [];
		const label = [person.name, person.code, row.kind].join(" ").toLowerCase();
		return label.includes(term) ? [{ ...row, person }] : [];
	});
}

export function ReviewQueue({ data, leave, open }: {
	data: State;
	leave: boolean;
	open: (id: string, kind: PendingReview["kind"]) => void;
}) {
	const [search, setSearch] = useState("");
	if (!data.reviewQueue || !data.rights.includes(leave ? "leave.manage" : "attendance.manage")) return null;
	const rows = reviewsFor(data.reviewQueue, leave, search, data.employees);
	const total = rows.reduce((sum, row) => sum + row.count, 0);
	return (
		<details className="review-queue">
			<summary>Pending reviews · {data.reviewQueue.reduce((sum, row) =>
				sum + ((row.kind === "Leave") === leave ? row.count : 0), 0)}</summary>
			<label>Find a pending review
				<input type="search" value={search} placeholder="Employee, ID or request type"
					onChange={(event) => setSearch(event.target.value)} />
			</label>
			<p role="status">{total ? `${total} pending · Oldest first` : search.trim() ? "No matching reviews." : "No reviews pending for this month."}</p>
			<ul>
				{rows.map(({person,kind,count,oldest}) => (
					<li key={person.id + kind}>
						<div><b>{person.name} · {person.code}</b>
							<p>{kind} · {count} pending · Earliest work date {oldest}</p>
						</div>
						<button type="button" aria-label={`Review ${kind} for ${person.name} · ${person.code}`} onClick={() => open(person.id,kind)}>Review</button>
					</li>
				))}
			</ul>
		</details>
	);
}

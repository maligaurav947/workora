import { useState } from "react";
import { Action, Field } from "../administration/Controls";
import type { Props } from "./model";
const labels = {
	bonus: "Bonus and incentives",
	settlement: "Settlement earnings",
	otherDeduction: "Other deductions",
	pf: "PF",
	esic: "ESIC",
	pt: "Professional tax",
	tds: "TDS",
	employer: "Employer contribution",
};
type Evidence = {
	reference: string;
	divisor: number;
	minimumMinutes: number;
	days: {
		day: string;
		basis: string;
		paid: boolean;
		paidUnits?: number;
		minutes: number;
		approvedOvertime: number;
	}[];
	adjustments: Partial<Record<keyof typeof labels, number>> & {
		rates?: Record<string, { basis: number; percent: number }>;
	};
	totals: { basic: number; allowance: number };
};
function Money({ label, name }: { label: string; name: string }) {
	return (
		<label>
			{label}
			<input
				type="number"
				step=".01"
				min="0"
				max="999999999"
				name={name}
				required
			/>
		</label>
	);
}
const rateKeys = ["pf", "esic", "pt", "tds"];
function Deduction({ name, label }: { name: string; label: string }) {
	const [rate, change] = useState(false);
	return (
		<fieldset>
			<legend>{label}</legend>
			<label>
				<input
					type="checkbox"
					checked={rate}
					onChange={(e) => change(e.target.checked)}
				/>{" "}
				Calculate from a reviewed test rate
			</label>
			{rate ? (
				<>
					<Money name={`${name}Basis`} label="Calculation basis" />
					<label>
						Rate (%)
						<input
							type="number"
							min="0"
							max="100"
							step="0.0001"
							name={`${name}Percent`}
							required
						/>
					</label>
				</>
			) : (
				<Money name={name} label="Fixed amount" />
			)}
		</fieldset>
	);
}
export function Payroll({ data, send, month }: Props) {
	const { salary, slip } = data;
	const day = `${month}-01`;
	const prepare = data.rights.includes("payroll.prepare") && !data.own;
	const evidence: Evidence | undefined = slip && JSON.parse(slip.snapshot);
	return (
		<>
			<div>
				<h2>{month} · Payroll</h2>
				<p className="simulation">
					Simulation only. No payments or statutory filings.
				</p>
				{data.report && (
					<details className="report">
						<summary>Monthly salary report</summary>
						{data.reconciliation?.map((r) => (
							<div className="entry" key={r.currency + r.status}>
								<b>
									{r.currency} · {r.status} · {r.count} slips
								</b>
								<p>
									Gross {r.gross} − deductions {r.deductions} = net {r.net}
								</p>
								<p>{r.balanced ? "Arithmetic verified" : "Review mismatch"}</p>
							</div>
						))}
						{!data.report.length && <p>No payroll entries for this month.</p>}
						{data.report.map((row, i) => (
							<div className="entry" key={row.name + String(i)}>
								<b>
									{row.name} · {row.status}
								</b>
								<p>
									{row.currency} · Gross {row.gross} · Deductions{" "}
									{row.deductions} · Net {row.net}
								</p>
							</div>
						))}
					</details>
				)}
				{salary && (
					<p>
						Monthly salary · {salary.currency} {salary.basic} basic +{" "}
						{salary.allowance} allowance from {salary.month}
					</p>
				)}
				{!slip || !evidence ? (
					<p>No visible payslip for this period.</p>
				) : (
					<>
						<h3>
							{slip.status} · {slip.currency} {slip.net.toFixed(2)} net
						</h3>
						<p>
							Gross {slip.gross} · Deductions {slip.deductions}
						</p>
						<p>
							{Number(
								evidence.days
									.reduce(
										(total, d) => total + (d.paidUnits ?? Number(d.paid)),
										0,
									)
									.toFixed(6),
							)}{" "}
							paid days / {evidence.divisor} · {evidence.reference} · Minimum{" "}
							{evidence.minimumMinutes} minutes
						</p>
						<div className="entry">
							Basic {evidence.totals.basic} · Allowance{" "}
							{evidence.totals.allowance}
						</div>
						{Object.entries(labels).map(([key, label]) => (
							<div key={key} className="entry">
								{label} · {evidence.adjustments[key as keyof typeof labels]}
								{evidence.adjustments.rates?.[key] && (
									<small>
										{" "}
										· {evidence.adjustments.rates[key].percent}% of{" "}
										{evidence.adjustments.rates[key].basis}
									</small>
								)}
							</div>
						))}
						<details>
							<summary>Attendance and leave inputs</summary>
							{evidence.days.map((d) => (
								<p key={d.day}>
									{d.day} · {d.basis} ·{" "}
									{d.paid ? `${d.paidUnits ?? 1} paid day(s)` : "Unpaid"} ·{" "}
									{d.minutes} minutes · {d.approvedOvertime} approved overtime
									minutes
								</p>
							))}
						</details>
						{slip.next && !data.own && (
							<Action
								label={`Move to ${slip.next}`}
								save={() =>
									send("advance", { id: slip.id, status: slip.status })
								}
							/>
						)}
						{slip.canVoid && !data.own && (
							<details>
								<summary>Void unapproved draft</summary>
								<p>
									The original calculation stays in the audit history. This
									reopens the month for corrections.
								</p>
								<Action
									label="Confirm void"
									save={() =>
										send("void", { id: slip.id, status: slip.status })
									}
								/>
							</details>
						)}
						{slip.status === "Published" && (
							<button type="button" onClick={() => window.print()}>
								Print payslip
							</button>
						)}
					</>
				)}
			</div>
			{prepare && !slip && (
				<div>
					<h2>Salary version</h2>
					<Action
						label={`Set salary from ${month}`}
						save={(f) =>
							send("salary", {
								day,
								currency: f.get("currency"),
								basic: Number(f.get("basic")),
								allowance: Number(f.get("allowance")),
							})
						}
					>
						<Field
							label="Currency code"
							name="currency"
							pattern="[A-Z]{3}"
							limit={3}
						/>
						<Money name="basic" label="Monthly basic" />
						<Money name="allowance" label="Monthly allowance" />
					</Action>
					{salary && !data.payrollBlockedByRequests && (
						<>
							<h2>Prepare payslip</h2>
							<p>
								Enter reviewed test amounts. A scheduled day counts in full when
								worked minutes meet your threshold. Partial leave prorates the
								work threshold and paid fraction. Full paid leave and paid
								holidays count once. A draft freezes the month’s inputs.
							</p>
							<Action
								label="Create frozen draft"
								save={(f) =>
									send("run", {
										day,
										minimumMinutes: Number(f.get("minimumMinutes")),
										divisor: Number(f.get("divisor")),
										reference: f.get("reference"),
										adjustments: {
											rates: Object.fromEntries(
												rateKeys
													.filter((k) => f.has(`${k}Basis`))
													.map((k) => [
														k,
														{
															basis: Number(f.get(`${k}Basis`)),
															percent: Number(f.get(`${k}Percent`)),
														},
													]),
											),
											...Object.fromEntries(
												Object.keys(labels).map((k) => [k, Number(f.get(k))]),
											),
										},
									})
								}
							>
								<Field
									name="minimumMinutes"
									label="Minimum worked minutes per paid day"
									type="number"
								/>
								<Field
									name="divisor"
									label="Proration divisor in days"
									type="number"
								/>
								<Field name="reference" label="Reviewed policy reference" />
								{Object.entries(labels).map(([key, label]) =>
									rateKeys.includes(key) ? (
										<Deduction key={key} name={key} label={label} />
									) : (
										<Money key={key} name={key} label={label} />
									),
								)}
							</Action>
						</>
					)}
				</div>
			)}
		</>
	);
}

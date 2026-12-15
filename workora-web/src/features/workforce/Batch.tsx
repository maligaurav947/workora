import { useState } from "react";
import type { Send, State } from "./model";
import { Action } from "../administration/Controls";

const formats = {
	employee: [
		"Work email",
		"Full name",
		"Join date",
		"Department",
		"Designation",
	],
	shift: ["Employee ID", "Start", "End", "Grace minutes", "Remote (yes/no)"],
	accrue: ["Employee ID", "Leave type", "Date", "Days"],
	expire: ["Employee ID", "Leave type", "Date", "Days"],
	run: [
		"Employee ID",
		"Month",
		"Divisor",
		"Minimum minutes",
		"Policy reference",
		"Bonus",
		"Deductions",
		"PF",
		"ESIC",
		"PT",
		"TDS",
		"Employer",
		"Settlement",
	],
};
type Kind = keyof typeof formats;
const names: Record<Kind, string> = {
	employee: "Import employees",
	shift: "Import shift roster",
	run: "Prepare payroll drafts",
	accrue: "Post monthly accruals",
	expire: "Expire leave balances",
};

export function parseBatch(kind: Kind, text: string, data: State) {
	const lines = text.trimEnd().split(/\r?\n/);
	if (!text.trim() || lines.length > 100) throw new Error("Paste 1–100 rows.");
	const comma = !text.includes("\t");
	return lines.map((line, i) => {
		const fail = (msg: string): never => {
			throw new Error(`Row ${i + 1}. ${msg}`);
		};
		const fields = line.split(comma ? "," : "\t").map((x) => x.trim());
		if (fields.length !== formats[kind].length || fields.some((x) => !x))
			return fail("Fill every column. Use tabs for values containing commas.");
		const [code, a, b, c, d] = fields;
		function num(value: string) {
			if (!/^\d+(\.\d+)?$/.test(value) || !Number.isFinite(Number(value)))
				return fail("Use nonnegative numbers without separators.");
			return Number(value);
		}
		function date(value: string) {
			if (
				!/^\d{4}-\d\d-\d\d$/.test(value) ||
				Number.isNaN(Date.parse(value)) ||
				new Date(value).toISOString().slice(0, 10) !== value
			)
				return fail("Use YYYY-MM-DD.");
			return value;
		}
		if (kind === "employee") {
			const item = (key: string, name: string) =>
				data.org?.find((x) => x.kind === key && x.name === name)?.id ??
				fail(`Unknown ${key} entry.`);
			return {
				email: code,
				name: a,
				day: date(b),
				departmentId: item("departments", c),
				designationId: item("designations", d),
			};
		}
		const employeeId =
			data.employees.find((e) => e.active && e.code === code)?.id ??
			fail("Use an active employee ID.");
		if (kind === "shift") {
			const iso = /^\d{4}-\d\d-\d\dT\d\d:\d\d(:\d\d)?(Z|[+-]\d\d:\d\d)$/;
			if (!iso.test(a) || !iso.test(b) || !["yes", "no"].includes(d))
				return fail("Use timestamps with offsets and yes or no.");
			return {
				employeeId,
				day: date(a.slice(0, 10)),
				start: a,
				end: b,
				minutes: num(c),
				remote: d === "yes",
			};
		}
		if (kind === "run") {
			const keys = [
				"bonus",
				"otherDeduction",
				"pf",
				"esic",
				"pt",
				"tds",
				"employer",
				"settlement",
			];
			return {
				employeeId,
				day: date(`${a}-01`),
				divisor: num(b),
				minimumMinutes: num(c),
				reference: d,
				adjustments: Object.fromEntries(
					keys.map((k, j) => [k, num(fields[j + 5])]),
				),
			};
		}
		return {
			employeeId,
			typeId:
				data.types.find((t) => t.name === a)?.id ?? fail("Unknown leave type."),
			day: date(b),
			units: num(c),
		};
	});
}

export function Batch({
	tab,
	data,
	send,
}: {
	tab: number;
	data: State;
	send: Send;
}) {
	const kinds: Kind[][] = [
		["employee"],
		["shift"],
		["accrue", "expire"],
		["run"],
	];
	if (
		!data.rights.includes(
			[
				"employees.manage",
				"attendance.manage",
				"leave.manage",
				"payroll.prepare",
			][tab],
		)
	)
		return null;
	return (
		<div className="batch">
			{kinds[tab].map((kind) => (
				<details key={kind}>
					<summary>{names[kind]}</summary>
					<p>
						Paste up to 100 rows from a spreadsheet without headers. Separate
						columns with tabs or plain commas. One error cancels the whole
						batch.
					</p>
					<p>
						{
							[
								"Use existing active member emails and exact department and designation names.",
								"Enter one row per shift. Include the offset, e.g. 2026-12-20T09:00:00+05:30. Vary times to rotate shifts.",
								"Use exact leave type names and dates through today. One entry per type and month for each operation.",
								"Simulation only. Use YYYY-MM and reviewed amounts in each salary currency. Enter 0 for unused amounts.",
							][tab]
						}
					</p>
					<Action
						label="Review and submit"
						save={async (f) => {
							const rows = parseBatch(kind, String(f.get("rows")), data);
							if (
								!window.confirm(
									`${names[kind]} • ${rows.length} rows. Confirm these entries?`,
								)
							)
								throw new Error("Submission cancelled.");
							await send(`batch/${kind}`, { rows });
						}}
					>
						<label>
							{formats[kind].join(" · ")}
							<textarea name="rows" rows={5} required maxLength={150000} />
						</label>
					</Action>
				</details>
			))}
		</div>
	);
}

export function Intake({ employeeId }: { employeeId: string }) {
	const [object, set] = useState("");
	return (
		<details>
			<summary>Send PDF for scanning</summary>
			<p>
				The file remains private until an external scanner approves it and a
				custodian registers the clean copy.
			</p>
			<Action
				label="Upload to quarantine"
				save={async (f) => {
					const file = f.get("file");
					if (
						!(file instanceof File) ||
						file.size > 5242880 ||
						file.type !== "application/pdf"
					)
						throw new Error("Choose a PDF up to 5 MiB.");
					const response = await fetch(
						`/api/v1/workforce/uploads/${employeeId}`,
						{
							method: "POST",
							headers: {
								"X-Workora": "web",
								"Content-Type": "application/pdf",
							},
							body: file,
						},
					);
					if (response.status !== 202)
						throw new Error(
							"Upload failed. Verify your permission, PDF and scanner configuration.",
						);
					set((await response.json()).objectId);
				}}
			>
				<input
					type="file"
					aria-label="Private PDF"
					name="file"
					accept="application/pdf"
					required
				/>
			</Action>
			{object && <p role="status">Pending scan · Object ID {object}</p>}
		</details>
	);
}

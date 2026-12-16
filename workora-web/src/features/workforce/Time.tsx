import { useState } from "react";
import { attendanceReport } from "./attendanceReport";
import { Action, Field } from "../administration/Controls";
import { type Props, dateTime, timestamp } from "./model";
async function locationAtPunch() {
	if (!navigator.geolocation)
		throw new Error("This device cannot verify your location.");
	const coords = await new Promise<GeolocationCoordinates>((resolve, reject) =>
		navigator.geolocation.getCurrentPosition(
			(p) => resolve(p.coords),
			() => reject(new Error("Location could not be verified.")),
			{ timeout: 12000, enableHighAccuracy: true, maximumAge: 0 },
		),
	);
	return {
		latitude: coords.latitude,
		longitude: coords.longitude,
		accuracy: coords.accuracy,
	};
}
function Requests({
	data,
	send,
	leave,
}: {
	data: Props["data"];
	send: Props["send"];
	leave: boolean;
}) {
	const rows = data.requests.filter((x) => (x.kind === "Leave") === leave);
	return (
		<>
			<h3>Requests</h3>
			{rows.length === 0 && <p>No requests this month.</p>}
			{rows.map((r) => (
				<div className="entry" key={r.id} tabIndex={-1} data-review={r.canReview && r.status === "Pending" ? r.kind : undefined}>
					<b>
						{r.day} · {r.kind} · {r.status}
					</b>
					<p>
						{leave
							? `${data.types.find((t) => t.id === r.typeId)?.name} · ${r.minutes ? `First ${r.minutes} min` : "Full shift"}`
							: `${r.minutes} minutes`}
					</p>
					<div className="inline-actions">
						{(r.canReview && r.status === "Pending"
							? ["Approved", "Rejected"]
							: data.own && leave && ["Pending", "Approved"].includes(r.status)
								? ["Cancelled"]
								: []
						).map((s) => (
							<Action
								key={s}
								label={
									s === "Approved"
										? "Approve"
										: s === "Rejected"
											? "Reject"
											: "Cancel leave"
								}
								save={() =>
									send("review", {
										id: r.id,
										day: r.day,
										typeId: r.typeId,
										status: s,
									})
								}
							/>
						))}
					</div>
				</div>
			))}
		</>
	);
}
export function Attendance(props: Props) {
	const { data, send } = props;
	const manager = data.rights.includes("attendance.manage");
	const [filter, setFilter] = useState("all");
	const total = attendanceReport(data.shifts.map((s) => s.hours));
	const shown = data.shifts.filter(
		({ hours: h }) =>
			filter === "all" ||
			(filter === "open"
				? h.open
				: !h.open &&
					(filter === "late"
						? h.late
						: filter === "early"
							? h.early
							: h.extra) > 0),
	);
	if (!manager && !data.own)
		return (
			<div>
				Attendance is restricted to the employee and authorized managers.
			</div>
		);
	return (
		<>
			<div>
				<h2>Shifts and attendance</h2>
				{!data.shifts.length && <p>No shifts scheduled for this month.</p>}
				{data.shifts.length > 0 && (
					<section className="entry" aria-label="Monthly attendance">
						<h3>Recorded time · {props.month}</h3>
						<strong>
							{Math.floor(total.minutes / 60)}h {total.minutes % 60}m ·{" "}
							{total.recorded} recorded shifts
						</strong>
						<p>
							Late arrivals · {total.lateDays} ({total.late} min)
							<br />
							Early departures · {total.earlyDays} ({total.early} min)
							<br />
							Extra time · {total.extra} min
						</p>
						<p>
							Totals exclude {total.open} open shifts. Extra time requires
							separate payroll review.
						</p>
						<label>
							Show shifts
							<select
								value={filter}
								onChange={(event) => setFilter(event.target.value)}
							>
								<option value="all">All shifts</option>
								<option value="open">Open shifts</option>
								<option value="late">Late arrivals</option>
								<option value="early">Early departures</option>
								<option value="extra">Extra time</option>
							</select>
						</label>
						<p role="status">
							{shown.length} of {data.shifts.length} shifts
						</p>
					</section>
				)}
				{shown.map((s) => (
					<div className="entry" key={s.id}>
						<b>
							{s.day} · {s.remote ? "Work from home" : "On site"}
						</b>
						<p>
							{dateTime(s.startUtc)} – {dateTime(s.endUtc)}
						</p>
						<p>
							{s.hours.minutes} min worked · {s.hours.late} late ·{" "}
							{s.hours.early} early · {s.hours.extra} extra
						</p>
						{s.hours.open && <small>Open shift · clock-out pending</small>}
						{s.events.map((p) => (
							<div key={p.atUtc}>
								{p.kind} · {p.source} · {dateTime(p.atUtc)}
							</div>
						))}
						{data.own && data.geofence && !s.remote && (
							<p>
								Each punch checks your position against the work site. Your
								coordinates are discarded after validation.
							</p>
						)}
						{data.own && (
							<div className="inline-actions">
								{(!s.hours.last
									? ["in"]
									: s.hours.last === "out"
										? []
										: s.hours.last === "break"
											? ["resume"]
											: ["break", "out"]
								).map((kind) => (
									<Action
										key={kind}
										label={
											(
												{
													in: "Clock in",
													break: "Start break",
													resume: "End break",
													out: "Clock out",
												} as Record<string, string>
											)[kind]
										}
										save={async () =>
											send("punch", {
												day: s.day,
												kind,
												position:
													data.geofence && !s.remote
														? await locationAtPunch()
														: undefined,
											})
										}
									/>
								))}
							</div>
						)}
					</div>
				))}
				<Requests {...props} leave={false} />
			</div>
			<div>
				{manager && (
					<>
						{data.device && !data.own && (
							<details>
								<summary>Import signed attendance event</summary>
								<Action
									label="Import event"
									save={(f) => {
										const event = JSON.parse(String(f.get("event")));
										return send("device", {
											day: event.day,
											start: event.timestamp,
											kind: event.kind,
											id: event.eventId,
											reference: event.signature,
										});
									}}
								>
									<label>
										Signed device JSON
										<textarea name="event" required maxLength={2048} />
									</label>
								</Action>
							</details>
						)}
						<h2>Assign shift</h2>
						<p>
							Use your local time. For overnight work, select the next date for
							the end.
						</p>
						<Action
							label="Schedule shift"
							save={(f) =>
								send("shift", {
									day: String(f.get("start")).slice(0, 10),
									start: timestamp(f.get("start")),
									end: timestamp(f.get("end")),
									minutes: Number(f.get("grace")),
									units: Number(f.get("weeks")),
									remote: f.has("remote"),
								})
							}
						>
							<label>
								Weekly occurrences (fixed UTC time)
								<input
									type="number"
									min="1"
									max="12"
									name="weeks"
									defaultValue="1"
									required
								/>
							</label>
							<Field name="start" label="Starts" type="datetime-local" />
							<Field name="end" label="Ends" type="datetime-local" />
							<Field
								name="grace"
								label="Grace period in minutes"
								type="number"
							/>
							<label>
								<input type="checkbox" name="remote" />
								Approve work from home
							</label>
						</Action>
					</>
				)}
				{data.own && (
					<>
						<h2>Request review</h2>
						<Action
							label="Submit request"
							save={(f) =>
								send("request", {
									day: f.get("day"),
									kind: f.get("kind"),
									minutes: Number(f.get("minutes")),
								})
							}
						>
							<Field label="Shift date" name="day" type="date" />
							<label>
								Request type
								<select name="kind">
									<option>Correction</option>
									<option>Overtime</option>
								</select>
							</label>
							<Field
								name="minutes"
								label="Corrected total minutes or overtime minutes"
								type="number"
							/>
						</Action>
					</>
				)}
			</div>
		</>
	);
}

export function Leave(props: Props) {
	const { data, send } = props;
	const manager = data.rights.includes("leave.manage");
	const types = (
		<label>
			Leave type
			<select name="typeId" required>
				<option value="">Select a type</option>
				{data.types.map((t) => (
					<option key={t.id} value={t.id}>
						{t.name}
						{t.partialAllowed ? " · partial allowed" : ""}
					</option>
				))}
			</select>
		</label>
	);
	const paid = (
		<label>
			<input type="checkbox" name="paid" />
			Paid
		</label>
	);
	return (
		<>
			<div>
				<h2>Leave and holidays</h2>
				{(manager || data.own) &&
					data.types.map((t) => (
						<div className="entry" key={t.id}>
							<b>
								{t.name} · {t.paid ? "Paid" : "Unpaid"}
							</b>
							<p>{t.balance} days available this year</p>
						</div>
					))}
				{(manager || data.own) && <Requests {...props} leave />}
				<h3>Holiday calendar</h3>
				{!data.holidays.length && <p>No holidays this month.</p>}
				{data.holidays.map((h) => (
					<p key={h.id}>
						{h.day} · {h.name} · {h.paid ? "Paid" : "Unpaid"}
					</p>
				))}
				<h3>Team calendar</h3>
				{!data.calendar.length && <p>No approved team leave this month.</p>}
				{data.calendar.map((c) => (
					<p key={c.day + c.name}>
						{c.day} · {c.name}
					</p>
				))}
			</div>
			{(manager || data.own) && (
				<div>
					{data.own && (
						<>
							<h2>Request a day off</h2>
							<Action
								label="Request leave"
								save={(f) =>
									send("request", {
										kind: "Leave",
										minutes: Number(f.get("minutes")),
										day: f.get("day"),
										typeId: f.get("typeId"),
									})
								}
							>
								{types}
								<Field name="day" label="Scheduled work date" type="date" />
								{data.types.some((t) => t.partialAllowed) && (
									<label>
										Minutes from shift start (0 for the whole shift)
										<input
											type="number"
											min={0}
											max={1439}
											name="minutes"
											required
											defaultValue={0}
										/>
										<p>
											For a half day enter half the scheduled duration. Clock in
											after approval and the end of this period.
										</p>
									</label>
								)}
							</Action>
						</>
					)}
					{manager && (
						<>
							{!data.own && (
								<>
									<h2>Leave allowance</h2>
									<Action
										label="Post allowance"
										save={(f) =>
											send(String(f.get("reason")), {
												day: f.get("day"),
												typeId: f.get("typeId"),
												units: Number(f.get("units")),
											})
										}
									>
										<label>
											Entry
											<select name="reason">
												<option value="grant">Grant days</option>
												<option value="accrue">Monthly accrual</option>
												<option value="expire">Expire available days</option>
												<option value="comp-off">
													Credit approved overtime on the selected date
												</option>
												<option value="carry">Carry from previous year</option>
											</select>
										</label>
										{types}
										<Field name="day" label="Effective date" type="date" />
										<label>
											Days (fractions for accrual and expiry only)
											<input
												type="number"
												name="units"
												required
												min="0.000001"
												step="0.000001"
												max="366"
											/>
										</label>
									</Action>
								</>
							)}
							<details>
								<summary>Create leave type</summary>
								<Action
									label="Create type"
									save={(f) =>
										send("leave-type", {
											active: f.has("partial"),
											name: f.get("name"),
											paid: f.has("paid"),
										})
									}
								>
									<Field name="name" label="Type name" />
									<label>
										<input type="checkbox" name="partial" /> Allow partial leave
										at shift start
									</label>
									<p>
										Use a proportional work threshold for the remainder. Payroll
										credits paid leave and qualifying work separately.
									</p>
									{paid}
								</Action>
							</details>
							<details>
								<summary>Add holiday</summary>
								<Action
									label="Save holiday"
									save={(f) =>
										send("holiday", {
											name: f.get("name"),
											day: f.get("day"),
											paid: f.has("paid"),
										})
									}
								>
									<Field name="name" label="Holiday name" />
									<Field name="day" label="Date" type="date" />
									{paid}
								</Action>
							</details>
						</>
					)}
				</div>
			)}
		</>
	);
}

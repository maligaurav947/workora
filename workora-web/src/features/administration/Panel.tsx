import { Skeleton } from "../../components/Skeleton";
import { PageHeading } from "../../components/PageHeading";
import { useEffect, useState } from "react";
import { Action, Field, request } from "./Controls";
import { Security, type Profile, type Session } from "./Security";
type Entry = { id: string; name: string; version: string };
type Role = Entry & { grants: string };
type Item = Entry & { kind: string; active: boolean };
type Member = {
	id: string;
	email: string;
	owner: boolean;
	roleId: string;
	active: boolean;
	version: string;
};
type Overview = {
	secure: boolean;
	rights: string[];
	legalName: string;
	theme?: string | null;
	version: string;
	items: Item[];
	roles: Role[] | null;
	users: Member[] | null;
	permissions: string[];
};
type Event = {
	trace: string;
	actor: string;
	action: string;
	atUtc: string;
	target: string;
};
type Data = { overview: Overview; profile: Profile; sessions: Session[] };
const kinds = ["branches", "locations", "departments", "designations"];
const admin = "administration/";
function Audit() {
	const [page, setPage] = useState(1);
	const [events, setEvents] = useState<Event[]>();
	const [error, setError] = useState(false);
	useEffect(() => {
		let active = true;
		if (error) return;
		request<Event[]>(`${admin}audit?page=${page}`)
			.then((rows) => {
				if (active) setEvents(rows);
			})
			.catch(() => {
				if (active) setError(true);
			});
		return () => {
			active = false;
		};
	}, [page, error]);
	if (error) return <><small role="alert">Audit log unavailable.</small><button type="button" onClick={() => setError(false)}>Retry</button></>;
	if (!events) return <Skeleton label="Loading audit events…" layout="table" />;
	return (
		<>
			<h2>Audit log</h2>
			{!events.length && <p>No events on this page.</p>}
			{events.map((e) => (
				<details key={e.trace}>
					<summary>
						{new Date(e.atUtc).toLocaleString()} · {e.action}
					</summary>
					Actor {e.actor}
					<br />
					Target {e.target}
					<br />
					Trace {e.trace}
				</details>
			))}
			<button
				type="button"
				disabled={page === 1}
				onClick={() => {
					setEvents(undefined);
					setPage(page - 1);
				}}
			>
				Previous
			</button>
			<button
				type="button"
				disabled={events.length < 20}
				onClick={() => {
					setEvents(undefined);
					setPage(page + 1);
				}}
			>
				Next
			</button>
		</>
	);
}
export function Panel({
	back,
	exit,
}: {
	back: () => void;
	exit: (s: string) => void;
}) {
	const [data, setData] = useState<Data>();
	const [error, setError] = useState("");
	const [notice, setNotice] = useState("");
	const [tab, setTab] = useState("Account");
	const [revision, reload] = useState(0);
	function refresh(message: string) {
		setNotice(message);
		setData(undefined);
		setError("");
		reload((v) => v + 1);
	}
	// biome-ignore lint/correctness/useExhaustiveDependencies: revision triggers a fresh server snapshot after writes.
	useEffect(() => {
		let active = true;
		Promise.all([
			request<Overview>("administration"),
			request<Profile>("auth/profile"),
			request<Session[]>("auth/sessions"),
		])
			.then(([overview, profile, sessions]) => {
				if (active) setData({ overview, profile, sessions });
			})
			.catch((e) => {
				if (active) setError(e.message);
			});
		return () => {
			active = false;
		};
	}, [revision]);
	const o = data?.overview;
	const allows = (right: string) => o?.rights.includes(right);
	const tabs = [
		"Account",
		...(o?.secure ? ["Register company"] : []),
		...(allows("company.edit") ? ["Company"] : []),
		...kinds.filter((k) => allows(`${k}.manage`)),
		...(o?.users ? ["Users", "Roles"] : []),
		...(allows("audit.read") ? ["Audit"] : []),
	];
	async function save(path: string, body: unknown, message = "Changes saved.") {
		await request(admin + path, body);
		refresh(message);
	}
	function roleForm(role?: Role) {
		return (
			<Action
				key={role?.id ?? "create"}
				label={role ? "Update role" : "Create role"}
				save={(f) =>
					save("roles", {
						id: role?.id,
						version: role?.version,
						name: f.get("name"),
						grants: f.getAll("permission"),
					})
				}
			>
				<Field label="Role name" name="name" value={role?.name} />
				<fieldset>
					<legend>Company permissions</legend>
					{o?.permissions.map((g) => (
						<label key={g}>
							<input
								type="checkbox"
								name="permission"
								value={g}
								defaultChecked={role?.grants.split(",").includes(g)}
							/>
							{g}
						</label>
					))}
				</fieldset>
			</Action>
		);
	}
	return (
		<section className="panel">
			<button type="button" onClick={back}>
				← Back to workspace
			</button>
			<PageHeading title="Settings" />
			{error ? (
				<>
					<small role="alert">{error}</small>
					<button type="button" onClick={() => refresh("")}>
						Retry
					</button>
				</>
			) : !o || !data ? (
				<Skeleton label="Loading settings…" layout="form" />
			) : (
				<>
					<p>{o.legalName}</p>
					<nav aria-label="Settings">
						{tabs.map((t) => (
							<button
								type="button"
								key={t}
								aria-pressed={tab === t}
								onClick={() => {
									setTab(t);
									setNotice("");
								}}
							>
								{t}
							</button>
						))}
					</nav>
					{notice && <p role="status">{notice}</p>}
					{!tabs.includes(tab) ? (
						<p role="alert">This section is no longer available.</p>
					) : (
						<>
							{tab === "Account" && (
								<Security
									profile={data.profile}
									sessions={data.sessions}
									refresh={refresh}
									exit={exit}
								/>
							)}
							{tab === "Register company" && (
								<>
									<h2>Register company</h2>
									<p>
										You’ll be the owner of a separate workspace. Sign out and
										use the new workspace ID to enter it.
									</p>
									<Action
										label="Create workspace"
										save={(f) =>
											save(
												"register",
												{ slug: f.get("slug"), name: f.get("name") },
												"Workspace created. Sign in using " +
													f.get("slug") +
													".",
											)
										}
									>
										<Field name="name" label="Legal name" limit={200} />
										<Field
											name="slug"
											label="Workspace ID · 3–60 lowercase letters, numbers or hyphens"
											pattern="[a-z0-9]+(-[a-z0-9]+)*"
											limit={60}
										/>
									</Action>
								</>
							)}
							{tab === "Company" && (
								<Action
									label="Update company"
									save={(f) =>
										save("company", {
											name: f.get("name"),
											version: o.version,
											theme: f.get("theme"),
										})
									}
								>
									<Field
										name="name"
										label="Legal name"
										value={o.legalName}
										limit={200}
									/>
									<label>
										Workspace accent
										<select name="theme" defaultValue={o.theme ?? "teal"}>
											<option value="indigo">Indigo</option>
											<option value="teal">Teal</option>
											<option value="plum">Plum</option>
										</select>
									</label>
								</Action>
							)}
							{kinds.includes(tab) && (
								<div key={tab}>
									<h2>{tab}</h2>
									<Action
										label="Add entry"
										save={(f) => save(`items/${tab}`, { name: f.get("name") })}
									>
										<Field name="name" label="New name" />
									</Action>
									{!o.items.some((x) => x.kind === tab) && (
										<p>No entries yet.</p>
									)}
									{o.items
										.filter((x) => x.kind === tab)
										.map((x) => (
											<Action
												key={x.id}
												label="Update entry"
												save={(f) =>
													save(`items/${tab}`, {
														id: x.id,
														name: f.get("name"),
														active: f.has("active"),
														version: x.version,
													})
												}
											>
												<Field label="Name" name="name" value={x.name} />
												<label>
													<input
														type="checkbox"
														name="active"
														defaultChecked={x.active}
													/>
													Active
												</label>
											</Action>
										))}
								</div>
							)}
							{tab === "Roles" && (
								<>
									<h2>Roles and permissions</h2>
									{roleForm()}
									{o.roles?.map((r) => (
										<details key={r.id}>
											<summary>{r.name}</summary>
											{roleForm(r)}
										</details>
									))}
								</>
							)}
							{tab === "Users" && (
								<>
									<h2>Workspace users</h2>
									<p>
										Invite a new account. Share the workspace ID separately. The
										recipient sets a password with the emailed reset code.
										Delegated permissions require verified email and MFA.
									</p>
									<Action
										label="Invite user"
										save={(f) =>
											save(
												"users",
												{ email: f.get("email") },
												"Account created. Email queued.",
											)
										}
									>
										<Field
											type="email"
											name="email"
											label="Work email"
											limit={254}
										/>
									</Action>
									{o.users?.map((m) =>
										m.owner ? (
											<p key={m.id}>{m.email} · Owner</p>
										) : (
											<Action
												key={m.id}
												label="Update access"
												save={(f) =>
													save("access", {
														id: m.id,
														version: m.version,
														roleId: f.get("role") || null,
														active: f.has("active"),
													})
												}
											>
												<b>{m.email}</b>
												<label>
													Role
													<select name="role" defaultValue={m.roleId ?? ""}>
														<option value="">Member</option>
														{o.roles?.map((r) => (
															<option key={r.id} value={r.id}>
																{r.name}
															</option>
														))}
													</select>
												</label>
												<label>
													<input
														type="checkbox"
														name="active"
														defaultChecked={m.active}
													/>
													Active
												</label>
											</Action>
										),
									)}
								</>
							)}
							{tab === "Audit" && <Audit />}
						</>
					)}
				</>
			)}
		</section>
	);
}

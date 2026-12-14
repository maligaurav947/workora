import { useState } from "react";
import { Action, Field, request } from "./Controls";
export type Profile = {
	displayName: string;
	email: string;
	emailConfirmed: boolean;
	twoFactorEnabled: boolean;
	version: string;
};
export type Session = {
	id: string;
	started: string;
	expires: string;
	current: boolean;
};
export function Security({
	profile: p,
	sessions,
	refresh,
	exit,
}: {
	profile: Profile;
	sessions: Session[];
	refresh: (message: string) => void;
	exit: (message: string) => void;
}) {
	const [secret, setSecret] = useState("");
	return (
		<>
			<h2>My profile</h2>
			<p>
				{p.email} · {p.emailConfirmed ? "Verified" : "Unverified"}
			</p>
			<Action
				label="Save profile"
				save={async (f) => {
					await request("auth/profile", {
						name: f.get("name"),
						version: p.version,
					});
					refresh("Profile updated.");
				}}
			>
				<Field
					name="name"
					label="Display name"
					value={p.displayName ?? ""}
					limit={100}
				/>
			</Action>
			{!p.emailConfirmed ? (
				<>
					<h2>Verify email</h2>
					<Action
						label="Send verification code"
						save={async () => {
							await request("auth/send-verification", {});
							refresh("Check your email. The code expires in 15 minutes.");
						}}
					/>
					<Action
						label="Verify email"
						save={async (f) => {
							await request("auth/verify-email", { token: f.get("token") });
							refresh("Email verified.");
						}}
					>
						<Field name="token" label="Verification code" limit={4096} />
					</Action>
				</>
			) : p.twoFactorEnabled ? (
				<p>Authenticator enabled</p>
			) : (
				<>
					<h2>Two-factor authentication</h2>
					{!secret ? (
						<Action
							label="Set up authenticator"
							save={async (f) =>
								setSecret(
									(
										await request<{ secret: string }>("auth/mfa/setup", {
											password: f.get("current"),
										})
									).secret,
								)
							}
						>
							<Field
								name="current"
								label="Current password"
								type="password"
								limit={256}
							/>
						</Action>
					) : (
						<Action
							label="Enable MFA"
							save={async (f) => {
								await request("auth/mfa/verify", {
									code: f.get("code"),
									password: "",
								});
								exit(
									"MFA enabled. Use the next authenticator code to sign in.",
								);
							}}
						>
							<p>
								Enter this private key in your authenticator app. Choose
								time-based codes. Keep the key private.
							</p>
							<code>{secret}</code>
							<Field
								name="code"
								label="Authenticator code"
								pattern="[0-9]{6}"
							/>
						</Action>
					)}
				</>
			)}
			<h2>Active sessions</h2>
			<Action
				label="Extend current session"
				save={async () => {
					await request("auth/refresh", {});
					refresh("Session renewed for up to ten minutes.");
				}}
			/>
			{sessions.map((s) => (
				<Action
					key={s.id}
					label={s.current ? "Sign out here" : "Revoke session"}
					save={async () => {
						await request(`auth/sessions/${s.id}/revoke`, {});
						if (s.current) exit("Session ended.");
						else refresh("Session revoked.");
					}}
				>
					{s.current ? "This session" : "Other session"} ·{" "}
					{new Date(s.started).toLocaleString()}
					<br />
					Expires {new Date(s.expires).toLocaleTimeString()}
				</Action>
			))}
		</>
	);
}

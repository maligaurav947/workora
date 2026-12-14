import { useState } from "react";
import { Action, Field, request } from "../administration/Controls";
export function Recovery({ back }: { back: (message: string) => void }) {
	const [email, setEmail] = useState("");
	const [reset, setReset] = useState(false);
	return (
		<section className="panel">
			<h1>{reset ? "Reset password" : "Forgot password?"}</h1>
			{reset ? (
				<>
					<p>
						{email
							? "If your account is eligible, check your email for a code. "
							: ""}
						Codes expire after 15 minutes. Use 12–256 characters with uppercase,
						lowercase, a number and a symbol.
					</p>
					<Action
						label="Reset password"
						save={async (f) => {
							if (f.get("password") !== f.get("confirm"))
								throw new Error("Passwords do not match.");
							await request("auth/reset-password", {
								email: f.get("email"),
								token: f.get("token"),
								password: f.get("password"),
							});
							back("Password reset. Sign in with your new password.");
						}}
					>
						<Field
							name="email"
							label="Work email"
							type="email"
							value={email}
							limit={254}
						/>
						<Field name="token" label="Reset code" limit={4096} />
						<Field
							name="password"
							label="New password"
							type="password"
							limit={256}
						/>
						<Field
							name="confirm"
							label="Confirm password"
							type="password"
							limit={256}
						/>
					</Action>
				</>
			) : (
				<>
					<p>Enter your work email to request a reset code.</p>
					<Action
						label="Send reset code"
						save={async (f) => {
							await request("auth/forgot-password", { email: f.get("email") });
							setEmail(String(f.get("email")));
							setReset(true);
						}}
					>
						<Field name="email" label="Work email" type="email" limit={254} />
					</Action>
					<button type="button" onClick={() => setReset(true)}>
						I have a reset code
					</button>
				</>
			)}
			<button type="button" onClick={() => back("")}>
				Back to sign in
			</button>
		</section>
	);
}

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import {
	ArrowRight,
	Building2,
	Mail,
	LockKeyhole,
	Eye,
	EyeOff,
} from "lucide-react";

const schema = z.object({
	workspace: z.string().trim().min(1, "Enter your workspace ID").max(100),
	email: z.email("Enter a valid work email").max(254),
	password: z.string().min(1, "Enter your password").max(256),
});
const fields = [
	["workspace", "Workspace ID", "your-company", Building2, "organization"],
	["email", "Work email", "you@company.com", Mail, "username"],
	[
		"password",
		"Password",
		"Enter your password",
		LockKeyhole,
		"current-password",
	],
] as const;

export function Login({ done }: { done: () => void }) {
	const [visible, show] = useState(false);
	const {
		register,
		handleSubmit,
		setError,
		formState: { errors, isSubmitting },
	} = useForm({ resolver: zodResolver(schema) });
	return (
		<form
			noValidate
			onSubmit={handleSubmit(async (values) => {
				// Credentials never pass through the Redux action log.
				try {
					const result = await fetch("/api/v1/auth/login", {
						method: "POST",
						headers: { "Content-Type": "application/json", "X-Workora": "web" },
						body: JSON.stringify(values),
					});
					if (result.status === 204) {
						done();
						return;
					}
					setError("root", {
						message:
							result.status === 429
								? "Too many attempts. Try again in a minute."
								: result.status === 401
									? "Check your workspace ID, email and password."
									: "Sign-in is unavailable. Try again later.",
					});
				} catch {
					setError("root", { message: "Check your connection and try again." });
				}
			})}
		>
			<h1>Welcome back</h1>
			<p>Sign in to your Workora workspace.</p>
			{fields.map(([key, label, placeholder, Icon, auto]) => (
				<div key={key} className="field">
					<label htmlFor={key}>{label}</label>
					<div className="control">
						<Icon size={19} />
						<input
							{...register(key)}
							id={key}
							placeholder={placeholder}
							autoComplete={auto}
							aria-invalid={!!errors[key]}
							aria-describedby={errors[key] ? `${key}Error` : undefined}
							type={
								key === "password" && !visible
									? "password"
									: key === "email"
										? "email"
										: "text"
							}
						/>
						{key === "password" && (
							<button
								type="button"
								aria-label={visible ? "Hide password" : "Show password"}
								onClick={() => show(!visible)}
							>
								{visible ? <EyeOff size={19} /> : <Eye size={19} />}
							</button>
						)}
					</div>
					{errors[key] && (
						<small id={`${key}Error`} role="alert">
							{errors[key].message}
						</small>
					)}
				</div>
			))}
			{errors.root && <small role="alert">{errors.root.message}</small>}
			<button type="submit" className="primary" disabled={isSubmitting}>
				{isSubmitting ? "Signing in…" : "Sign in"}
				<ArrowRight size={19} />
			</button>
		</form>
	);
}

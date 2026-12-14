import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { loginSchema } from "../../schemas/login";
import { ArrowRight, Eye, EyeOff } from "lucide-react";

import { fields } from "./fields";
export function Login({ done }: { done: () => void }) {
	const [visible, show] = useState(false);
	const {
		register,
		handleSubmit,
		setError,
		formState: { errors, isSubmitting },
	} = useForm({ resolver: zodResolver(loginSchema) });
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
									? "Check your workspace, credentials and authenticator code. Repeated failures temporarily lock your account."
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
			<details className="mt-4">
				<summary>Use authenticator code</summary>
				<label htmlFor="otp">6-digit code</label>
				<div className="control">
					<input
						id="otp"
						inputMode="numeric"
						autoComplete="one-time-code"
						maxLength={6}
						{...register("code")}
					/>
				</div>
			</details>
			{errors.root && <small role="alert">{errors.root.message}</small>}
			<button type="submit" className="primary" disabled={isSubmitting}>
				{isSubmitting ? "Signing in…" : "Sign in"}
				<ArrowRight size={19} />
			</button>
		</form>
	);
}

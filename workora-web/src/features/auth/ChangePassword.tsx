import { PageHeading } from "../../components/PageHeading";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";

const schema = z
	.object({
		currentPassword: z.string().min(1, "Enter your current password").max(256),
		newPassword: z
			.string()
			.min(12, "Use at least 12 characters")
			.max(256)
			.regex(
				/^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^a-zA-Z0-9])/,
				"Include uppercase, lowercase, a number and a symbol",
			),
		confirm: z.string(),
	})
	.refine((v) => v.currentPassword !== v.newPassword, {
		path: ["newPassword"],
		message: "Choose a different password",
	})
	.refine((v) => v.confirm === v.newPassword, {
		path: ["confirm"],
		message: "Passwords do not match",
	});

export function ChangePassword({
	done,
	cancel,
}: {
	done: (changed: boolean) => void;
	cancel: () => void;
}) {
	const {
		register,
		handleSubmit,
		setError,
		formState: { errors, isSubmitting },
	} = useForm({ resolver: zodResolver(schema) });
	return (
		<form
			noValidate
			onSubmit={handleSubmit(async ({ currentPassword, newPassword }) => {
				try {
					const response = await fetch("/api/v1/auth/change-password", {
						method: "POST",
						headers: { "Content-Type": "application/json", "X-Workora": "web" },
						body: JSON.stringify({ currentPassword, newPassword }),
					});
					if (response.status === 204 || response.status === 401)
						return done(response.status === 204);
					setError("root", {
						message:
							response.status === 429
								? "Too many attempts. Wait a minute and try again."
								: response.status === 400
									? "Check your current password and choose a different new password."
									: "Could not save changes. Try again.",
					});
				} catch {
					setError("root", {
						message: "Connection lost. Sign in again to check your password.",
					});
				}
			})}
		>
			<PageHeading title="Change password" />
			<p>
				Use 12–256 characters with uppercase and lowercase letters, a number and
				a symbol. Changing your password signs you out on all devices.
			</p>
			{(
				[
					["currentPassword", "Current password"],
					["newPassword", "New password"],
					["confirm", "Confirm new password"],
				] as const
			).map(([key, label]) => (
				<div className="field" key={key}>
					<label htmlFor={key}>{label}</label>
					<div className="control flex">
						<input
							id={key}
							type="password"
							autoComplete={
								key === "currentPassword" ? "current-password" : "new-password"
							}
							aria-invalid={!!errors[key]}
							aria-describedby={errors[key] ? `${key}-error` : undefined}
							{...register(key)}
						/>
					</div>
					{errors[key] && (
						<small id={`${key}-error`} role="alert">
							{errors[key].message}
						</small>
					)}
				</div>
			))}
			{errors.root && <small role="alert">{errors.root.message}</small>}
			<button type="submit" className="primary" disabled={isSubmitting}>
				{isSubmitting ? "Saving…" : "Save password"}
			</button>
			<button type="button" disabled={isSubmitting} onClick={cancel}>
				Cancel
			</button>
		</form>
	);
}

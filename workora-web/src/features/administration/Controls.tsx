import { useState, type ReactNode } from "react";

export function request<T = void>(path: string, body?: unknown): Promise<T>;
export async function request(path: string, body?: unknown): Promise<unknown> {
	const response = await fetch(
		`/api/v1/${path}`,
		body === undefined
			? { signal: AbortSignal.timeout(60000) }
			: {
					method: "POST",
					headers: { "Content-Type": "application/json", "X-Workora": "web" },
					body: JSON.stringify(body),
				},
	);
	if (!response.ok) {
		const errors: Record<number, string> = {
			401: "Session expired. Sign in again.",
			403: "You do not have permission for this action.",
			404: "Record unavailable.",
			409: "Duplicate or outdated entry. Refresh and try again.",
			429: "Too many requests. Try again in a minute.",
			503: "Service is unavailable. Contact your administrator.",
		};
		throw new Error(
			errors[response.status] ?? "Check your entries and try again.",
		);
	}
	return response.headers.get("content-type")?.includes("application/json")
		? response.json()
		: undefined;
}

export function Action({
	children,
	label,
	save,
}: {
	children?: ReactNode;
	label: string;
	save: (data: FormData) => Promise<void>;
}) {
	const [busy, setBusy] = useState(false);
	const [error, setError] = useState("");
	return (
		<form
			className="action"
			onSubmit={async (event) => {
				event.preventDefault();
				if (busy) return;
				const form = event.currentTarget;
				setBusy(true);
				setError("");
				try {
					await save(new FormData(form));
					form.reset();
				} catch (e) {
					setError(e instanceof Error ? e.message : "Try again later.");
				} finally {
					setBusy(false);
				}
			}}
		>
			{children}
			{error && <small role="alert">{error}</small>}
			<button className="primary" type="submit" disabled={busy}>
				{busy ? "Working…" : label}
			</button>
		</form>
	);
}
export function Field({
	label,
	name,
	value,
	type = "text",
	limit = 120,
	pattern,
}: {
	label: string;
	name: string;
	value?: string;
	type?: string;
	limit?: number;
	pattern?: string;
}) {
	return (
		<label>
			{label}
			<input
				name={name}
				defaultValue={value}
				required
				type={type}
				maxLength={limit}
				pattern={pattern}
				autoComplete={
					type === "password"
						? name === "current"
							? "current-password"
							: "new-password"
						: "off"
				}
			/>
		</label>
	);
}

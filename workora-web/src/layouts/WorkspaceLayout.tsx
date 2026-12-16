import { useState, type ReactNode } from "react";
import { Brand } from "../components/Brand";
import { ThemePicker } from "../components/Theme";
export function WorkspaceLayout({ children, preview = false }: { children: ReactNode; preview?: boolean }) {
	const [art, setArt] = useState<"pending" | "ready" | "failed">("pending");
	return (
		<main className="auth-shell">
			<aside>
				<Brand />
				{art !== "failed" && (
					<picture className="skyline" aria-hidden="true" data-state={art}>
						<img src={`${import.meta.env.BASE_URL}workora-city.svg`} alt=""
							onLoad={() => setArt("ready")} onError={() => setArt("failed")} />
					</picture>
				)}
				<div>
					<h2>Your workday<br />in one place.</h2>
					<span>Manage time, leave and employee requests across your workspace.</span>
				</div>
			</aside>
			<article>{children}{!preview && <ThemePicker />}</article>
		</main>
	);
}

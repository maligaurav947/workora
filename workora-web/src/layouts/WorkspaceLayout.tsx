import type { ReactNode } from "react";
import { Brand } from "../components/Brand";
import { ThemePicker } from "../components/Theme";
export function WorkspaceLayout({ children, preview = false }: { children: ReactNode; preview?: boolean }) {
	return (
		<main className="auth-shell">
			<aside>
				<Brand />
				<div>
					<h2>Your workday<br />in one place.</h2>
					<span>Manage time, leave and employee requests across your workspace.</span>
				</div>
			</aside>
			<article>{children}{!preview && <ThemePicker />}</article>
		</main>
	);
}

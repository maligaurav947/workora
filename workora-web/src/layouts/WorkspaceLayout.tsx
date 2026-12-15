import type { ReactNode } from "react";
import { Brand } from "../components/Brand";
export function WorkspaceLayout({ children }: { children: ReactNode }) {
	return (
		<main className="auth-shell">
			<aside>
				<Brand />
				<div>
					<h2>
						Work smarter.
						<br />
						Manage better.
					</h2>
					<span>Human resources management</span>
				</div>
			</aside>
			<article>{children}</article>
		</main>
	);
}

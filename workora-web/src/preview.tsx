import { createRoot } from "react-dom/client";
import { WorkspaceLayout } from "./layouts/WorkspaceLayout";
import { fields } from "./features/auth/fields";
import "./assets/theme.css";

// Static public preview. No form, session provider or authentication client.
export function Preview() {
	return (
		<WorkspaceLayout preview>
			<section>
				<h1>Welcome back</h1>
				<p>Workora SIT preview · Sign-in is disabled.</p>
				{fields.map(([key, label, placeholder, Icon]) => (
					<div key={key} className="field">
						<label htmlFor={key}>{label}</label>
						<div className="control">
							<Icon size={19} />
							<input
								id={key}
								disabled
								autoComplete="off"
								placeholder={placeholder}
							/>
						</div>
					</div>
				))}
				<button className="primary" type="button" disabled>
					Sign in
				</button>
			</section>
		</WorkspaceLayout>
	);
}
const root = document.getElementById("root");
if (root) createRoot(root).render(<Preview />);

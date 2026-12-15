import { createRoot } from "react-dom/client";
import { Provider } from "react-redux";
import { BrowserRouter, useLocation } from "react-router-dom";
import { store } from "./app/store";
import { Router } from "./app/router";
import "./assets/theme.css";
import { WorkspaceLayout } from "./layouts/WorkspaceLayout";
import "./assets/interface.css";
function Application() {
	return useLocation().pathname.startsWith("/app/") ? (
		<main className="dashboard">
			<Router />
		</main>
	) : (
		<WorkspaceLayout>
			<Router />
		</WorkspaceLayout>
	);
}
const root = document.getElementById("root");
if (root)
	createRoot(root).render(
		<Provider store={store}>
			<BrowserRouter>
				<Application />
			</BrowserRouter>
		</Provider>,
	);

import { createRoot } from "react-dom/client";
import { Provider } from "react-redux";
import { BrowserRouter } from "react-router-dom";
import { store } from "./app/store";
import { Router } from "./app/router";
import "./assets/theme.css";
import { WorkspaceLayout } from "./layouts/WorkspaceLayout";
const root = document.getElementById("root");
if (root)
	createRoot(root).render(
		<Provider store={store}>
			<BrowserRouter>
				<WorkspaceLayout>
					<Router />
				</WorkspaceLayout>
			</BrowserRouter>
		</Provider>,
	);

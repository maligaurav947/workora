import { createRoot } from "react-dom/client";
import { Provider } from "react-redux";
import { BrowserRouter } from "react-router-dom";
import { store } from "./app/store";
import { Router } from "./app/router";
import "./theme.css";
const root = document.getElementById("root");
if (root)
	createRoot(root).render(
		<Provider store={store}>
			<BrowserRouter>
				<main>
					<aside>
						<strong>
							<svg
								aria-hidden="true"
								width="42"
								height="38"
								viewBox="0 0 42 38"
							>
								<path
									fill="currentColor"
									d="M0 5h9l7 20-4 9h-2zm13 0h9l6 17L34 5h8L31 34h-7z"
								/>
							</svg>
							Workora
						</strong>
						<div>
							<h2>
								Work smarter.
								<br />
								Manage better.
							</h2>
							<span>Human resources management</span>
						</div>
					</aside>
					<article>
						<Router />
					</article>
				</main>
			</BrowserRouter>
		</Provider>,
	);

import { useState } from "react";
import { ChangePassword } from "../features/auth/ChangePassword";
import { Navigate, Route, Routes } from "react-router-dom";
import { useDispatch } from "react-redux";
import { Login } from "../features/auth/Login";
import { api } from "../services/baseApi";

export function Router() {
	const { data, error, isFetching, refetch } = api.useMeQuery(undefined, {
		pollingInterval: location.pathname === "/app/profile" ? 60000 : 0,
	});
	const [logout, state] = api.useLogoutMutation();
	const dispatch = useDispatch();
	const [changing, setChanging] = useState(false);
	const [notice, setNotice] = useState("");
	if (isFetching && !data) return <p role="status">Checking your session…</p>;
	if (error && (!("status" in error) || error.status !== 401))
		return (
			<section>
				<p role="alert">
					{"status" in error && error.status === 403
						? "Access denied."
						: "Could not reach your workspace."}
				</p>
				<button type="button" className="primary" onClick={refetch}>
					Try again
				</button>
			</section>
		);
	const active = data && !error;
	const path = active ? "/app/profile" : "/auth/login";
	return (
		<Routes>
			<Route
				path={path}
				element={
					active && changing ? (
						<ChangePassword
							cancel={() => setChanging(false)}
							done={(changed) => {
								setChanging(false);
								setNotice(
									changed
										? "Password changed. Sign in with your new password."
										: "Session expired. Sign in again.",
								);
								dispatch(api.util.resetApiState());
							}}
						/>
					) : active ? (
						<section>
							<h1>{data.company}</h1>
							<p>You're signed in to your workspace.</p>
							<button
								type="button"
								disabled={state.isLoading}
								onClick={() => setChanging(true)}
							>
								Change password
							</button>
							{state.isError && (
								<small role="alert">Sign-out failed. Try again.</small>
							)}
							<button
								type="button"
								className="primary"
								disabled={state.isLoading}
								onClick={async () => {
									if ("data" in (await logout()))
										dispatch(api.util.resetApiState());
								}}
							>
								Sign out of all sessions
							</button>
						</section>
					) : (
						<section>
							{notice && <p role="status">{notice}</p>}
							<Login
								done={() => {
									setChanging(false);
									setNotice("");
									void refetch();
								}}
							/>
						</section>
					)
				}
			/>
			<Route path="*" element={<Navigate replace to={path} />} />
		</Routes>
	);
}

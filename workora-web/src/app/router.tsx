import { Skeleton } from "../components/Skeleton";
import { PageHeading } from "../components/PageHeading";
import { Portal } from "../layouts/Portal";
import { Overview } from "../features/dashboard/Overview";
import { useNavigate } from "react-router-dom";
import { lazy, Suspense } from "react";
import { EmployeeServices } from "../features/services/EmployeeServices";
import { Panel } from "../features/administration/Panel";
import { Recovery } from "../features/auth/Recovery";
import { useState } from "react";
import { ChangePassword } from "../features/auth/ChangePassword";
import { Dashboard } from "../features/dashboard/Dashboard";
import { Link, useLocation, Navigate, Route, Routes } from "react-router-dom";
import { useDispatch } from "react-redux";
import { Login } from "../features/auth/Login";
import { api } from "../services/baseApi";

const Workforce = lazy(() =>
	import("../features/workforce/Workforce").then((m) => ({
		default: m.Workforce,
	})),
);
export function Router() {
	const navigate = useNavigate();
	const { pathname } = useLocation();
	const { data, error, isFetching, refetch } = api.useSummaryQuery(undefined, {
		pollingInterval: pathname.startsWith("/app/") ? 60000 : 0,
	});
	const [logout, state] = api.useLogoutMutation();
	const dispatch = useDispatch();
	const [settings, setSettings] = useState(false);
	const [recover, setRecover] = useState(false);
	const [changing, setChanging] = useState(false);
	const [notice, setNotice] = useState("");
	if (isFetching && !data) return <Skeleton label="Checking your session…" layout={pathname.startsWith("/app/") ? "workspace" : "form"} />;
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
	const path = active ? "/app/dashboard" : "/auth/login";
	const routes = (
		<Routes>
			{active && <Route path="/app/services" element={<EmployeeServices />} />}
			{active && (
				<Route
					path="/app/notifications"
					element={<EmployeeServices notificationsOnly />}
				/>
			)}
			{active && (
				<Route
					path="/app/settings"
					element={
						<div className="overview">
							<Panel
								back={() => navigate("/app/dashboard")}
								exit={(message) => {
									setNotice(message);
									dispatch(api.util.resetApiState());
								}}
							/>
						</div>
					}
				/>
			)}
			{active &&
				(["reports", "documents"] as const).map((mode) => (
					<Route
						key={mode}
						path={`/app/${mode}`}
						element={
							<div className="overview">
								<PageHeading
									title={mode === "reports" ? "Reports" : "Documents"}
								/>
								<Overview key={mode} mode={mode} refreshing={isFetching} />
							</div>
						}
					/>
				))}
			{active &&
				["employees", "attendance", "leave", "payroll", "workforce"].map(
					(page, i) => (
						<Route
							key={page}
							path={`/app/${page}`}
							element={
								<Suspense fallback={<Skeleton label="Loading workforce…" layout="table" />}>
									<Workforce tab={i % 4} />
								</Suspense>
							}
						/>
					),
				)}
			{active && (
				<Route
					path="/app/dashboard"
					element={
						<Dashboard
							summary={data}
							refreshing={isFetching}
							refresh={refetch}
						/>
					}
				/>
			)}
			<Route
				path={active ? "/app/profile" : "/auth/login"}
				element={
					active && settings ? (
						<Panel
							back={() => {
								setSettings(false);
								void refetch();
							}}
							exit={(message) => {
								setSettings(false);
								setNotice(message);
								dispatch(api.util.resetApiState());
							}}
						/>
					) : active && changing ? (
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
							<Link
								className="back"
								to="/app/dashboard"
								onClick={() => setChanging(false)}
							>
								← Dashboard
							</Link>
							<PageHeading title="Profile" />
							<p>Signed in to {data.company}</p>
							<button
								type="button"
								disabled={state.isLoading}
								className="primary"
								onClick={() => setChanging(true)}
							>
								Change password
							</button>
							<button type="button" onClick={() => setSettings(true)}>
								Account and administration
							</button>
							{state.isError && (
								<small role="alert">Sign-out failed. Try again.</small>
							)}
							<button
								type="button"
								className="sign-out"
								disabled={state.isLoading}
								onClick={async () => {
									if ("data" in (await logout()))
										dispatch(api.util.resetApiState());
								}}
							>
								Sign out of all sessions
							</button>
						</section>
					) : recover ? (
						<Recovery
							back={(message) => {
								setNotice(message);
								setRecover(false);
							}}
						/>
					) : (
						<section>
							{notice && <p role="status">{notice}</p>}
							<Login
								done={() => {
									setSettings(false);
									setChanging(false);
									setNotice("");
									void refetch();
								}}
							/>
							<button type="button" onClick={() => setRecover(true)}>
								Forgot password?
							</button>
						</section>
					)
				}
			/>
			<Route path="*" element={<Navigate replace to={path} />} />
		</Routes>
	);
	return active ? <Portal summary={data}>{routes}</Portal> : routes;
}

import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { Monitor, Moon, Sun } from "lucide-react";

const storageKey = "workora.theme";
function normalize(value: string | null) {
	return value === "dark" || value === "light" ? value : "system";
}
function initial() {
	try { return normalize(localStorage.getItem(storageKey)); }
	catch { return "system"; }
}

type Preference = "system" | "light" | "dark";
const ThemeContext = createContext<{
	preference: Preference;
	choose: (value: string) => void;
}>({ preference: "system", choose: () => {} });

export function ThemeProvider({ children }: { children: ReactNode }) {
	const [preference, set] = useState<Preference>(initial);
	useEffect(() => {
		function sync(event: StorageEvent) {
			if (event.key === storageKey || event.key === null) set(normalize(event.newValue));
		}
		window.addEventListener("storage", sync);
		return () => window.removeEventListener("storage", sync);
	}, []);
	function choose(value: string) {
		const mode = normalize(value);
		set(mode);
		try { localStorage.setItem(storageKey, mode); }
		catch { /* Storage is optional in private browsing. */ }
	}
	return <ThemeContext.Provider value={{ preference, choose }}>
		<div className="workora" data-appearance={preference}>{children}</div>
	</ThemeContext.Provider>;
}

export function useTheme() {
	return useContext(ThemeContext);
}

export function ThemePicker() {
	const { preference, choose } = useTheme();
	const Icon = preference === "system" ? Monitor : preference === "dark" ? Moon : Sun;
	return <label className="appearance-picker">
		<Icon size={17} aria-hidden="true" />
		<select aria-label="Color theme" value={preference} onChange={(e) => choose(e.target.value)}>
			<option value="system">System</option>
			<option value="light">Light</option>
			<option value="dark">Dark</option>
		</select>
	</label>;
}

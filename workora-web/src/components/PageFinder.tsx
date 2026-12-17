import { useEffect, useRef, useState } from "react";
import { ArrowRight, Search, X, type LucideIcon } from "lucide-react";
import { Link, useNavigate } from "react-router-dom";

type Page = { id: string; label: string; section: string; Icon: LucideIcon };

export function PageFinder({ pages }: { pages: Page[] }) {
	const dialog = useRef<HTMLDialogElement>(null);
	const input = useRef<HTMLInputElement>(null);
	const [query, setQuery] = useState("");
	const navigate = useNavigate();
	const matches = pages.filter((item) =>
		[item.section,item.label,item.id].join(" ").toLowerCase().includes(query.trim().toLowerCase()),
	);
	function move(direction: number) {
		const results = Array.from(dialog.current?.querySelectorAll("a") ?? []);
		if (!results.length) return;
		const index = document.activeElement instanceof HTMLAnchorElement ? results.indexOf(document.activeElement) : -1;
		const next = index < 0 ? (direction > 0 ? 0 : results.length - 1) : index + direction;
		if (results[next]) results[next].focus();
		else input.current?.focus();
	}
	function show() {
		dialog.current?.showModal();
		input.current?.focus();
	}
	useEffect(() => {
		function shortcut(event: KeyboardEvent) {
			if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== "k" || event.altKey || event.shiftKey) return;
			if (document.querySelector("dialog[open]")) return;
			event.preventDefault();
			dialog.current?.showModal();
			input.current?.focus();
		}
		window.addEventListener("keydown", shortcut);
		return () => window.removeEventListener("keydown", shortcut);
	}, []);
	return <>
		<button type="button" className="find-page" aria-label="Find a page" aria-keyshortcuts="Control+k Meta+k" onClick={show}>
			<Search aria-hidden="true" size={17} /><span>Find a page</span><kbd>Ctrl K</kbd>
		</button>
		<dialog className="page-finder" aria-label="Find a page" ref={dialog} onClose={() => setQuery("")}>
			<div className="finder-bar">
				<Search size={20} aria-hidden="true" />
				<input ref={input} type="search" aria-label="Search pages" placeholder="Search pages" value={query}
					onChange={(e) => setQuery(e.target.value)}
					onKeyDown={(e) => {
						if (e.nativeEvent.isComposing) return;
						if (e.key === "ArrowDown" || e.key === "ArrowUp") {
							e.preventDefault();
							move(e.key === "ArrowDown" ? 1 : -1);
							return;
						}
						if (e.key === "Escape") {
							e.preventDefault();
							dialog.current?.close();
							return;
						}
						if (e.key === "Enter" && matches[0] && !e.nativeEvent.isComposing) {
							e.preventDefault();
							dialog.current?.close();
							navigate(`/app/${matches[0].id}`);
						}
					}} />
				<button type="button" aria-label="Close page finder" onClick={() => dialog.current?.close()}><X size={18}/></button>
			</div>
			<p role="status">{matches.length ? "Use ↑ ↓ to browse and Enter to open." : "No pages found. Try another name."}</p>
			{matches.map(({id,label,section,Icon}) => <Link key={id}
				onKeyDown={event => {
					if (event.key === "ArrowDown" || event.key === "ArrowUp") {
						event.preventDefault();
						move(event.key === "ArrowDown" ? 1 : -1);
					}
				}} to={`/app/${id}`} onClick={() => dialog.current?.close()}>
				<Icon size={18} aria-hidden="true" />{label}<span>{section}</span><ArrowRight size={16} aria-hidden="true" />
			</Link>)}
		</dialog>
	</>;
}

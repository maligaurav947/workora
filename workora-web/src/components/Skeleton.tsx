type Layout = "form" | "dashboard" | "reports" | "documents" | "list" | "profile" | "table" | "workspace";

function Lines() {
	return <div className="sk-lines"><i /><i /></div>;
}

function Rows() {
	return (
		<div className="sk-card">
			<i className="sk-heading" />
			{["a","b","c","d"].map(key => (
				<div key={key} className="sk-row">
					<i className="sk-avatar" /><Lines /><i className="sk-badge" />
				</div>
			))}
		</div>
	);
}

function Fields() {
	return (
		<div className="sk-card">
			<Lines />
			<i className="sk-field" /><i className="sk-field" /><i className="sk-field" />
			<i className="sk-submit" />
		</div>
	);
}

export function Skeleton({ label, layout = "table" }: { label: string; layout?: Layout }) {
	const dashboard = layout === "dashboard" || layout === "reports";
	return (
		<div className={`sk sk-${layout}`} role="status">
			<span className="sk-label">{label}</span>
			<div className="sk-body" aria-hidden="true" aria-busy="true">
				{layout === "workspace" && <div className="sk-row"><i className="sk-mark" /><Lines /></div>}
				{dashboard && (
					<div className="sk-metrics">
						{["one","two","three","four"].map(key => <div key={key} className="sk-card"><Lines /></div>)}
					</div>
				)}
				{layout === "form" || layout === "profile" ? <Fields /> : <Rows />}
				{dashboard && <div className="sk-card"><Lines /><i className="sk-chart" /></div>}
			</div>
		</div>
	);
}

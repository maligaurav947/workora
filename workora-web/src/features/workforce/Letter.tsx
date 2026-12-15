import { useRef, useState } from "react";
import { createPortal } from "react-dom";
import { Action, request } from "../administration/Controls";

type Evidence = {
	company: string;
	name: string;
	code: string;
	active: boolean;
	joined: string;
	issued: string;
	designation?: string;
	department?: string;
};
export function Letter({ employeeId }: { employeeId: string }) {
	const modal = useRef<HTMLDialogElement>(null);
	const [evidence, set] = useState<Evidence>();
	return (
		<>
			<Action
				label="Preview employment letter"
				save={async () => {
					const data = await request<Evidence>(
						`workforce/letters/${employeeId}`,
					);
					if (modal.current) {
						set(data);
						modal.current.showModal();
					}
				}}
			/>
			{createPortal(
				<dialog
					className="letter"
					aria-label="Employment letter draft"
					ref={modal}
					onClose={() => set(undefined)}
				>
					{evidence && (
						<>
							<h2>{evidence.company}</h2>
							<p>
								{evidence.issued} · {evidence.code}
							</p>
							<h3>
								{evidence.active
									? "Employment confirmation"
									: "Employment history"}{" "}
								· Draft
							</h3>
							<p>To whom it may concern,</p>
							<p>
								{evidence.name} joined {evidence.company} on {evidence.joined}.
								Their {evidence.active ? "current" : "last recorded"} position
								is {evidence.designation || "unspecified"}
								{evidence.department && ` in ${evidence.department}`}.
							</p>
							<p>
								For HR review only. This unsigned draft does not certify
								compensation or clearance.
							</p>
							<button type="button" onClick={() => window.print()}>
								Print / Save PDF
							</button>
							<button type="button" onClick={() => modal.current?.close()}>
								Close
							</button>
						</>
					)}
				</dialog>,
				document.body,
			)}
		</>
	);
}

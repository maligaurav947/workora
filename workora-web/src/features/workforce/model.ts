export type Named = { id: string; name: string };
export type Employee = Named & {
	code: string;
	joined: string;
	active: boolean;
	details?: {
		departmentId: string;
		designationId: string;
		managerId: string;
		version: string;
	};
};
export type PendingReview = {
	employeeId: string;
	kind: "Correction" | "Overtime" | "Leave";
	count: number;
	oldest: string;
};
export type State = {
	reviewQueue?: PendingReview[] | null;
	payrollBlockedByRequests?: boolean;
	rights: string[];
	sharedBirthday?: number | null;
	uploads?: boolean;
	docs: { id: string; title: string; registeredUtc: string }[];
	reconciliation?:
		| {
				currency: string;
				status: string;
				count: number;
				gross: number;
				deductions: number;
				net: number;
				balanced: boolean;
		  }[]
		| null;
	report:
		| {
				name: string;
				currency: string;
				status: string;
				gross: number;
				deductions: number;
				net: number;
		  }[]
		| null;
	device: boolean;
	geofence: boolean;
	vault: boolean;
	own: boolean;
	employeeId: string | null;
	employees: Employee[];
	org: (Named & { kind: string })[] | null;
	history: {
		effectiveUtc: string;
		name: string;
		department?: string;
		designation?: string;
		manager?: string;
		active: boolean;
	}[];
	shifts: {
		id: string;
		day: string;
		startUtc: string;
		endUtc: string;
		remote: boolean;
		events: { source: string; kind: string; atUtc: string }[];
		hours: {
			minutes: number;
			late: number;
			early: number;
			extra: number;
			open: boolean;
			last: string | null;
		};
	}[];
	calendar: { day: string; name: string }[];
	holidays: (Named & { day: string; paid: boolean })[];
	types: (Named & {
		paid: boolean;
		partialAllowed?: boolean;
		balance: number;
	})[];
	requests: {
		id: string;
		day: string;
		kind: string;
		status: string;
		typeId?: string;
		minutes: number;
		canReview: boolean;
	}[];
	salary?: {
		basic: number;
		allowance: number;
		currency: string;
		month: string;
	};
	slip?: {
		id: string;
		status: string;
		gross: number;
		deductions: number;
		net: number;
		currency: string;
		snapshot: string;
		next?: string;
		canVoid: boolean;
	};
};
export type Send = (
	action: string,
	body: Record<string, unknown>,
) => Promise<void>;
export type Props = { data: State; send: Send; month: string };
export function dateTime(value: string) {
	return new Date(value).toLocaleString(undefined, {
		dateStyle: "medium",
		timeStyle: "short",
	});
}
export function timestamp(value: FormDataEntryValue | null) {
	const d = new Date(String(value));
	const offset = -d.getTimezoneOffset();
	const digits = (n: number) => String(Math.abs(n)).padStart(2, "0");
	return (
		String(value) +
		":00" +
		(offset < 0 ? "-" : "+") +
		digits(Math.trunc(offset / 60)) +
		":" +
		digits(offset % 60)
	);
}

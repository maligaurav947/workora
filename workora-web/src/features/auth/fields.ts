import { Building2, Mail, LockKeyhole } from "lucide-react";
export const fields = [
	["workspace", "Workspace ID", "your-company", Building2, "organization"],
	["email", "Work email", "you@company.com", Mail, "username"],
	[
		"password",
		"Password",
		"Enter your password",
		LockKeyhole,
		"current-password",
	],
] as const;

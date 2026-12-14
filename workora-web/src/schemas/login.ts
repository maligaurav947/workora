import { z } from "zod";
export const loginSchema = z.object({
	code: z.string().optional(),
	workspace: z.string().trim().min(1, "Enter your workspace ID").max(100),
	email: z.email("Enter a valid work email").max(254),
	password: z.string().min(1, "Enter your password").max(256),
});

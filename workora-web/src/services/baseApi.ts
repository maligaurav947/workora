import { createApi, fetchBaseQuery } from "@reduxjs/toolkit/query/react";
export type Summary = {
	rights?: string[];
	theme?: string | null;
	setupRequired?: boolean;
	company: string;
	workspace: string;
	signedInAt: string | null;
	expiresAt: string | null;
	announcements: { title: string; content: string; publishAt: string }[];
};
export const api = createApi({
	baseQuery: fetchBaseQuery({
		timeout: 60000,
		baseUrl: "/api/v1/",
		headers: { "X-Workora": "web" },
	}),
	endpoints: (builder) => ({
		summary: builder.query<Summary, void>({
			query: () => "dashboard/summary",
			keepUnusedDataFor: 0,
		}),
		logout: builder.mutation<void, void>({
			query: () => ({ url: "auth/logout", method: "POST" }),
		}),
	}),
});

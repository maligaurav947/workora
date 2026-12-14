import { createApi, fetchBaseQuery } from "@reduxjs/toolkit/query/react";
export const api = createApi({
	baseQuery: fetchBaseQuery({
		baseUrl: "/api/v1/",
		headers: { "X-Workora": "web" },
	}),
	endpoints: (builder) => ({
		me: builder.query<{ company: string }, void>({
			query: () => "auth/me",
			keepUnusedDataFor: 0,
		}),
		logout: builder.mutation<void, void>({
			query: () => ({ url: "auth/logout", method: "POST" }),
		}),
	}),
});

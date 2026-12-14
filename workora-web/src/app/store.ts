import { configureStore } from "@reduxjs/toolkit";
import { api } from "../services/baseApi";
export const store = configureStore({
	reducer: { [api.reducerPath]: api.reducer },
	middleware: (get) => get().concat(api.middleware),
});

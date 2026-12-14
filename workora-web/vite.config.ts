import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

export default defineConfig(({ mode }) => {
	const preview = mode === "pages";
	return {
		base: preview ? "/workora/" : "/",
		build: { outDir: preview ? "dist-pages" : "dist" },
		plugins: [
			tailwindcss(),
			preview && {
				name: "public-preview",
				transformIndexHtml: {
					order: "pre",
					handler(html) {
						if (!html.includes("/src/main.tsx"))
							throw new Error("Unexpected application entry");
						return html
							.replace("/src/main.tsx", "/src/preview.tsx")
							.replace(
								"<head>",
								`<head><meta name="robots" content="noindex"><meta http-equiv="Content-Security-Policy" content="default-src 'self'; connect-src 'none'; form-action 'none'; base-uri 'none'; object-src 'none'">`,
							);
					},
				},
			},
		],
	};
});

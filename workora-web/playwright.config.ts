import { defineConfig } from "@playwright/test";
const preview = process.env.WORKORA_PORTAL_PREVIEW === "1";
const localUrl = "http://127.0.0.1:4173";
export default defineConfig({
	testDir: "tests",
	workers: 1,
	webServer: preview ? {
		command: "node_modules/.bin/vite preview --host 127.0.0.1 --port 4173 --strictPort",
		url: localUrl,
		reuseExistingServer: false,
	} : undefined,
	use: {
		baseURL: preview ? localUrl : `https://localhost:${Number(process.env.TEST_PORT ?? 7241)}`,
		ignoreHTTPSErrors: true,
		launchOptions: { executablePath: process.env.CHROMIUM_PATH },
	},
	projects: [
		{ name: "desktop", use: { viewport: { width: 1440, height: 900 } } },
		{
			name: "mobile",
			use: { viewport: { width: 360, height: 740 }, colorScheme: "dark" },
		},
	],
});

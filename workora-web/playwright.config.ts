import { defineConfig } from "@playwright/test";
export default defineConfig({
	testDir: "tests",
	workers: 1,
	use: {
		baseURL: `https://localhost:${Number(process.env.TEST_PORT ?? 7241)}`,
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

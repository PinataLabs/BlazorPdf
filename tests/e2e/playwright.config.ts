import { defineConfig, devices } from "@playwright/test";

const port = 5199;

export default defineConfig({
  testDir: "./tests",
  timeout: 60_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  workers: 1,
  reporter: [["list"]],
  use: {
    baseURL: `http://localhost:${port}`,
    trace: "retain-on-failure",
    acceptDownloads: true,
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"], viewport: { width: 1360, height: 900 } } }],
  webServer: {
    command: `dotnet run --project ../../samples/BlazorPdf.Demo --no-launch-profile --urls http://localhost:${port}`,
    env: { ASPNETCORE_ENVIRONMENT: "Development" },
    url: `http://localhost:${port}`,
    reuseExistingServer: !process.env["CI"],
    timeout: 180_000,
  },
});

import { defineConfig } from '@playwright/test';
import { browser } from './playwright.browser';

export default defineConfig({
  testDir: 'e2e',
  forbidOnly: !!process.env['CI'],
  use: {
    baseURL: 'http://localhost:4200',
    trace: 'retain-on-failure',
    ...browser,
  },
  webServer: [
    {
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: true,
      timeout: 120_000,
    },
    {
      command: 'dotnet run --project ../api/src/Volumetra.Api --launch-profile http',
      url: 'http://localhost:5080/health/ready',
      env: { Imports__PerDay: '1000' },
      reuseExistingServer: true,
      timeout: 120_000,
    },
  ],
});

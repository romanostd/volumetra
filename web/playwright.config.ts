import { defineConfig } from '@playwright/test';

const WEBGL_WITHOUT_GPU = ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'];

export default defineConfig({
  testDir: 'e2e',
  forbidOnly: !!process.env['CI'],
  use: {
    baseURL: 'http://localhost:4200',
    trace: 'retain-on-failure',
    launchOptions: {
      executablePath: process.env['CHROME_PATH'],
      args: WEBGL_WITHOUT_GPU,
    },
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

import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: 'e2e',
  forbidOnly: !!process.env['CI'],
  use: {
    baseURL: 'http://localhost:4200',
    trace: 'retain-on-failure',
    launchOptions: {
      executablePath: process.env['CHROME_PATH'],
      // Sem GPU, o WebGL roda por software.
      args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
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
      // Precisa do Postgres do compose.yaml.
      command: 'dotnet run --project ../api/src/Volumetra.Api --launch-profile http',
      url: 'http://localhost:5080/health/ready',
      env: { Imports__PerDay: '1000' },
      reuseExistingServer: true,
      timeout: 120_000,
    },
  ],
});

import { defineConfig } from '@playwright/test';
import { browser } from './playwright.browser';

export default defineConfig({
  testDir: 'e2e-live',
  forbidOnly: !!process.env['CI'],
  retries: 1,
  timeout: 180_000,
  use: {
    baseURL: process.env['SITE_URL'],
    locale: 'pt-BR',
    trace: 'retain-on-failure',
    ...browser,
  },
});

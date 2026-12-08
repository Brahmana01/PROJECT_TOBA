import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: 'tests',
  outputDir: process.env.TOBA_RUN_DIR ? process.env.TOBA_RUN_DIR + '/attachments' : 'test-results',
  timeout: 60_000,
  expect: { timeout: 10_000 },
  workers: 1,
  reporter: [['list'], ['html', { open: 'never', outputFolder: process.env.TOBA_RUN_DIR ? process.env.TOBA_RUN_DIR + '/html' : 'playwright-report' }], ['junit', { outputFile: process.env.TOBA_RUN_DIR ? process.env.TOBA_RUN_DIR + '/dashboard.xml' : 'evidence/dashboard.xml' }]],
  use: {
    launchOptions: { slowMo: 700 },
    headless: false,
    reducedMotion: 'reduce',
    baseURL: process.env.TOBA_ADMIN_URL || 'http://localhost:5173',
    browserName: 'chromium',
    locale: 'en-US',
    viewport: { width: 1440, height: 1000 },
  },
});

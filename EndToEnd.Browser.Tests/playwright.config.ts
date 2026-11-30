import { defineConfig, devices } from '@playwright/test'
import { defineBddConfig } from 'playwright-bdd'

const testDir = defineBddConfig({
  features: 'features/*.feature',
  steps: ['fixtures.ts', 'steps/*.ts'],
})

export default defineConfig({
  testDir,
  use: {
    baseURL: process.env.UI_URL ?? 'http://localhost:5100',
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
})

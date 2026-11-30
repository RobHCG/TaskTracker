import type { Page } from '@playwright/test'

export class TaskTrackerPage {
  private readonly page: Page

  constructor(page: Page) {
    this.page = page
  }

  async open() {
    await this.page.goto('/')
  }
}

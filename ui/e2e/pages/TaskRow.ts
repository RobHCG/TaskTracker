import type { Locator } from '@playwright/test'

export class TaskRow {
  readonly checkbox: Locator

  constructor(root: Locator) {
    this.checkbox = root.getByTestId('task-complete-checkbox')
  }

  async complete() {
    await this.checkbox.click()
  }
}

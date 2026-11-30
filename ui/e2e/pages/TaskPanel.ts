import type { Locator, Page } from '@playwright/test'
import { TaskRow } from './TaskRow'

export class TaskPanel {
  readonly titleInput: Locator
  readonly addButton: Locator
  readonly rows: Locator
  private readonly page: Page

  constructor(page: Page) {
    this.page = page
    this.titleInput = page.getByTestId('task-title-input')
    this.addButton = page.getByTestId('task-add-button')
    this.rows = page.getByTestId('task-item')
  }

  async add(title: string) {
    await this.titleInput.fill(title)
    await this.addButton.click()
  }

  row(title: string): TaskRow {
    return new TaskRow(this.rows.filter({ hasText: title }))
  }

  checkboxNamed(title: string): Locator {
    return this.page.getByRole('checkbox', { name: title })
  }
}

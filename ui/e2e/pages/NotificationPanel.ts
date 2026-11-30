import type { Locator, Page } from '@playwright/test'

export class NotificationPanel {
  readonly items: Locator

  constructor(page: Page) {
    this.items = page.getByTestId('notification-item')
  }

  itemsFor(title: string): Locator {
    return this.items.filter({ hasText: title })
  }
}

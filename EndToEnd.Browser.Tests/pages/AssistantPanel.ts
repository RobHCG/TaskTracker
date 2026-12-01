import type { Locator, Page } from '@playwright/test'

export class AssistantPanel {
  readonly input: Locator
  readonly sendButton: Locator

  constructor(page: Page) {
    this.input = page.getByTestId('assistant-input')
    this.sendButton = page.getByTestId('assistant-send-button')
  }

  async send(message: string) {
    await this.input.fill(message)
    await this.sendButton.click()
  }
}

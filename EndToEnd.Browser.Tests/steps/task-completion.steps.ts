import { expect } from '@playwright/test'
import { Given, Then, When } from '../fixtures'

Given('I have an open task', async ({ taskTrackerPage, taskPanel, taskTitle }) => {
  await taskTrackerPage.open()
  await taskPanel.add(taskTitle)
  await expect(taskPanel.row(taskTitle).checkbox).not.toBeChecked()
})

When('I complete the task', async ({ taskPanel, taskTitle }) => {
  const row = taskPanel.row(taskTitle)
  await row.complete()
  await expect(row.checkbox).toBeChecked()
})

Then('a notification for the task appears', async ({ notificationPanel, taskTitle }) => {
  await expect(notificationPanel.itemsFor(taskTitle)).toHaveCount(1, { timeout: 10_000 })
})

Then("the task's checkbox is labelled with its title", async ({ taskPanel, taskTitle }) => {
  await expect(taskPanel.checkboxNamed(taskTitle)).toBeVisible()
})

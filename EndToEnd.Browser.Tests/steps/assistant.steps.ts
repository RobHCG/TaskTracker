import { expect } from '@playwright/test'
import { Then, When } from '../fixtures'

When('I ask the assistant to add a task', async ({ taskTrackerPage, assistantPanel, taskTitle }) => {
  await taskTrackerPage.open()
  await assistantPanel.send(`add ${taskTitle}`)
})

Then('the task appears in the task list', async ({ taskPanel, taskTitle }) => {
  await expect(taskPanel.row(taskTitle).checkbox).toBeVisible()
})

import { createBdd, test as base } from 'playwright-bdd'
import { AssistantPanel } from './pages/AssistantPanel'
import { NotificationPanel } from './pages/NotificationPanel'
import { TaskPanel } from './pages/TaskPanel'
import { TaskTrackerPage } from './pages/TaskTrackerPage'

type Fixtures = {
  taskTrackerPage: TaskTrackerPage
  taskPanel: TaskPanel
  notificationPanel: NotificationPanel
  assistantPanel: AssistantPanel
  taskTitle: string
}

export const test = base.extend<Fixtures>({
  taskTrackerPage: async ({ page }, use) => {
    await use(new TaskTrackerPage(page))
  },
  taskPanel: async ({ page }, use) => {
    await use(new TaskPanel(page))
  },
  notificationPanel: async ({ page }, use) => {
    await use(new NotificationPanel(page))
  },
  assistantPanel: async ({ page }, use) => {
    await use(new AssistantPanel(page))
  },
  taskTitle: async ({}, use) => {
    await use(`UI test ${crypto.randomUUID()}`)
  },
})

export const { Given, When, Then } = createBdd(test)

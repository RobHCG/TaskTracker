export type Task = {
  id: number
  title: string
  description: string | null
  isComplete: boolean
  createdAt: string
}

export type TaskNotification = {
  eventId: string
  taskId: number
  taskTitle: string
  completedAt: string
  notifiedAt: string
}

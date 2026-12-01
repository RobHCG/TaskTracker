export type Task = {
  id: number
  title: string
  description: string | null
  isComplete: boolean
  createdAt: string
}

export type CreateTaskRequest = {
  title: string
  description: string | null
}

export type UpdateTaskRequest = {
  title: string
  description: string | null
  isComplete: boolean
}

export type TaskNotification = {
  eventId: string
  taskId: number
  taskTitle: string
  completedAt: string
  notifiedAt: string
}

export type ChatReply = {
  conversationId: string
  reply: string
}

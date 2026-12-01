import type { ChatReply, CreateTaskRequest, Task, TaskNotification, UpdateTaskRequest } from './types'

const SERVER_UNREACHABLE = "Couldn't reach the server. Check it's running and try again."

async function send(url: string, init?: RequestInit): Promise<Response> {
  try {
    return await fetch(url, init)
  } catch {
    throw new Error(SERVER_UNREACHABLE)
  }
}

async function failure(response: Response): Promise<Error> {
  if ([502, 503, 504].includes(response.status)) {
    return new Error(SERVER_UNREACHABLE)
  }
  if (response.status === 400) {
    const problem = await response.json().catch(() => null)
    const errors: Record<string, string[]> = problem?.errors ?? {}
    const messages = Object.values(errors).flat()
    if (messages.length > 0) {
      return new Error(messages.join(' '))
    }
  }
  return new Error(`Something went wrong (error ${response.status}). Please try again.`)
}

export async function getTasks(): Promise<Task[]> {
  const response = await send('/api/tasks')
  if (!response.ok) {
    throw await failure(response)
  }
  return response.json()
}

export async function createTask(request: CreateTaskRequest): Promise<Task> {
  const response = await send('/api/tasks', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })
  if (!response.ok) {
    throw await failure(response)
  }
  return response.json()
}

export async function updateTask(id: number, request: UpdateTaskRequest): Promise<Task | null> {
  const response = await send(`/api/tasks/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })
  if (response.status === 404) {
    return null
  }
  if (!response.ok) {
    throw await failure(response)
  }
  return response.json()
}

export async function deleteTask(id: number): Promise<void> {
  const response = await send(`/api/tasks/${id}`, { method: 'DELETE' })
  if (!response.ok && response.status !== 404) {
    throw await failure(response)
  }
}

export async function getNotifications(): Promise<TaskNotification[]> {
  const response = await send('/api/notifications')
  if (!response.ok) {
    throw await failure(response)
  }
  return response.json()
}

export async function sendChatMessage(message: string, conversationId: string | null): Promise<ChatReply | null> {
  const response = await send('/api/assistant/chat', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ message, conversationId }),
  })
  if (response.status === 404) {
    return null
  }
  if (!response.ok) {
    throw await failure(response)
  }
  return response.json()
}

import type { CreateTaskRequest, Task, UpdateTaskRequest } from './types'

export async function getTasks(): Promise<Task[]> {
  const response = await fetch('/api/tasks')
  if (!response.ok) {
    throw new Error(`GET /api/tasks failed with ${response.status}`)
  }
  return response.json()
}

export async function createTask(request: CreateTaskRequest): Promise<Task> {
  const response = await fetch('/api/tasks', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })
  if (!response.ok) {
    throw new Error(`POST /api/tasks failed with ${response.status}`)
  }
  return response.json()
}

export async function updateTask(id: number, request: UpdateTaskRequest): Promise<Task> {
  const response = await fetch(`/api/tasks/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })
  if (!response.ok) {
    throw new Error(`PUT /api/tasks/${id} failed with ${response.status}`)
  }
  return response.json()
}

export async function deleteTask(id: number): Promise<void> {
  const response = await fetch(`/api/tasks/${id}`, { method: 'DELETE' })
  if (!response.ok && response.status !== 404) {
    throw new Error(`DELETE /api/tasks/${id} failed with ${response.status}`)
  }
}

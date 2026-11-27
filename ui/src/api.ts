import type { Task } from './types'

export async function getTasks(): Promise<Task[]> {
  const response = await fetch('/api/tasks')
  if (!response.ok) {
    throw new Error(`GET /api/tasks failed with ${response.status}`)
  }
  return response.json()
}

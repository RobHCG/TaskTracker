import { useEffect, useState } from 'react'
import { getTasks } from './api'
import type { Task } from './types'

function TaskList() {
  const [tasks, setTasks] = useState<Task[]>([])
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    getTasks()
      .then((loaded) => setTasks(loaded))
      .catch((err: Error) => setError(err.message))
  }, [])

  if (error) {
    return <p data-testid="task-list-error">Could not load tasks: {error}</p>
  }

  return (
    <ul data-testid="task-list">
      {tasks.map((task) => (
        <li key={task.id} data-testid="task-item" data-task-id={task.id}>
          <span data-testid="task-title">{task.title}</span>
        </li>
      ))}
    </ul>
  )
}

export default TaskList

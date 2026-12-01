import { useEffect, useState, type FormEvent } from 'react'
import { createTask, deleteTask, getTasks, updateTask } from './api'
import type { Task } from './types'

function TaskList({ version }: { version: number }) {
  const [tasks, setTasks] = useState<Task[]>([])
  const [error, setError] = useState<string | null>(null)
  const [newTitle, setNewTitle] = useState('')
  const [actionError, setActionError] = useState<string | null>(null)

  useEffect(() => {
    getTasks()
      .then((loaded) => {
        setTasks(loaded)
        setError(null)
      })
      .catch((err: Error) => setError(err.message))
  }, [version])

  async function handleAdd(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (newTitle.trim() === '') {
      setActionError('Type a task before adding it.')
      return
    }
    try {
      const created = await createTask({ title: newTitle, description: null })
      setTasks((current) => [...current, created])
      setNewTitle('')
      setActionError(null)
    } catch (err) {
      setActionError((err as Error).message)
    }
  }

  async function handleToggle(task: Task) {
    try {
      const updated = await updateTask(task.id, {
        title: task.title,
        description: task.description,
        isComplete: !task.isComplete,
      })
      if (updated === null) {
        setTasks((current) => current.filter((t) => t.id !== task.id))
        setActionError("That task had already been deleted, so it's been removed from your list.")
        return
      }
      setTasks((current) => current.map((t) => (t.id === updated.id ? updated : t)))
      setActionError(null)
    } catch (err) {
      setActionError((err as Error).message)
    }
  }

  async function handleDelete(id: number) {
    try {
      await deleteTask(id)
      setTasks((current) => current.filter((t) => t.id !== id))
      setActionError(null)
    } catch (err) {
      setActionError((err as Error).message)
    }
  }

  if (error) {
    return <p className="error" role="alert" data-testid="task-list-error">Could not load tasks. {error}</p>
  }

  return (
    <section className="panel">
      <h2>Tasks</h2>
      <form className="add-form" onSubmit={handleAdd} data-testid="task-add-form">
        <input
          data-testid="task-title-input"
          value={newTitle}
          onChange={(event) => setNewTitle(event.target.value)}
          placeholder="New task"
          maxLength={200}
        />
        <button type="submit" className="primary" data-testid="task-add-button">Add</button>
      </form>
      {actionError && (
        <p className="error" role="alert" data-testid="task-action-error">
          {actionError}
          <button
            className="dismiss"
            aria-label="Dismiss"
            data-testid="task-action-error-dismiss"
            onClick={() => setActionError(null)}
          >
            ×
          </button>
        </p>
      )}
      <ul data-testid="task-list">
        {tasks.map((task) => (
          <li
            key={task.id}
            className={task.isComplete ? 'task done' : 'task'}
            data-testid="task-item"
            data-task-id={task.id}
          >
            <label>
              <input
                type="checkbox"
                data-testid="task-complete-checkbox"
                checked={task.isComplete}
                onChange={() => handleToggle(task)}
              />
              <span className="task-title" data-testid="task-title">{task.title}</span>
            </label>
            <button className="task-delete" data-testid="task-delete-button" onClick={() => handleDelete(task.id)}>
              Delete
            </button>
          </li>
        ))}
      </ul>
    </section>
  )
}

export default TaskList

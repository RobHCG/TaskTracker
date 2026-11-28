import { useEffect, useState } from 'react'
import { getNotifications } from './api'
import type { TaskNotification } from './types'

function NotificationList() {
  const [notifications, setNotifications] = useState<TaskNotification[]>([])
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    function load() {
      getNotifications()
        .then((loaded) => {
          setNotifications(loaded)
          setError(null)
        })
        .catch((err: Error) => setError(err.message))
    }

    load()
    const timer = setInterval(load, 3000)
    return () => clearInterval(timer)
  }, [])

  return (
    <section data-testid="notification-panel">
      <h2>Notifications</h2>
      {error && <p data-testid="notification-error">Could not load notifications: {error}</p>}
      <ul data-testid="notification-list">
        {notifications.map((n) => (
          <li key={n.eventId} data-testid="notification-item" data-task-id={n.taskId}>
            <span data-testid="notification-title">{n.taskTitle}</span> completed at <time data-testid="notification-time" dateTime={n.completedAt}>{new Date(n.completedAt).toLocaleString()}</time>
          </li>
        ))}
      </ul>
    </section>
  )
}

export default NotificationList

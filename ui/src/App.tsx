import { useState } from 'react'
import AssistantPanel from './AssistantPanel'
import TaskList from './TaskList'
import NotificationList from './NotificationList'

function App() {
  const [taskListVersion, setTaskListVersion] = useState(0)

  return (
    <main>
      <h1 data-testid="app-title">TaskTracker</h1>
      <TaskList version={taskListVersion} />
      <NotificationList />
      <AssistantPanel onTasksMayHaveChanged={() => setTaskListVersion((current) => current + 1)} />
    </main>
  )
}

export default App

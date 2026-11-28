import TaskList from './TaskList'
import NotificationList from './NotificationList'

function App() {
  return (
    <main>
      <h1 data-testid="app-title">TaskTracker</h1>
      <TaskList />
      <NotificationList />
    </main>
  )
}

export default App

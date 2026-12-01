import { useEffect, useRef, useState, type FormEvent } from 'react'
import { sendChatMessage } from './api'

type Message = {
  from: 'user' | 'assistant'
  text: string
}

function AssistantPanel({ onTasksMayHaveChanged }: { onTasksMayHaveChanged: () => void }) {
  const [messages, setMessages] = useState<Message[]>([])
  const [conversationId, setConversationId] = useState<string | null>(null)
  const [draft, setDraft] = useState('')
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const list = useRef<HTMLUListElement>(null)

  useEffect(() => {
    list.current?.scrollTo({ top: list.current.scrollHeight })
  }, [messages])

  async function handleSend(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (draft.trim() === '') {
      setError('Type a message before sending it.')
      return
    }
    setSending(true)
    try {
      const reply = await sendChatMessage(draft, conversationId)
      if (reply === null) {
        setMessages([])
        setConversationId(null)
        setError('The assistant has lost this conversation. Please start again.')
        return
      }
      setMessages((current) => [
        ...current,
        { from: 'user', text: draft },
        { from: 'assistant', text: reply.reply },
      ])
      setConversationId(reply.conversationId)
      setDraft('')
      setError(null)
    } catch (err) {
      setError((err as Error).message)
    } finally {
      setSending(false)
      onTasksMayHaveChanged()
    }
  }

  return (
    <section className="panel" data-testid="assistant-panel">
      <h2>Assistant</h2>
      <ul className="chat-messages" ref={list} data-testid="assistant-messages">
        {messages.map((message, index) => (
          <li key={index} className={`chat-message ${message.from}`} data-testid="assistant-message" data-from={message.from}>
            {message.text}
          </li>
        ))}
      </ul>
      {error && <p className="error" role="alert" data-testid="assistant-error">{error}</p>}
      <form className="chat-form" onSubmit={handleSend} data-testid="assistant-form">
        <input
          data-testid="assistant-input"
          value={draft}
          onChange={(event) => setDraft(event.target.value)}
          placeholder="Ask the assistant"
          readOnly={sending}
        />
        <button type="submit" className="primary" data-testid="assistant-send-button" disabled={sending}>Send</button>
      </form>
    </section>
  )
}

export default AssistantPanel

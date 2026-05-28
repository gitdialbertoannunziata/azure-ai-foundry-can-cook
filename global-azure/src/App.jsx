import { useState } from 'react'
import ReactMarkdown from 'react-markdown'
import './App.css'

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000'

function App() {
  const [username, setUsername] = useState('')
  const [userId, setUserId] = useState(null)
  const [validationError, setValidationError] = useState('')
  const [loading, setLoading] = useState(false)
  const [conversationId, setConversationId] = useState(null)
  const [messages, setMessages] = useState([])
  const [currentMessage, setCurrentMessage] = useState('')
  const [chatLoading, setChatLoading] = useState(false)
  const [otpSent, setOtpSent] = useState(false)
  const [otpCode, setOtpCode] = useState('')
  const [done, setDone] = useState(false)
  const [chatError, setChatError] = useState('')
  const [writeBlocked, setWriteBlocked] = useState(false)

  // Step 1: Validate user and request OTP
  const handleValidateUser = async () => {
    if (!username.trim()) {
      setValidationError('Inserisci la tua email')
      return
    }

    setLoading(true)
    setValidationError('')

    try {
      const response = await fetch(`${API_BASE_URL}/api/users/validate`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ email: username }),
      })

      if (response.ok) {
        setOtpSent(true)
        setValidationError('')
      } else if (response.status === 403) {
        setValidationError('Utente non trovato. Controlla la tua email.')
      } else if (response.status === 429) {
        setValidationError('Hai gia fatto troppi login non puoi piu utilizzare questo tool')
      } else if (response.status === 400) {
        const data = await response.json()
        setValidationError(data.error || 'Validazione fallita. Riprova.')
      } else {
        setValidationError('Validazione fallita. Riprova.')
      }
    } catch (error) {
      setValidationError('Errore durante la validazione: ' + error.message)
    } finally {
      setLoading(false)
    }
  }

  // Step 1b: Verify OTP code
  const handleVerifyOtp = async () => {
    if (!otpCode.trim()) {
      setValidationError('Inserisci il codice OTP')
      return
    }

    setLoading(true)
    setValidationError('')

    try {
      const response = await fetch(`${API_BASE_URL}/api/otp/verify`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ email: username, code: otpCode }),
      })

      if (response.ok) {
        const data = await response.json()
        setUserId(data.userId)
        setConversationId(data.conversationId)
        setMessages([])
        setOtpSent(false)
        setOtpCode('')
      } else if (response.status === 400) {
        const data = await response.json()
        setValidationError(data.error || 'Codice OTP non valido')
      } else {
        setValidationError('Verifica fallita. Riprova.')
      }
    } catch (error) {
      setValidationError('Errore durante la verifica OTP: ' + error.message)
    } finally {
      setLoading(false)
    }
  }

  // Step 2: Start conversation with Foundry
  const handleStartConversation = async () => {
    setChatLoading(true)
    setChatError('')

    try {
      const response = await fetch(`${API_BASE_URL}/api/foundry/start`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ email: username, userId: userId }),
      })

      if (response.ok) {
        const data = await response.json()
        setConversationId(data.conversationId)
        setWriteBlocked(false)
        setChatError('')
        // Add initial bot message
        setMessages([{ role: 'assistant', text: data.message }])
      } else if (response.status === 400) {
        setWriteBlocked(true)
        setChatError('Utente non iscritto o conversazione già effettuata')
      } else if (response.status === 401) {
        setWriteBlocked(true)
        setChatError('Non autorizzato')
      } else {
        setWriteBlocked(true)
        setChatError('Errore durante l\'avvio della conversazione')
      }
    } catch (error) {
      setWriteBlocked(true)
      setChatError('Errore durante l\'avvio della conversazione: ' + error.message)
    } finally {
      setChatLoading(false)
    }
  }

  // Step 3: Send message in conversation
  const handleSendMessage = async (e) => {
    e.preventDefault()

    if (!currentMessage.trim() || !conversationId) {
      return
    }

    const userMsg = currentMessage
    setCurrentMessage('')
    setChatLoading(true)

    // Add user message to chat
    setMessages(prev => [...prev, { role: 'user', text: userMsg }])

    try {
      const response = await fetch(`${API_BASE_URL}/api/foundry/message`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          message: userMsg,
          conversationId: conversationId,
        }),
      })

      if (response.ok) {
        const data = await response.json()
        // Add bot response to chat
        setMessages(prev => [...prev, { role: 'assistant', text: data.message }])

        if (data.done) {
          setDone(true)
        }
      
      } else {
        setMessages(prev => [...prev, { role: 'assistant', text: 'Error: Could not get response' }])
      }
    } catch (error) {
      setMessages(prev => [...prev, { role: 'assistant', text: 'Error: ' + error.message }])
    } finally {
      setChatLoading(false)
    }
  }

  return (
    <>
      <div className="app-container">

        {/* Step 1: Username Input */}
        {!userId ? (
          <div className="validation-section">
            <p>Ti aiutiamo a esplorare le sessioni di questa bella giornata di community!</p>
            <div>
              {!otpSent ? (
                <>
                  <h3>Esplora le sessioni</h3>
                  <div className="input-group">
                    <input
                      type="email"
                      placeholder="Inserisci la tua email"
                      value={username}
                      onChange={(e) => setUsername(e.target.value)}
                      onKeyDown={(e) => e.key === 'Enter' && handleValidateUser()}
                      disabled={loading}
                    />

                    <button onClick={handleValidateUser} disabled={loading}>
                      {loading ? 'Validando...' : 'Valida'}
                    </button>
                  </div>
                </>
              ) : (
                <>
                  <h2>Inserisci il codice OTP</h2>
                  <p className="otp-info">Abbiamo inviato un codice a {username}</p>
                  <div className="input-group">
                    <input
                      type="text"
                      placeholder="Inserisci il codice OTP a 6 cifre"
                      value={otpCode}
                      onChange={(e) => setOtpCode(e.target.value)}
                      onKeyDown={(e) => e.key === 'Enter' && handleVerifyOtp()}
                      disabled={loading}
                      maxLength="6"
                    />

                    <button onClick={handleVerifyOtp} disabled={loading}>
                      {loading ? 'Verificando...' : 'Verifica'}
                    </button>
                  </div>
                  <button 
                    onClick={() => {
                      setOtpSent(false)
                      setOtpCode('')
                      setValidationError('')
                    }} 
                    className="back-btn"
                    disabled={loading}
                  >
                    Indietro
                  </button>
                </>
              )}
              {validationError && <div className="error">{validationError}</div>}
            </div>
          </div>
        ) : (
          <div className="chat-section">
            <div className="user-info">
              <p>Benvenuto! <strong>{username}</strong></p>
            </div>

            {/* Step 2 & 3: Chat Interface */}
            {!conversationId ? (
              <div className="start-chat">
                <p>Pronto per iniziare una conversazione?</p>
                <button onClick={handleStartConversation} disabled={chatLoading}>
                  {chatLoading ? 'Avviando...' : 'Avvia Conversazione'}
                </button>
                {chatError && <div className="error">{chatError}</div>}
              </div>
            ) : (
              <div className="chat-container">
                {chatError && <div className="error">{chatError}</div>}
                <div className="messages">
                  {messages.map((msg, idx) => (
                    <div key={idx} className={`message ${msg.role}`}>
                      <div className="message-content" dangerouslySetInnerHTML={{ __html: msg.text }}>
                      </div>
                    </div>
                  ))}
                  {chatLoading && <div className="message assistant"><div className="message-content">Scrivendo...</div></div>}
                </div>

                <form onSubmit={handleSendMessage} className="message-input-form">
                  <input
                    type="text"
                    placeholder="Scrivi il tuo messaggio..."
                    value={currentMessage}
                    onChange={(e) => setCurrentMessage(e.target.value)}
                    disabled={chatLoading || writeBlocked}
                  />
                  <button type="submit" disabled={chatLoading || !currentMessage.trim() || done || writeBlocked}>
                    Invia
                  </button>
                </form>
              </div>
            )}
          </div>
        )}
      </div>
      
    </>
  )
}

export default App

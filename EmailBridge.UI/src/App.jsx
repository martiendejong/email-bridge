import { useState, useEffect } from 'react'
import './App.css'

const API_BASE = window.location.origin;

function App() {
  const [activeTab, setActiveTab] = useState('register');
  const [message, setMessage] = useState(null);
  const [token, setToken] = useState(localStorage.getItem('token') || '');
  const [view, setView] = useState('auth'); // 'auth', 'reset-password', 'magic-login'

  // Auth states
  const [regEmail, setRegEmail] = useState('');
  const [regPassword, setRegPassword] = useState('');
  const [loginEmail, setLoginEmail] = useState('');
  const [loginPassword, setLoginPassword] = useState('');
  const [forgotPasswordEmail, setForgotPasswordEmail] = useState('');
  const [magicLinkEmail, setMagicLinkEmail] = useState('');
  const [showForgotPassword, setShowForgotPassword] = useState(false);
  const [showMagicLink, setShowMagicLink] = useState(false);

  // Password reset states
  const [resetToken, setResetToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');

  // Email settings states
  const [emailSettings, setEmailSettings] = useState(null);
  const [smtpServer, setSmtpServer] = useState('');
  const [smtpPort, setSmtpPort] = useState('587');
  const [smtpUsername, setSmtpUsername] = useState('');
  const [smtpPassword, setSmtpPassword] = useState('');
  const [imapServer, setImapServer] = useState('');
  const [imapPort, setImapPort] = useState('993');
  const [fromEmail, setFromEmail] = useState('');
  const [fromName, setFromName] = useState('');
  const [useSsl, setUseSsl] = useState(true);

  // API tokens states
  const [apiTokens, setApiTokens] = useState([]);
  const [newTokenName, setNewTokenName] = useState('');
  const [createdToken, setCreatedToken] = useState(null);

  const showMessage = (text, type = 'info') => {
    setMessage({ text, type });
    setTimeout(() => setMessage(null), 5000);
  };

  // Check for URL parameters (password reset or magic link)
  useEffect(() => {
    const urlParams = new URLSearchParams(window.location.search);
    const tokenParam = urlParams.get('token');

    if (window.location.pathname === '/reset-password' && tokenParam) {
      setView('reset-password');
      setResetToken(tokenParam);
    } else if (window.location.pathname === '/magic-login' && tokenParam) {
      setView('magic-login');
      verifyMagicLink(tokenParam);
    }
  }, []);

  // Load email settings when authenticated
  useEffect(() => {
    if (token && activeTab === 'settings') {
      loadEmailSettings();
    }
  }, [token, activeTab]);

  // Load API tokens when on tokens tab
  useEffect(() => {
    if (token && activeTab === 'tokens') {
      loadApiTokens();
    }
  }, [token, activeTab]);

  const loadEmailSettings = async () => {
    try {
      const response = await fetch(`${API_BASE}/api/settings/email`, {
        headers: { 'Authorization': `Bearer ${token}` }
      });

      if (response.ok) {
        const data = await response.json();
        setEmailSettings(data);
        if (data) {
          setSmtpServer(data.smtpServer || '');
          setSmtpPort(data.smtpPort?.toString() || '587');
          setSmtpUsername(data.smtpUsername || '');
          setImapServer(data.imapServer || '');
          setImapPort(data.imapPort?.toString() || '993');
          setFromEmail(data.fromEmail || '');
          setFromName(data.fromName || '');
          setUseSsl(data.useSsl !== false);
        }
      }
    } catch (error) {
      console.error('Error loading settings:', error);
    }
  };

  const loadApiTokens = async () => {
    try {
      const response = await fetch(`${API_BASE}/api/connections`, {
        headers: { 'Authorization': `Bearer ${token}` }
      });

      if (response.ok) {
        const data = await response.json();
        setApiTokens(data);
      }
    } catch (error) {
      console.error('Error loading tokens:', error);
    }
  };

  const handleRegister = async (e) => {
    e.preventDefault();
    try {
      const response = await fetch(`${API_BASE}/api/auth/register`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: regEmail, password: regPassword })
      });

      const data = await response.json();

      if (response.ok) {
        setToken(data.token);
        localStorage.setItem('token', data.token);
        showMessage(`✅ Geregistreerd als ${data.email}`, 'success');
        setActiveTab('settings');
      } else {
        showMessage(`❌ ${data.message || 'Registratie mislukt'}`, 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleLogin = async (e) => {
    e.preventDefault();
    try {
      const response = await fetch(`${API_BASE}/api/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: loginEmail, password: loginPassword })
      });

      const data = await response.json();

      if (response.ok) {
        setToken(data.token);
        localStorage.setItem('token', data.token);
        showMessage(`✅ Ingelogd als ${data.email}`, 'success');
        setActiveTab('settings');
      } else {
        showMessage(`❌ ${data.message || 'Login mislukt'}`, 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleSaveEmailSettings = async (e) => {
    e.preventDefault();
    try {
      const response = await fetch(`${API_BASE}/api/settings/email`, {
        method: 'PUT',
        headers: {
          'Authorization': `Bearer ${token}`,
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          smtpServer,
          smtpPort: parseInt(smtpPort),
          smtpUsername,
          smtpPassword,
          imapServer,
          imapPort: parseInt(imapPort),
          fromEmail,
          fromName,
          useSsl
        })
      });

      if (response.ok) {
        showMessage('✅ Email instellingen opgeslagen', 'success');
        loadEmailSettings();
      } else {
        const data = await response.json();
        showMessage(`❌ ${data.message || 'Opslaan mislukt'}`, 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleTestConnection = async () => {
    try {
      const response = await fetch(`${API_BASE}/api/settings/email/test`, {
        method: 'POST',
        headers: { 'Authorization': `Bearer ${token}` }
      });

      const data = await response.json();

      if (response.ok && data.success) {
        showMessage('✅ Verbinding succesvol getest!', 'success');
      } else {
        showMessage(`❌ Test mislukt: ${data.message || 'Onbekende fout'}`, 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleCreateToken = async (e) => {
    e.preventDefault();
    try {
      const response = await fetch(`${API_BASE}/api/connections`, {
        method: 'POST',
        headers: {
          'Authorization': `Bearer ${token}`,
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({ name: newTokenName })
      });

      const data = await response.json();

      if (response.ok) {
        setCreatedToken(data.token);
        setNewTokenName('');
        showMessage('✅ API token aangemaakt - kopieer hem nu!', 'success');
        loadApiTokens();
      } else {
        showMessage(`❌ ${data.message || 'Token aanmaken mislukt'}`, 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleDeleteToken = async (id) => {
    if (!confirm('Weet je zeker dat je deze token wilt verwijderen?')) return;

    try {
      const response = await fetch(`${API_BASE}/api/connections/${id}`, {
        method: 'DELETE',
        headers: { 'Authorization': `Bearer ${token}` }
      });

      if (response.ok) {
        showMessage('✅ Token verwijderd', 'success');
        loadApiTokens();
      } else {
        showMessage('❌ Verwijderen mislukt', 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleLogout = () => {
    setToken('');
    localStorage.removeItem('token');
    showMessage('👋 Uitgelogd', 'info');
    setActiveTab('login');
  };

  const handleForgotPassword = async (e) => {
    e.preventDefault();
    try {
      const response = await fetch(`${API_BASE}/api/auth/forgot-password`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: forgotPasswordEmail })
      });

      const data = await response.json();
      showMessage(`✅ ${data.message}`, 'success');
      setShowForgotPassword(false);
      setForgotPasswordEmail('');
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleResetPassword = async (e) => {
    e.preventDefault();

    if (newPassword !== confirmPassword) {
      showMessage('❌ Wachtwoorden komen niet overeen', 'error');
      return;
    }

    try {
      const response = await fetch(`${API_BASE}/api/auth/reset-password`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ token: resetToken, newPassword })
      });

      const data = await response.json();

      if (response.ok) {
        showMessage('✅ Wachtwoord succesvol gereset! Je kunt nu inloggen.', 'success');
        setTimeout(() => {
          window.location.href = '/';
        }, 2000);
      } else {
        showMessage(`❌ ${data.message || 'Reset mislukt'}`, 'error');
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const handleMagicLinkRequest = async (e) => {
    e.preventDefault();
    try {
      const response = await fetch(`${API_BASE}/api/auth/magic-link`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: magicLinkEmail })
      });

      const data = await response.json();
      showMessage(`✅ ${data.message}`, 'success');
      setShowMagicLink(false);
      setMagicLinkEmail('');
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
    }
  };

  const verifyMagicLink = async (tokenParam) => {
    try {
      const response = await fetch(`${API_BASE}/api/auth/verify-magic-link?token=${encodeURIComponent(tokenParam)}`);

      const data = await response.json();

      if (response.ok) {
        setToken(data.token);
        localStorage.setItem('token', data.token);
        showMessage(`✅ Ingelogd als ${data.email}`, 'success');
        setView('auth');
        setActiveTab('settings');
        window.history.pushState({}, '', '/');
      } else {
        showMessage(`❌ ${data.message || 'Login link ongeldig of verlopen'}`, 'error');
        setTimeout(() => {
          window.location.href = '/';
        }, 3000);
      }
    } catch (error) {
      showMessage(`❌ Error: ${error.message}`, 'error');
      setTimeout(() => {
        window.location.href = '/';
      }, 3000);
    }
  };

  // Password reset view
  if (view === 'reset-password') {
    return (
      <div className="app">
        <div className="container">
          <header className="header">
            <h1>📧 Email Bridge</h1>
            <div className="status">● Online</div>
          </header>

          {message && (
            <div className={`message message-${message.type}`}>
              {message.text}
            </div>
          )}

          <form onSubmit={handleResetPassword} className="form">
            <h2>Reset Wachtwoord</h2>
            <input
              type="password"
              placeholder="Nieuw Wachtwoord"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              required
            />
            <input
              type="password"
              placeholder="Bevestig Wachtwoord"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              required
            />
            <button type="submit">Reset Wachtwoord</button>
          </form>

          <footer className="footer">
            <p>Email Bridge API - Production Ready</p>
          </footer>
        </div>
      </div>
    );
  }

  // Magic link verification view
  if (view === 'magic-login') {
    return (
      <div className="app">
        <div className="container">
          <header className="header">
            <h1>📧 Email Bridge</h1>
            <div className="status">● Online</div>
          </header>

          {message && (
            <div className={`message message-${message.type}`}>
              {message.text}
            </div>
          )}

          <div className="section">
            <h2>Inloggen...</h2>
            <p>Een moment geduld, we loggen je in...</p>
          </div>

          <footer className="footer">
            <p>Email Bridge API - Production Ready</p>
          </footer>
        </div>
      </div>
    );
  }

  return (
    <div className="app">
      <div className="container">
        <header className="header">
          <h1>📧 Email Bridge</h1>
          <div className="status">● Online</div>
        </header>

        {message && (
          <div className={`message message-${message.type}`}>
            {message.text}
          </div>
        )}

        {!token ? (
          <div className="auth-container">
            <div className="tabs">
              <button
                className={activeTab === 'login' ? 'active' : ''}
                onClick={() => setActiveTab('login')}
              >
                Inloggen
              </button>
              <button
                className={activeTab === 'register' ? 'active' : ''}
                onClick={() => setActiveTab('register')}
              >
                Registreren
              </button>
            </div>

            {activeTab === 'register' && (
              <form onSubmit={handleRegister} className="form">
                <h2>Nieuw Account</h2>
                <input
                  type="email"
                  placeholder="Email"
                  value={regEmail}
                  onChange={(e) => setRegEmail(e.target.value)}
                  required
                />
                <input
                  type="password"
                  placeholder="Wachtwoord"
                  value={regPassword}
                  onChange={(e) => setRegPassword(e.target.value)}
                  required
                />
                <button type="submit">Registreer</button>
              </form>
            )}

            {activeTab === 'login' && (
              <>
                {showForgotPassword ? (
                  <form onSubmit={handleForgotPassword} className="form">
                    <h2>Wachtwoord Vergeten</h2>
                    <p>Voer je email in om een reset link te ontvangen.</p>
                    <input
                      type="email"
                      placeholder="Email"
                      value={forgotPasswordEmail}
                      onChange={(e) => setForgotPasswordEmail(e.target.value)}
                      required
                    />
                    <button type="submit">Verstuur Reset Link</button>
                    <button
                      type="button"
                      onClick={() => setShowForgotPassword(false)}
                      className="secondary"
                      style={{marginTop: '10px'}}
                    >
                      Terug naar Inloggen
                    </button>
                  </form>
                ) : showMagicLink ? (
                  <form onSubmit={handleMagicLinkRequest} className="form">
                    <h2>Login via Email Link</h2>
                    <p>Voer je email in om een inlog link te ontvangen.</p>
                    <input
                      type="email"
                      placeholder="Email"
                      value={magicLinkEmail}
                      onChange={(e) => setMagicLinkEmail(e.target.value)}
                      required
                    />
                    <button type="submit">Verstuur Login Link</button>
                    <button
                      type="button"
                      onClick={() => setShowMagicLink(false)}
                      className="secondary"
                      style={{marginTop: '10px'}}
                    >
                      Terug naar Inloggen
                    </button>
                  </form>
                ) : (
                  <form onSubmit={handleLogin} className="form">
                    <h2>Inloggen</h2>
                    <input
                      type="email"
                      placeholder="Email"
                      value={loginEmail}
                      onChange={(e) => setLoginEmail(e.target.value)}
                      required
                    />
                    <input
                      type="password"
                      placeholder="Wachtwoord"
                      value={loginPassword}
                      onChange={(e) => setLoginPassword(e.target.value)}
                      required
                    />
                    <button type="submit">Login</button>

                    <div style={{marginTop: '20px', textAlign: 'center'}}>
                      <a
                        href="#"
                        onClick={(e) => { e.preventDefault(); setShowForgotPassword(true); }}
                        style={{color: '#667eea', textDecoration: 'none', display: 'block', marginBottom: '10px'}}
                      >
                        Wachtwoord vergeten?
                      </a>
                      <a
                        href="#"
                        onClick={(e) => { e.preventDefault(); setShowMagicLink(true); }}
                        style={{color: '#667eea', textDecoration: 'none', display: 'block'}}
                      >
                        📧 Login via email link
                      </a>
                    </div>
                  </form>
                )}
              </>
            )}
          </div>
        ) : (
          <div className="dashboard">
            <div className="tabs">
              <button
                className={activeTab === 'settings' ? 'active' : ''}
                onClick={() => setActiveTab('settings')}
              >
                Email Instellingen
              </button>
              <button
                className={activeTab === 'tokens' ? 'active' : ''}
                onClick={() => setActiveTab('tokens')}
              >
                API Tokens
              </button>
              <button onClick={handleLogout}>
                Uitloggen
              </button>
            </div>

            {activeTab === 'settings' && (
              <div className="section">
                <h2>Email Configuratie</h2>
                <form onSubmit={handleSaveEmailSettings} className="form">
                  <div className="form-group">
                    <h3>SMTP (Uitgaande Mail)</h3>
                    <input
                      type="text"
                      placeholder="SMTP Server (bijv. smtp.gmail.com)"
                      value={smtpServer}
                      onChange={(e) => setSmtpServer(e.target.value)}
                    />
                    <input
                      type="number"
                      placeholder="SMTP Poort"
                      value={smtpPort}
                      onChange={(e) => setSmtpPort(e.target.value)}
                    />
                    <input
                      type="text"
                      placeholder="SMTP Gebruikersnaam"
                      value={smtpUsername}
                      onChange={(e) => setSmtpUsername(e.target.value)}
                    />
                    <input
                      type="password"
                      placeholder="SMTP Wachtwoord"
                      value={smtpPassword}
                      onChange={(e) => setSmtpPassword(e.target.value)}
                    />
                  </div>

                  <div className="form-group">
                    <h3>IMAP (Inkomende Mail)</h3>
                    <input
                      type="text"
                      placeholder="IMAP Server (bijv. imap.gmail.com)"
                      value={imapServer}
                      onChange={(e) => setImapServer(e.target.value)}
                    />
                    <input
                      type="number"
                      placeholder="IMAP Poort"
                      value={imapPort}
                      onChange={(e) => setImapPort(e.target.value)}
                    />
                  </div>

                  <div className="form-group">
                    <h3>Afzender Info</h3>
                    <input
                      type="email"
                      placeholder="Van Email"
                      value={fromEmail}
                      onChange={(e) => setFromEmail(e.target.value)}
                    />
                    <input
                      type="text"
                      placeholder="Van Naam"
                      value={fromName}
                      onChange={(e) => setFromName(e.target.value)}
                    />
                  </div>

                  <label className="checkbox-label">
                    <input
                      type="checkbox"
                      checked={useSsl}
                      onChange={(e) => setUseSsl(e.target.checked)}
                    />
                    SSL/TLS gebruiken (aanbevolen)
                  </label>

                  <div className="button-group">
                    <button type="submit">Opslaan</button>
                    <button type="button" onClick={handleTestConnection} className="secondary">
                      Test Verbinding
                    </button>
                  </div>
                </form>
              </div>
            )}

            {activeTab === 'tokens' && (
              <div className="section">
                <h2>API Tokens</h2>
                <p>Maak tokens aan voor externe applicaties om de Email Bridge API te gebruiken.</p>

                <form onSubmit={handleCreateToken} className="form">
                  <input
                    type="text"
                    placeholder="Token naam (bijv. 'Mijn App')"
                    value={newTokenName}
                    onChange={(e) => setNewTokenName(e.target.value)}
                    required
                  />
                  <button type="submit">Token Aanmaken</button>
                </form>

                {createdToken && (
                  <div className="token-display">
                    <h3>⚠️ Nieuwe Token - Kopieer Nu!</h3>
                    <p>Deze token wordt maar één keer getoond:</p>
                    <code className="token-code">{createdToken}</code>
                    <button onClick={() => {
                      navigator.clipboard.writeText(createdToken);
                      showMessage('✅ Token gekopieerd!', 'success');
                    }}>
                      📋 Kopieer
                    </button>
                  </div>
                )}

                <div className="tokens-list">
                  <h3>Bestaande Tokens</h3>
                  {apiTokens.length === 0 ? (
                    <p className="empty-state">Nog geen tokens aangemaakt</p>
                  ) : (
                    apiTokens.map(token => (
                      <div key={token.id} className="token-item">
                        <div>
                          <strong>{token.name}</strong>
                          <small>Aangemaakt: {new Date(token.createdAt).toLocaleDateString('nl-NL')}</small>
                          {token.lastUsedAt && (
                            <small>Laatst gebruikt: {new Date(token.lastUsedAt).toLocaleDateString('nl-NL')}</small>
                          )}
                        </div>
                        <button onClick={() => handleDeleteToken(token.id)} className="delete-btn">
                          🗑️ Verwijder
                        </button>
                      </div>
                    ))
                  )}
                </div>
              </div>
            )}
          </div>
        )}

        <footer className="footer">
          <p>Email Bridge API - Production Ready</p>
          <p>Alle backend endpoints operationeel ✅</p>
        </footer>
      </div>
    </div>
  )
}

export default App

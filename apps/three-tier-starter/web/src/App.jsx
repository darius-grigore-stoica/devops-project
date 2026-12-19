import { useCallback, useEffect, useState } from "react";

const API_BASE = import.meta.env.VITE_API_BASE_URL || "";

function StatusBadge({ ok, label }) {
  return (
    <span className={`badge ${ok ? "badge-ok" : "badge-err"}`}>
      <span className="dot" />
      {label}
    </span>
  );
}

export default function App() {
  const [summary, setSummary] = useState(null);
  const [loading, setLoading] = useState(true);
  const [apiError, setApiError] = useState(null);

  // Auth state — access token kept strictly in memory (PRD Section 2)
  const [authMode, setAuthMode] = useState("login"); // "login" | "register"
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [authBusy, setAuthBusy] = useState(false);
  const [authError, setAuthError] = useState(null);
  const [authMessage, setAuthMessage] = useState(null);
  const [session, setSession] = useState(null); // { accessToken, expiresInSeconds, user }

  const checkHealth = useCallback(async () => {
    setLoading(true);
    setApiError(null);
    try {
      const response = await fetch(`${API_BASE}/api/health/summary`);
      if (!response.ok) {
        throw new Error(`API returned HTTP ${response.status}`);
      }
      const data = await response.json();
      setSummary(data);
    } catch (err) {
      setSummary(null);
      setApiError(err instanceof Error ? err.message : "Failed to reach .NET API");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    checkHealth();
  }, [checkHealth]);

  const handleAuthSubmit = async (e) => {
    e.preventDefault();
    setAuthBusy(true);
    setAuthError(null);
    setAuthMessage(null);

    try {
      const endpoint =
        authMode === "register"
          ? `${API_BASE}/api/v1/auth/register`
          : `${API_BASE}/api/v1/auth/login`;

      const body =
        authMode === "register"
          ? {
              email,
              password,
              timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone || "UTC",
            }
          : { email, password };

      const response = await fetch(endpoint, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      if (authMode === "register") {
        if (!response.ok) {
          const data = await response.json().catch(() => ({}));
          throw new Error(data.error || `Register failed (HTTP ${response.status})`);
        }
        setAuthMessage("Account created! You can now log in.");
        setAuthMode("login");
        setPassword("");
      } else {
        if (!response.ok) {
          if (response.status === 401) {
            throw new Error("Invalid email or password.");
          }
          const data = await response.json().catch(() => ({}));
          throw new Error(data.error || `Login failed (HTTP ${response.status})`);
        }
        const data = await response.json();
        setSession(data);
        setPassword("");
        setAuthMessage(null);
      }
    } catch (err) {
      setAuthError(err instanceof Error ? err.message : "Authentication request failed.");
    } finally {
      setAuthBusy(false);
    }
  };

  const handleLogout = async () => {
    setAuthBusy(true);
    setAuthError(null);
    try {
      await fetch(`${API_BASE}/api/v1/auth/logout`, {
        method: "POST",
        headers: session?.accessToken
          ? { Authorization: `Bearer ${session.accessToken}` }
          : {},
      });
    } finally {
      setSession(null);
      setAuthBusy(false);
      setAuthMessage("You have been logged out.");
    }
  };

  const apiHealthy = Boolean(summary?.api?.status === "healthy");
  const dbConnected = Boolean(summary?.database?.connected);

  return (
    <main className="page">
      <header className="header">
        <div>
          <p className="eyebrow">DevOps Project • Daily Word App</p>
          <h1>Three-Tier Starter</h1>
          <p className="subtitle">
            ReactJS Web UI → ASP.NET Core (.NET 10) API → Oracle Database
          </p>
        </div>
        <button className="refresh-btn" onClick={checkHealth} disabled={loading}>
          {loading ? "Checking..." : "Refresh Health"}
        </button>
      </header>

      <section className="card" style={{ marginBottom: "1.5rem" }}>
        <div className="card-head">
          <h2>{session ? "Welcome" : authMode === "register" ? "Create Account" : "Sign In"}</h2>
          <StatusBadge
            ok={Boolean(session)}
            label={session ? "Authenticated" : "Signed Out"}
          />
        </div>

        {session ? (
          <div>
            <p className="meta">
              Logged in as <strong>{session.user.email}</strong> (ID: {session.user.userId}, TZ:{" "}
              {session.user.timeZone})
            </p>
            <p className="detail">
              Access token stored in memory only (expires in {session.expiresInSeconds}s).
            </p>
            <button
              className="refresh-btn"
              onClick={handleLogout}
              disabled={authBusy}
              style={{ marginTop: "0.75rem" }}
            >
              {authBusy ? "Logging out..." : "Log out"}
            </button>
          </div>
        ) : (
          <form onSubmit={handleAuthSubmit} style={{ display: "grid", gap: "0.75rem", maxWidth: "360px" }}>
            <label style={{ display: "grid", gap: "0.25rem" }}>
              <span className="meta">Email</span>
              <input
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="you@example.com"
                style={{ padding: "0.5rem 0.65rem", borderRadius: "6px", border: "1px solid #334155", background: "#0f172a", color: "#f8fafc" }}
              />
            </label>
            <label style={{ display: "grid", gap: "0.25rem" }}>
              <span className="meta">Password</span>
              <input
                type="password"
                required
                minLength={authMode === "register" ? 8 : 1}
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder={authMode === "register" ? "At least 8 characters" : "Your password"}
                style={{ padding: "0.5rem 0.65rem", borderRadius: "6px", border: "1px solid #334155", background: "#0f172a", color: "#f8fafc" }}
              />
            </label>

            {authError && <p className="detail error-text" style={{ margin: 0 }}>{authError}</p>}
            {authMessage && <p className="detail" style={{ margin: 0, color: "#4ade80" }}>{authMessage}</p>}

            <div style={{ display: "flex", gap: "0.5rem", alignItems: "center" }}>
              <button className="refresh-btn" type="submit" disabled={authBusy}>
                {authBusy
                  ? "Submitting..."
                  : authMode === "register"
                  ? "Register"
                  : "Login"}
              </button>
              <button
                type="button"
                onClick={() => {
                  setAuthMode(authMode === "register" ? "login" : "register");
                  setAuthError(null);
                  setAuthMessage(null);
                }}
                style={{ background: "transparent", border: "none", color: "#93c5fd", cursor: "pointer", padding: "0.4rem" }}
              >
                {authMode === "register" ? "Already have an account? Sign in" : "Need an account? Register"}
              </button>
            </div>
          </form>
        )}
      </section>

      <section className="grid">
        <article className="card">
          <div className="card-head">
            <h2>1. Web UI (ReactJS)</h2>
            <StatusBadge ok label="Online" />
          </div>
          <p className="meta">Served via Vite / Nginx</p>
          <p className="detail">
            Browser client active and querying <code>/api/health/summary</code>.
          </p>
        </article>

        <article className="card">
          <div className="card-head">
            <h2>2. Backend API (.NET 10)</h2>
            <StatusBadge
              ok={apiHealthy}
              label={loading ? "Checking" : apiHealthy ? "Healthy" : "Unreachable"}
            />
          </div>
          {apiHealthy ? (
            <>
              <p className="meta">
                {summary.api.service} • {summary.api.environment}
              </p>
              <p className="detail">{summary.api.dotnetVersion}</p>
            </>
          ) : (
            <p className="detail error-text">
              {apiError || "Waiting for API response..."}
            </p>
          )}
        </article>

        <article className="card">
          <div className="card-head">
            <h2>3. Oracle Database</h2>
            <StatusBadge
              ok={dbConnected}
              label={
                loading
                  ? "Checking"
                  : dbConnected
                  ? "Connected"
                  : summary?.database?.status || "Unavailable"
              }
            />
          </div>
          {summary?.database ? (
            <>
              <p className="meta">
                {summary.database.databaseName
                  ? `DB: ${summary.database.databaseName}`
                  : "Oracle Managed Data Access"}{" "}
                • {summary.database.elapsedMs} ms
              </p>
              <p className={`detail ${dbConnected ? "" : "error-text"}`}>
                {summary.database.message}
              </p>
            </>
          ) : (
            <p className="detail error-text">
              Cannot check database because the .NET API is unreachable.
            </p>
          )}
        </article>
      </section>

      {summary?.timestampUtc && (
        <footer className="footer">
          Last checked (UTC): <code>{summary.timestampUtc}</code>
        </footer>
      )}
    </main>
  );
}

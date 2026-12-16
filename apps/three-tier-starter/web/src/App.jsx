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

  const apiHealthy = Boolean(summary?.api?.status === "healthy");
  const dbConnected = Boolean(summary?.database?.connected);

  return (
    <main className="page">
      <header className="header">
        <div>
          <p className="eyebrow">DevOps Project • Three-Tier Architecture</p>
          <h1>System Health Starter</h1>
          <p className="subtitle">
            ReactJS Web UI → ASP.NET Core (.NET 10) API → Oracle Database
          </p>
        </div>
        <button className="refresh-btn" onClick={checkHealth} disabled={loading}>
          {loading ? "Checking..." : "Refresh Health"}
        </button>
      </header>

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

# Daily Word Language Learning App: Requirements

Dec 19, 2026 · @Darius

## 1. Overview

The application delivers one new word per language per day, so learners build vocabulary through short daily practice that an LLM validates. It is a 3-tier web application: a ReactJS UI, a .NET backend API and an Oracle database.

### 1.1 Goals

- Give each user a daily word per chosen language, with definition, etymology and usage examples.
- Make users practice by writing 3 original sentences in different contexts, validated by an LLM.
- Track words learned and progress per language, and keep a history of every word shown.
- Support hundreds of concurrent users with strict per-user data isolation.
- Prepare the data foundation for per-user metrics (later phase).

### 1.2 Target users

- Learners of a new language who want a daily habit.
- Native or fluent speakers who want to enrich their own vocabulary (for example, rare English words).

### 1.3 Scope

| In scope (v1) | Out of scope (v1) |
| --- | --- |
| Registration, login, logout | Social features, leaderboards |
| Dashboard with one card per language | Mobile native apps |
| Daily word page, practice pop-up, LLM validation | Audio pronunciation, spaced repetition |
| Progress persistence, learned-words history | Metrics dashboards (planned for v2) |
| Oracle persistence with per-user isolation | Offline mode |

### 1.4 Glossary

| Term | Meaning |
| --- | --- |
| Daily word | The single word assigned to a user for a language on a calendar day |
| Learned word | A word whose practice session the user completed with 3 valid sentences |
| Practice session | One attempt at the 3-sentence exercise for a daily word |
| Language enrollment | A user’s subscription to a language they study |

## 2. Architecture

*Diagram: Every request reaches Oracle only through the .NET API (architecture · 3 tiers, 2 external services)*

The UI never talks to Oracle or to the external providers. The API is the only component that holds credentials and the only path to data.

- UI: ReactJS with TypeScript; access tokens kept in memory, not in local storage.
- API: ASP.NET Core in layers (controllers, services, data access) using the Oracle ODP.NET driver, with EF Core or Dapper on top.
- Database: Oracle, with versioned migrations and row-level isolation (section 5).
- Integrations: the `IWordProvider` and `ISentenceValidator` interfaces, selected by configuration (section 4).

## 3. Functional requirements

Priority uses MoSCoW: M = must, S = should, C = could.

### 3.1 Authentication and accounts

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-1 | A user can register with email and password; emails are unique. | M |
| FR-2 | A user can log in and out; sessions use short-lived JWT access tokens plus refresh tokens. | M |
| FR-3 | Passwords are stored only as salted hashes (ASP.NET Core Identity or equivalent). | M |
| FR-4 | A user can enroll in one or more languages and set a proficiency level (beginner, intermediate, advanced). | M |
| FR-5 | A user can add or archive a language later without losing history. | S |
| FR-6 | Password reset by email. | S |

### 3.2 Dashboard

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-7 | After login the user sees one card per enrolled language. | M |
| FR-8 | Each card shows the language name and the count of learned words. | M |
| FR-9 | Each card shows today’s word status: Not started, In progress (pop-up opened, exercises unfinished) or Completed. | M |
| FR-10 | Clicking a card opens that language’s daily word page. | M |
| FR-11 | Learned-word count = number of words whose practice session the user completed (3 valid sentences) in that language. A word that was shown but not completed does not count. | M |

### 3.3 Daily word page

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-12 | The page shows today’s word for the selected language, its definition, etymology and example sentences. | M |
| FR-13 | The same word is returned for the same user, language and day on every request (idempotent per day). The user cannot skip the word or request another one. | M |
| FR-14 | A word is never assigned to a user twice for the same language. | M |
| FR-15 | The first time the word is served, it is saved to the user’s word history with the date shown. | M |
| FR-16 | The page has a Practice button that opens the practice pop-up. | M |
| FR-17 | The “day” boundary uses the user’s time zone, stored on the profile. | S |

### 3.4 Practice pop-up

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-18 | The pop-up asks the user to write 3 sentences using the word, each in a different context. | M |
| FR-19 | The pop-up shows a Save progress button, which stores the current drafts without validation. | M |
| FR-20 | The pop-up shows a Finish button, which submits all 3 sentences for LLM validation. | M |
| FR-21 | Closing the pop-up without finishing keeps drafts saved automatically and sets the status to In progress. | M |
| FR-22 | Reopening the pop-up restores the saved drafts. | M |
| FR-23 | After validation each sentence shows a pass or fail result with short feedback (grammar, correct use of the word, context difference). | M |
| FR-24 | If a sentence fails, the user can edit and resubmit only the failed sentences. | S |
| FR-25 | When all 3 sentences pass, the status becomes Completed and the dashboard card updates. | M |
| FR-26 | Validation is rejected if two sentences share the same context, or if the word is missing or misused. | M |

### 3.5 Progress and history

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-27 | The system stores per user and language: enrollment, learned-word count, daily word assignments, practice sessions and sentences. | M |
| FR-28 | The user can view a list of previously learned words per language. | S |
| FR-29 | Learned-word counts are derived from the history table, or kept in a counter updated in the same transaction. | M |

## 4. External integrations

Both integrations sit behind interfaces in the backend, so a provider can be swapped by configuration without touching business logic.

### 4.1 Word, definition and example provider

The word source for v1 is a bulk import of Wiktionary data from kaikki.org into the `WORD` table, not a live API. None of the options found offers a random word with definition, etymology and examples in one call across several languages, and none offers `GET /word/{randomNumber}`. The backend serves that shape itself: it picks a random row from `WORD` and returns it as JSON.

| Option | Random word | Etymology | Examples | Languages | Constraint |
| --- | --- | --- | --- | --- | --- |
| [Wiktionary extract on kaikki.org](https://kaikki.org/dictionary/rawdata.html) (chosen) | Yes, by SQL on our own table | Yes | Yes | 300+ | Bulk JSON Lines download; CC BY-SA attribution |
| [Wordnik API](https://developer.wordnik.com/faq) | Yes, `randomWord` | Yes | Yes | English only | Free tier 100 requests per hour; no caching on the Basic plan |
| [Free Dictionary API](https://dictionaryapi.dev/) | No, needs our own word list | Partial | Partial | About 16, data quality varies | No random endpoint |

Import rules:

- Keep only entries that have a definition, an etymology and at least one example sentence.
- Skip inflected forms, so the daily word is always a base word.
- Store the language code, part of speech and a link to the source entry for attribution.
- The import is a one-time command-line script run by the developer. There is no separate word service, no scheduler and no frequency ranking in v1, and the import never runs during user requests.

| ID | Requirement | Priority |
| --- | --- | --- |
| INT-1 | Define `IWordProvider` returning word, part of speech, definition, etymology and example sentences for a language. | M |
| INT-2 | The provider is chosen per language, because no single free API covers every language well. | M |
| INT-3 | Word content is imported in bulk into the database (table `WORD`), so serving a daily word needs no call to an external word API. | M |
| INT-4 | Calls use timeouts, retries with backoff and a circuit breaker (Polly). | M |
| INT-5 | If the provider fails, the user sees a retry message and the daily assignment is not consumed. | M |
| INT-6 | The backend picks the daily word at random from words not yet assigned to the user in that language; the client never chooses. | M |
| INT-7 | Wiktionary text is available under CC BY-SA, so the UI shows attribution with a link to the source entry. | M |

### 4.2 LLM sentence validation

| ID | Requirement | Priority |
| --- | --- | --- |
| INT-8 | Define `ISentenceValidator`, with a Gemini API implementation as the default and an optional OpenAI implementation, selected by configuration. | M |
| INT-9 | A local or self-hosted option (for example an Ollama-compatible endpoint) is supported through the same interface, for offline development and tests. | S |
| INT-10 | Each request sends the target word, language, the 3 sentences and a strict instruction prompt; the response must be structured JSON validated against a schema. | M |
| INT-11 | The result per sentence contains: pass or fail, reason code (grammar, wrong word usage, duplicate context, off-language), short feedback and a suggested correction. | M |
| INT-12 | User text is treated as untrusted: it is passed as data, delimited, and the model is told to ignore any instructions inside it (prompt-injection defence). | M |
| INT-13 | Sentences are limited to 300 characters each, and requests are rate limited per user. | M |
| INT-14 | If the LLM is unavailable or returns invalid JSON, the session stays In progress and the user can retry; nothing is marked Completed. | M |
| INT-15 | API keys live in a secret store or environment variables, never in source control or the UI. | M |
| INT-16 | Prompts are versioned, and the version used is stored with each validation result. | S |

## 5. Data model and Oracle isolation

User isolation is enforced in the database itself, not only in application code, and the data layer is built for many simultaneous connections from the start.

### 5.1 Core tables

| Table | Purpose | Key columns |
| --- | --- | --- |
| APP\_USER | Account and profile | USER\_ID (PK), EMAIL (unique), PASSWORD\_HASH, TIME\_ZONE, CREATED\_AT |
| LANGUAGE | Supported languages | LANGUAGE\_CODE (PK), NAME, PROVIDER\_KEY |
| USER\_LANGUAGE | Enrollment and counters | USER\_ID, LANGUAGE\_CODE (composite PK), LEVEL, WORDS\_LEARNED, STATUS |
| WORD | Shared imported dictionary (no user data) | WORD\_ID (PK), LANGUAGE\_CODE, LEMMA, DEFINITION, ETYMOLOGY, EXAMPLES (JSON), SOURCE |
| USER\_WORD | Words assigned to a user (history) | USER\_WORD\_ID (PK), USER\_ID, LANGUAGE\_CODE, WORD\_ID, SHOWN\_ON (date), STATUS |
| PRACTICE\_SESSION | One attempt per user word | SESSION\_ID (PK), USER\_WORD\_ID, STATE, STARTED\_AT, COMPLETED\_AT, VALIDATOR\_VERSION |
| PRACTICE\_SENTENCE | The 3 sentences | SENTENCE\_ID (PK), SESSION\_ID, POSITION (1-3), TEXT, IS\_VALID, FEEDBACK |

### 5.2 Integrity rules

- Unique constraint on (USER\_ID, LANGUAGE\_CODE, SHOWN\_ON) guarantees one daily word per user, language and day.
- Unique constraint on (USER\_ID, LANGUAGE\_CODE, WORD\_ID) guarantees no repeats.
- Every user-owned table carries USER\_ID (denormalized where needed) with a foreign key to APP\_USER.
- Use identity columns or sequences for keys; use `TIMESTAMP WITH TIME ZONE` stored in UTC.
- Schema changes are versioned migrations (EF Core migrations or Flyway/Liquibase) and run in CI.

### 5.3 Isolation and concurrency

| ID | Requirement | Priority |
| --- | --- | --- |
| DB-1 | Row-level isolation is enforced with Oracle Virtual Private Database (VPD) policies on every user-owned table, keyed on a session context value (`APP_CTX.USER_ID`). | M |
| DB-2 | The API sets that context on each connection checkout (for example through `DBMS_SESSION.SET_CONTEXT`) and clears it on return to the pool. | M |
| DB-3 | The application connects with a least-privilege schema account that cannot bypass VPD (no `EXEMPT ACCESS POLICY`). | M |
| DB-4 | A separate admin account handles migrations only. | M |
| DB-5 | Use ODP.NET connection pooling with explicit min and max pool size, sized for hundreds of users (starting point: min 10, max 100), configurable per environment. | M |
| DB-6 | Connections are opened late and closed early, with async calls and no long-lived transactions. | M |
| DB-7 | Default isolation is READ COMMITTED; daily-word assignment and counter updates run in one short transaction. | M |
| DB-8 | Concurrent requests for the same user and day are safe: the unique constraint plus a retry on `ORA-00001` returns the existing assignment. | M |
| DB-9 | Counters are updated atomically (`UPDATE ... SET WORDS_LEARNED = WORDS_LEARNED + 1`), never read-modify-write in the app. | M |
| DB-10 | An automated test proves that user A cannot read or write user B’s rows, including through direct SQL on a pooled connection. | M |
| DB-11 | The WORD table is shared and contains no user data, so it is outside VPD. | M |

The context-reset requirement in DB-2 is the main risk with pooling: a connection returned without clearing the context would leak one user’s identity to the next request.

## 6. API contract overview

The backend exposes a versioned REST API (`/api/v1`) documented with OpenAPI. All endpoints except register and login require a valid JWT, and the user ID always comes from the token, never from the request body or URL.

| Method and path | Purpose |
| --- | --- |
| POST /auth/register | Create an account |
| POST /auth/login | Return access and refresh tokens |
| POST /auth/refresh | Renew the access token |
| GET /languages | List supported languages |
| GET /me/languages | Dashboard data: enrolled languages, learned count, today’s status |
| POST /me/languages | Enroll in a language |
| GET /me/languages/{code}/daily-word | Return (or create) today’s word with definition, etymology, examples |
| GET /me/languages/{code}/words | History of learned words, paged |
| GET /me/words/{userWordId}/practice | Load the current practice session and drafts |
| PUT /me/words/{userWordId}/practice | Save progress (drafts, no validation) |
| POST /me/words/{userWordId}/practice/finish | Validate the 3 sentences and complete the session |

Errors use RFC 7807 problem details. Validation failures return 422 with per-sentence results; provider outages return 503 with a retry hint.

## 7. Non-functional requirements

| ID | Area | Requirement | Priority |
| --- | --- | --- | --- |
| NFR-1 | Scalability | Supports 500 registered users and 100 concurrent sessions in v1 with no code change, only configuration. | M |
| NFR-2 | Scalability | The API is stateless and can run as several instances behind a load balancer. | M |
| NFR-3 | Performance | Dashboard and cached daily word respond in under 500 ms at the 95th percentile. | M |
| NFR-4 | Performance | LLM validation completes in under 10 s at the 95th percentile; the UI shows a loading state. | S |
| NFR-5 | Security | HTTPS only, CORS limited to the UI origin, input validation on every endpoint. | M |
| NFR-6 | Security | OWASP Top 10 reviewed; rate limiting on login and validation endpoints. | M |
| NFR-7 | Privacy | Users can export and delete their data (GDPR). User sentences sent to the LLM provider are disclosed in the privacy notice. | M |
| NFR-8 | Reliability | Provider and LLM failures degrade gracefully, with clear UI messages and no lost drafts. | M |
| NFR-9 | Observability | Structured logs with correlation ID, health endpoints for API, Oracle and providers, metrics for latency, errors and LLM cost. | M |
| NFR-10 | Cost control | LLM token usage is logged per request, with a monthly budget alert. | S |
| NFR-11 | Deployment | Runs locally with Docker Compose (API, UI, Oracle Free/XE container) and in the cloud with the same configuration model. | M |
| NFR-12 | Quality | Unit tests for services, integration tests against a real Oracle container, and component tests for the React UI. | M |
| NFR-13 | Usability | Responsive layout, keyboard accessible, WCAG 2.1 AA for core flows. | S |
| NFR-14 | Localization | UI text is externalized so the interface language can change later. | C |

## 8. Future work, open questions and acceptance

### 8.1 Planned metrics (v2)

The v1 schema already stores what these need: words per day, completion rate, current and longest streak, sentence pass rate on first attempt, time spent per practice, and words learned per language over time. A metrics page per user is the first v2 item.

### 8.2 Decisions and open items

| Topic | Decision |
| --- | --- |
| Learned word | Counted when the practice session is completed |
| Word source | Wiktionary import into Oracle (section 4.1) |
| LLM | Gemini API by default |
| Platform | Web only in v1 |
| Oracle edition and hosting | No preference, as long as VPD is available |
| Word selection | Random, no level logic |
| Skip or new word | Not allowed |

Open items:

- [ ] Get a Gemini API key from Google AI Studio. A Gemini app or student subscription usually does not include API quota, so confirm the free-tier limits cover 100 users (each Finish is one request).
- [ ] Check Wiktionary example-sentence coverage for each target language, then pick the launch languages.
- [ ] Confirm VPD works on the Oracle edition used locally (Oracle Free container) and in the cloud; if not, isolation falls back to per-user views plus tests.
- [ ] Confirm CC BY-SA attribution wording with the final UI.

### 8.3 Assumptions

- One daily word per language per user per day, with no catch-up for missed days.
- Sentences are written in the target language.
- Users are 16 or older, so no parental consent flow is needed.

### 8.4 Delivery milestones

| Milestone | Content |
| --- | --- |
| M1 Foundation | Repo, CI, Docker Compose, Oracle schema and migrations, auth, VPD isolation with tests |
| M2 Daily word | Word provider, caching, dashboard cards, daily word page |
| M3 Practice | Pop-up, drafts, save progress, LLM validation, status on cards |
| M4 Hardening | Load test at 100 concurrent users, security review, observability, documentation |

### 8.5 Acceptance criteria

1. A new user registers, enrolls in a language and sees a card showing 0 learned words.
2. Opening the card shows a word with definition, etymology and examples; reloading shows the same word.
3. Opening the pop-up and closing it unfinished shows In progress on the card, and the drafts return on reopening.
4. Submitting 3 valid, distinct-context sentences completes the session; a sentence that misuses the word fails with feedback.
5. The next day, a different word appears and the learned count increases by one.
6. A test with two users proves neither can access the other’s data through the API or through direct SQL on pooled connections.
7. A load test with 100 concurrent users meets NFR-3 with no connection pool exhaustion.

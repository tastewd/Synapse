# Architecture and tradeoffs

[Overview](README.md) · [Data](docs/data.md) · [Provider design](docs/ai.md) · [Decision register](docs/decisions.md)

## One desktop process, one local library

Target Windows 11 x64 with **C# and .NET 10 LTS**, using a supported servicing patch at build time. Use WPF, XAML, MVVM and CommunityToolkit.Mvvm. SQLite is authoritative. Inference belongs to an independently installed, user-selected server. A Windows 10 compatibility experiment may follow the Windows 11 gates on a supported edition. No cross-platform deliverables, browser components, local UI host or background service.

The proposed solution starts with four production projects. Folder boundaries are enough for the provider adapters and scheduler until they need independent release or reuse. Introduce projects only with the milestone that needs them.

| Proposed path | Responsibilities | May reference |
| --- | --- | --- |
| `src/Synapse.Core` | Immutable learning records, grading, scheduling contracts, mastery rules, exam math, explicit time inputs | .NET base libraries |
| `src/Synapse.Application` | Commands and queries, transactions as use cases, study and import workflows, selection, prompt assembly, validation and ports for external operations | Core |
| `src/Synapse.Infrastructure` | EF Core SQLite, migrations, backup, parsing, protected credentials, HTTP adapters, local files, queue execution | Application, Core |
| `src/Synapse.Desktop` | XAML resources, windows, view models, navigation, accessibility and the composition root | Application, Core and Infrastructure at startup only |
| `tests/Synapse.Core.Tests` | Deterministic scheduling, evidence and grading fixtures | Core |
| `tests/Synapse.Application.Tests` | Commands, mock providers, fake clock, cancellation and recovery | Application, Core |
| `tests/Synapse.Integration.Tests` | File-backed database, migrations, parser, HTTP and Windows boundaries | Infrastructure and inward layers |
| `tests/Synapse.Desktop.Tests` | View-model state, focus, command availability and Windows smoke runs | Desktop and fakes |

Use `net10.0-windows` for Windows-specific assemblies and `net10.0` for Core and Application. A scheduler package can sit behind a Core contract in Infrastructure. Core consumes ordinary values and never reads system time, network, files, WPF types or EF entities. Infrastructure implements ports owned by the consumer. No inward assembly may reference an outward one.

**Dependency arrows show compile-time references.**

```mermaid
flowchart TD
  D["Desktop"] --> A["Application"]
  D -->|"Startup registration"| I["Infrastructure"]
  I --> A
  I --> C["Core"]
  D --> C
  A --> C
```

Use Microsoft.Extensions.DependencyInjection at startup, Microsoft.Extensions.Logging with a redaction allowlist, HttpClient, System.Text.Json and xUnit. Prefer narrow operations like “save rated attempt” and “get due page” over a generic repository for every table. Pass a cancellation token through use cases. Return structured outcomes such as saved, cancelled, conflict or retryable error. Avoid a service locator, global mutable state, message broker, reflection-based plugin loading or an event bus.

Later add versioned `prompts/`, synthetic `examples/`, original `assets/`, build scripts, solution metadata and Windows CI under `.github/`. Include CONTRIBUTING, CHANGELOG, approved LICENSE and notices before distribution. Keep local DBs, backups, logs, generated lessons, credentials and model weights out of Git. The current preview combines these boundaries in one project with separate test sources.

## Operations that must survive failure

**Save a rating.** The view model assigns a stable presentation ID when showing a question. On rating, disable the controls and submit once. The writer loads the current schedule, checks the item revision and expected schedule version, computes the result, inserts evidence, updates the schedule and advances the session in one transaction. Repeating the same ID returns the committed result. A different stale operation prompts reload. A failed write leaves the current answer visible with Retry. Re-query Home after commit. M1 records a rating without calculating intervals.

**Create drafts.** Persist a job and immutable input references, then parse or infer outside any DB transaction. A worker checkpoints a chunk only after validation. Candidates remain drafts until explicit acceptance. A canceled job keeps prior completed chunks and discards in-flight output. A reopened app offers resume without automatically sending data. Revalidate source version, consent and profile before resuming.

**Submit an exam.** Persist a frozen item sequence. Save each answer separately with a revision counter. Serialize final submission after pending writes, count only frozen answers and commit completion with a unique key. A retry reads the same report. A later correction creates a recorded revision. See [Learning](docs/learning.md).

## Keep the interface responsive

- Run the WPF dispatcher only for input, bindings, rendering and small state updates. Do not synchronously wait on tasks. Ignore stale results after navigation using a view generation ID.
- Microsoft.Data.Sqlite async methods can execute synchronously. Put actual work on bounded background workers, including materialization and migrations. Start with one prioritized writer and up to two readers. Give answer saves priority over indexing. Open a short-lived DbContext per operation. Never share one across threads.
- Use local WAL with a patched SQLite runtime, foreign keys on each connection and short writes. Handle busy errors with bounded waits. During migrations or restore, stop admission, drain writes, close readers and acquire a single library maintenance lock. Allow one writing app instance per library.
- Use paged projections, keyset cursors, no-tracking reads, recycling virtualization and incremental search. Avoid binding entire entity graphs. Cancel superseded searches. Limit progress and validated text updates to ten per second.
- Separate import and inference queues. Default to one parser and one active AI request. Reserve capacity for foreground saves. Bound queued payloads by storing IDs, never full documents. Defer background processing when memory is tight. A stalled provider cannot consume the writer.
- Startup loads settings and a small due summary, then recent items. No model probe or internet dependency at launch. [Validation](docs/validation.md) defines provisional budgets and measurement conditions.

## Architectural problems to resolve early

| Problem | Decision and cost | Proof before advancing |
| --- | --- | --- |
| A card may appear in multiple modes and decks | One question revision supplies content. A flashcard adds scheduling identity. A single shared schedule avoids duplicate practice credit | Move a card and edit a prompt after a completed exam |
| A correct citation can accompany a false answer | Check the excerpt mechanically, then let a human review meaning. This adds a review step | Present a deliberately reversed fact with a real citation |
| Streaming conflicts with validation | Buffer structured content. Release tutor prose only in complete validated units. Fall back to a progress indicator | Truncate mid-response with no invalid partial item on screen |
| SQL storage and external files cannot commit together | Immutable file names, staged writes and reconciliation on startup | Interrupt between file rename and DB commit |
| OpenAI-compatible servers disagree | Store per-model capability evidence and degrade each feature separately | Pass chat with discovery and streaming disabled |
| A near-full laptop may page heavily | No resident model, bounded memory, serial local requests, explicit cancel | Profile beside a separate inference process |
| A model can bias its own evidence | Separate generation, grading suggestions, user decisions and deterministic scoring | AI-only results must never inflate mastery |
| Maintaining a native scheduler port can consume the project | Qualify a versioned package or use a named basic schedule | Replay fixed histories through upgrades before switching |

## Limits on expansion

A new assembly needs a second real consumer, an isolation requirement or measured dependency cost. A separate restricted parser process is justified if a chosen parser cannot enforce resource limits in process. A separate service for general application logic is out of scope. Reconsider indexed semantic retrieval only after measuring missed results on bilingual lessons. An external inference server is always optional.

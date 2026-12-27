# Security and privacy plan

[Overview](README.md) · [Recovery](docs/data.md) · [Validation](docs/validation.md)

**Status** · Design requirements for a future Windows prototype. The preview implements a subset of these controls and has not been audited. See README for limitations. Never include real student materials, personal details, keys or raw conversations in public issues, sample data or screenshots. Before a pilot, configure a private reporting channel and verify it from a separate account. Do not assume private vulnerability reporting is enabled.

## Network choices

| Mode | Permitted activity | Student controls |
| --- | --- | --- |
| Offline · default | Local storage, manual content, saved reviews, quizzes, exams and analytics. No outbound checks, telemetry, automatic updates or account calls | Enable a provider explicitly |
| Local only | User-selected loopback inference on the same machine. A loopback service could itself forward data elsewhere | Show the exact destination and model. Explain that students should trust their chosen server |
| Remote enabled | Explicitly approved HTTPS endpoint and a selected scope of content | Show host, model, material types, excerpts and possible charges before sending. Require fresh consent when destination or scope expands |

Accept absolute HTTP or HTTPS profile URLs only. Allow cleartext HTTP solely for loopback. Prefer literal loopback addresses and verify any localhost resolution and connection stay on loopback. Disable redirects, default credentials and proxy forwarding for local requests. Treat LAN addresses as remote. Reject embedded credentials, fragments, secret query parameters and unrelated resource schemes. Never fetch a destination supplied by a document or a model. Use normal TLS verification for remote services.

A profile sends credentials only to its approved origin and permitted endpoint paths. Replacing the destination invalidates existing authorization, probes and key association. No automatic fallback from local to remote. Offline mode cancels queued transmissions and attempts to cancel in-flight ones. Explain that data already sent cannot be recalled and a disconnected provider might continue work.

## Threats and required controls

| Boundary | Failure | Design response and evidence |
| --- | --- | --- |
| Selected file → parser | Excessive expansion, malformed objects, unwanted external references | Check signatures, reject active or unsupported formats, forbid macros and external resolution. Bound compressed and expanded bytes, pages, nesting, execution time and output. Test cancellation and cleanup |
| Extracted text → model | A source tries to change instructions or request unrelated data | Treat passages as quoted evidence with scoped IDs. Enforce permissions outside prompts. No tools, file access or automatic actions. Test with an embedded instruction and an unrelated sentinel note |
| Response → interface | Invalid schema, unsupported citation, misleading answer, active markup | Validate before display. Render inert native text. Never load model-generated XAML, HTML, scripts or images. Show excerpts for human review |
| Provider → storage | Keys or student text copied into diagnostics | Use current-user DPAPI for individual secrets outside the DB. Store only an opaque reference. Omit authorization headers entirely for keyless profiles. Clear on removal and require re-entry after a failed unprotect |
| Study session → DB | Duplicate submissions or a crash during a write | Unique presentation ID, short atomic transaction, commit acknowledgement and replay tests |
| Backup → library | Unexpected paths, mixed versions, corruption or lost records | Stage and verify manifests, reject absolute paths, traversal and links. Recover to a new directory with a retained last-known-good copy |
| Repository → release | Compromised or incompatible dependency | Pin reviewed versions and CI actions, review transitive and native assets, scan advisories, test a clean build and list licenses before shipping |

Provisional parser safety limits for the pilot are 50 MiB input, 200 MiB expanded DOCX content, 1,000 PDF pages and 2 MiB per model response. Enforce actual streamed counts. Validate against test fixtures and explain how to split an oversized file. These technical safeguards do not limit the size of a student's collection. Use a restricted worker with a memory and time limit before enabling complex imports if the parser cannot be stopped safely in process.

## Data handling

- Use the current Windows user's data directory and ordinary per-user access controls. DPAPI protects saved credentials. It does not encrypt the study database, prevent access by other processes running as that user or secure a copied export. Disclose these limits before first backup or remote use.
- Keep provider secrets, source paths, prompts, generated answers, pasted text and student identifiers out of logs. Use operation type, elapsed time, coarse size, correlation ID and a safe error category. Disable EF sensitive logging. Never log raw server errors or crash dumps automatically.
- No analytics upload. Default diagnostics are local, bounded and removable. Allow preview of any diagnostic export. Use generic fixture content and synthetic model replies for tests.
- Support optional retention of originals and tutor history. Deletion must enumerate linked data and explain retained backups. Do not delete files outside the managed library.
- Keep study prompts free of hidden access to unrelated topics or exam keys. Sending an excerpt to a remote model may place it under that provider's terms. Show that choice before any transfer.

## Before distribution

Test an offline run with network observation, a mock remote endpoint using synthetic content, an attempted redirect, a restored profile on a second Windows account and interrupted migrations. Block release on unapproved transmission, exposed secrets, silent data loss or unreviewed execution of external content. Keep any eventual security advisory free of private study data.

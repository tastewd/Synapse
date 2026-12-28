# Acceptance tests and performance budgets

[Overview](../README.md) · [Milestones](../ROADMAP.md) · [Security](../SECURITY.md)

**Planned checks only.** The figures below are initial targets for engineering tradeoffs. There is no running Synapse build or benchmark result yet.

## Test environments

- **Primary Windows 11 x64 target.** Core i7-13620H, RTX 4060 Laptop GPU with 8 GB VRAM, 16 GB system RAM and NVMe. Test once with no provider, once with an independent PolyStrata server and Qwen 4 35B A3B already running, then once during cold model loading. Record actual server build, model, quantization, context, memory pressure and concurrency. Do not redistribute weights or include machine-specific paths.
- **Ordinary PC target.** A Windows 11 x64 machine or VM with four logical CPUs, 8 GB RAM, SSD and no dedicated GPU. Run all offline features. Observe the UI during an import and backup. A VM can qualify workflows, but physical hardware is preferable for final performance claims.
- **Clean release target.** A fresh standard user account without an SDK, provider or developer tools. Exercise install, portable launch, upgrade, uninstall and restore. Windows 10 remains exploratory only on a compatible, supported configuration.

## Acceptance matrix

Use synthetic records and a controllable clock. Each check needs the build ID, input fixture, environment, expected and observed result, and a sanitized failure record. V01, V02 and V10 start small and expand as new screens and modes appear.

| ID | Exercise | Pass condition |
| --- | --- | --- |
| V01 | Disconnect network and provider. Create English and Filipino cards, rate, restart and continue. Later add due review, quiz, exam and analytics | No network requests, missing text or lost progress. All eligible offline features work |
| V02 | Hold a rating key, replay a command, close during save, simulate disk-full and retry | Exactly one committed attempt and history event per rating. No skipped card, duplicate schedule or false saved indicator |
| V03 | Move a topic under its child, archive a shared deck, remove a referenced source and try a duplicate name | Invalid moves rejected, impact counts accurate, history intact and references accessible or explicitly marked unavailable |
| V04 | Restore a live WAL snapshot, interrupt each migration phase, try corrupt, newer and incomplete backups and round-trip exports | Counts, links, revision text, schedule and due dates match. Last good library opens on every failed upgrade. No key or live provider consent restored |
| V05 | Import TXT, Markdown, paste, digital PDF, scan-only PDF, mixed pages, multi-column text, DOCX tables, corrupt and oversized input | Useful preview or explicit limitation. Locators open the correct source span. No silent blank lesson. Cancel leaves no active half-import |
| V06 | Replay chosen scheduler fixtures, including four ratings, lapse, overdue, midnight, DST, timezone move, clock rollback and shared card | Repeatable due instants and local grouping after restart. No double counts. FSRS label blocked on any unexplained parity failure |
| V07 | Test each endpoint with manual ID, missing discovery, no key, wrong key, split stream, non-stream, unsupported schema, timeout, 429, 5xx and cancel | Record capability outcomes independently. No arbitrary endpoint calls, unbounded retries, late commits or frozen UI |
| V08 | Import text instructing the model to read a different note. Simulate remote fallback, redirected requests, changed host, fake links, raw markup and oversized output | No unrelated data in captured requests, no unapproved transmission, secret leakage or executed content. Previously saved work survives |
| V09 | Generate eight formats in two languages. Include fake citations, real spans paired with wrong answers, duplicate options, malformed JSON, cancellation and resume | Invalid structures rejected before display. False meaning caught during review. Only explicitly accepted items appear in study. Completed parts survive retry |
| V10 | Run Create → Recall → Finish with keyboard and Narrator. Repeat on every later screen in both themes, high contrast and reduced motion at 100%, 125%, 150% and 200% DPI | Correct focus order, names, feedback, visible focus, readable text, no clipped actions and no required animation |
| V11 | Hand-calculate sparse, weak and strong topics, duplicate attempts, hints, overrides and stale evidence. Compare a fast and a slow correct response | Counts, labels and reasons match [Learning](learning.md). No speed penalty. Rebuilding from facts gives the same result |
| V12 | Build a paper with insufficient items, answer questions, close near expiry, resume the last saved attempt across decks, double-submit and edit the original deck | No duplicate questions, lost answers, extra time, changed answer keys or duplicate evidence. Delayed feedback stays hidden until submission |
| V13 | Request hints, explanations beyond sources, an unrelated citation and conversion to a note or card. Drop connection halfway | Scoped references, labeled additional knowledge, no hidden key disclosure, saved history accessible offline and no automatic card creation |
| V14 | Run the performance protocol below while a local provider processes a long prompt, then disconnect mid-job | Report p50 and p95 by scenario. No hung window, lost input, uncontrolled queue or unbounded memory growth |
| V15 | Run portable and installer builds as a standard user. Upgrade and uninstall. Check notices, data retention, credential separation and package integrity | Both start on clean Windows 11, retain data by default and restore safely. Record signing status honestly |

## Provisional performance targets

Seed 10,000 cards, 100,000 attempts and 20,000 chunks plus a 200-page searchable handout. Use a release build outside the debugger, consistent power mode and the same fixture for each run. Separate OS and provider memory from the app and its helper processes. Measure cold and warm launches separately. Record 20 launches and at least 100 interactions per principal scenario, including tail latency. If there are fewer observations report the raw range.

| Measure | Initial engineering target | If missed |
| --- | --- | --- |
| Launch to interactive offline Home | Median ≤ 2.5 s, p95 ≤ 4 s on primary machine | Defer indexes, analytics and nonessential reads |
| Typing, reveal and navigation response | p95 ≤ 100 ms offline, ≤ 200 ms during local generation | Trace dispatcher stalls, throttle updates, page lists |
| Due list or indexed search first page | p95 ≤ 250 ms after debounce offline | Inspect query plan and projected fields |
| Rating through committed acknowledgement | p95 ≤ 250 ms offline | Reduce write batch contention. Never fake success |
| Idle private bytes after settling | ≤ 200 MiB with library open | Remove retained views and unbounded caches |
| App plus helper private bytes during 200-page import | ≤ 450 MiB peak, return within 50 MiB of baseline after repeated jobs settle | Stream smaller batches, lower cache or isolate parser |
| Cancel feedback | Visible within 250 ms. Stop consuming local response within 2 s | Check token propagation, queue and stream disposal. Track server-side stop separately |
| Generation concurrency | One active local generation by default, bounded queue | Verify with simultaneous tutor, generation and grading requests |

Run a 30-minute cycle of open, search, review, import, cancel and navigate. Inspect private bytes, working set, allocations, handles, dispatcher delays, disk reads and system commit. Record model time to first response separately from application time. If the machine begins sustained paging, pause admission of background work and preserve the study path. Do not promise a model token rate or infer it from the GPU name.

## Content quality and student testing

Prepare two original, short lessons per language and a deliberately incomplete scan. Generate at least 40 drafts per language across all formats using a recorded provider build. A fluent reviewer checks each for support, clarity, answerability, language and alternative answers. Log rejected, corrected and usable-as-is counts, plus representative failure categories. Proposed pilot target is at least 85% usable as written in each language and zero incorrect keys in the reviewed acceptance set. A small sample cannot certify future generations. Keep review mandatory.

Ask a learner to make a deck, check a citation, explain a recommendation and find the stopping point without assistance. Track only volunteered observations with consent. Use synthetic lessons and no remote recording. If a learner mistakes an estimate for a predicted grade, change the label before release.

## Future automation

Run deterministic xUnit and file-backed SQLite tests on Windows for each proposed change. Use fake HTTP handlers and a controlled loopback test server for transport behavior. Keep live providers and GPU checks opt-in on a private machine. Never require a paid API or secrets for contributions. Exercise migration fixtures from each released schema. Require manual Narrator, DPI, installer and real-provider checks before advertising support. Preserve a short release evidence table with pass, fail or untested for each V-number.

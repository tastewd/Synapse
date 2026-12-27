# Delivery plan

[Overview](README.md) · [Architecture](ARCHITECTURE.md) · [Acceptance tests](docs/validation.md)

## Decision for the owner

**Recommended next authorization — “Approve M1 only.”** This would allow the Windows foundation, a manual deck and a saved recall session. It leaves inference, parsing complex files and public distribution for separate milestones. Until the owner explicitly approves implementation, work stays in planning documents.

The earliest useful release is **M3**, when a student can run an offline review cycle, protect their work and export it. **M6** is the first AI-assisted pilot. **M10** is the complete Windows prototype. These boundaries make it possible to stop with a useful product if development time runs short.

**Concurrency assumption** · One active local generation across the app. An increase requires an explicit settings change and should follow a memory test.

## Build order

Each numbered item below is a proposed small work item. Finish one visible behavior and its tests before starting another. Effort ranges are **focused developer days**, including basic tests and review, for one developer familiar with C#. They exclude learning the stack, waiting for hardware, signing and user studies. Re-estimate after M1 and M5. No dates or automated builds are scheduled.

| Gate | Needs | Estimate | Demonstration |
| --- | --- | --- | --- |
| M0 · Plan | — | Current | Owner can inspect scope, risks and how to verify it |
| M1 · Offline recall | Approval | 4–7 | Create, rate, close and reopen |
| M2 · Safe library | M1 | 5–8 | Organize, find, archive, export and restore |
| M3 · Due reviews | M2 | 5–9 | Study across days with the network disabled |
| M4 · Source reader | M2 | 5–9 | Locate a sentence in the original lesson |
| M5 · Provider boundary | M2 | 4–8 | Switch from mock to a tested local endpoint |
| M6 · Reviewed generation | M3–M5 | 6–10 | Approve grounded cards, then disconnect and practice |
| M7 · Adaptive practice | M3, M6 | 5–9 | Explain why a concept came back |
| M8 · Practice exams | M7 | 4–8 | Resume and submit a timed exam exactly once |
| M9 · Tutor | M6, M7 | 4–7 | Ask for a hint and verify its reference |
| M10 · Release candidate | M8, M9 | 5–10 | Install, update, restore and uninstall on clean Windows |

The sequential estimate is **47–85 focused days**. Actual timing depends on the pilot results. M4 and M5 can change order. A single maintainer should finish the offline path first. Use the test IDs in [Validation](docs/validation.md) to collect evidence at every gate.

## Proposed work items

### M1 · One real session

1. Confirm the supported SDK, pin compatible tooling and record dependency reviews. Set up Windows build and tests, a native shell, theme resources, keyboard focus and an isolated test data directory.
2. Create only the schema needed for one subject, a topic, a deck, a manual Q&A revision, a session, attempts and a review log. Add a clock abstraction, writer queue and migration fixture.
3. Build Create → Recall → Reveal → Rate → Finish. Disable a pending rating, commit before advancing, and show errors with retry. Display saved history without claiming a due date yet.
4. Validate English and Filipino, restart, double-submit, disk error, keyboard navigation and no outbound traffic. **Pass V01, V02 and the M1 subset of V10.** No AI settings, PDF reader, package publishing or placeholder dashboards.

### M2 · Own the library

1. Add nested topics, moves, notes, tags, deck membership, paged search and archive impact previews. Test duplicates and cycles.
2. Implement versioned export, consistent backup, pre-migration recovery, restore preview and rollback. Require recoverability before accepting real study data.
3. Add pasted text, TXT and Markdown, stable source versions and links to manual items. **Pass V03, V04 and text cases of V05.**

### M3 · Dependable review

1. Compare a pinned FSRS candidate to reference cases. If blocked, ship only the explicitly labeled basic schedule described in [Learning](docs/learning.md).
2. Implement daily preferences, overdue handling, reminders inside Home, quick sessions, deck settings, schedule history and resume. Add existing-question multiple choice and exact written practice.
3. Replay fixtures across midnight, missing days and clock changes. **Pass V06 and offline V01 with the provider absent.** Record the actual scheduler chosen.

### M4 · Documents with inspectable evidence

1. Qualify PDF and DOCX dependencies with synthetic samples. Add bounded parsing, extraction previews, page and heading locators, scan warnings and cancel.
2. Index immutable chunks, show failed ranges, deduplicate repeat imports and handle revisions. **Pass V05, including mixed scanned and digital pages.** Defer OCR, PowerPoint and images.

### M5 · A provider can fail safely

1. Exercise mock fixtures first. Add profile editor, endpoint policy, current-user secret storage, manual model ID and capability checks.
2. Add compatible HTTP transport, bounded queue, cancellation and local-only mode. Record one real PolyStrata/Qwen run on the target machine if available.
3. **Pass V07 and provider isolation in V08.** A mock pass alone permits internal development only. Keep untested profiles marked unverified.

### M6 · Import to study

1. Plan concept and chunk selection, output budgets and versioned task templates. Start with Q&A and definitions, then cover all eight forms.
2. Validate drafts, reject unsupported references and ambiguous choices, flag duplicates, allow edit, discard and explicit acceptance. Resume by completed chunk.
3. **Pass V08 and V09.** Pilot with one English and one Filipino lesson, then turn the provider off and repeat M3. Keep manual study available even if the quality gate fails.

### M7 · Evidence and mixed practice

1. Implement overrides and evidence eligibility before computing any estimate. Add interleaving, weak-topic practice and optional targeted drafts.
2. Build Home goals, historical charts, topic coverage and explanations for item selection. **Pass V11.** Compare displayed values to hand-calculated cases and request student feedback on labels.

### M8 · Examination loop

1. Build a blueprint from approved questions with a shortage preview. Freeze question revisions, option order and timing rules.
2. Add flags, navigation, autosave, resume, confirmation, scoring, per-topic feedback and follow-up practice. **Pass V12.** A submitted exam must survive edits to the library.

### M9 · Tutor with boundaries

1. Add scope selection, level and language preferences, hint-first responses and separate source-backed and additional explanations.
2. Test untrusted text, insufficient sources, cancellations and conversion into editable notes or card drafts. **Pass V13.** Keep the tutor outside delayed-feedback exams.

### M10 · Windows release rehearsal

1. Complete themes, DPI, Narrator, compact layouts, cold-start and memory measurements. Re-run the full offline, migration and provider test set.
2. Produce a Windows x64 portable folder ZIP and a per-user installer. Test upgrades and rollback. Document runtime patching, data locations and unsigned-build warnings if applicable.
3. Review license, notices, privacy, original branding and dependency inventory. Publish only after owner authorization. **Pass V01–V15** with exceptions documented and resolved before claiming support.

## Priority if the project slips

Keep data recovery, deterministic grading, offline operation, accessibility and cancellation. Cut automatic model discovery conveniences, advanced charts, richer document layouts and optional AI grading first. Never cut source review to save a generation step. Provider-specific adapters require a demonstrated incompatibility. Other operating systems, cloud sync, social features, model training, OCR and vector search stay outside this prototype.

## Review rhythm

For each work item, write the user-visible outcome, a failing case, the data affected, and the smallest change that passes. Attach test evidence and a rollback note. Use synthetic examples in GitHub issues. A failed gate reopens that work item. Keep a short record of the last passing gate so work can resume after a break.

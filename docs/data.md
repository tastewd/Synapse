# Data model and recovery

[Overview](../README.md) · [Architecture](../ARCHITECTURE.md) · [Learning rules](learning.md) · [Privacy](../SECURITY.md)

## Storage contract

Store the active library under `%LOCALAPPDATA%\Synapse\Libraries\<library-id>\`. Keep the SQLite file, managed source copies, staging and recovery marker in separate paths there. Keep backups in a sibling Backups directory or a location chosen by the student. Keep credentials in a separate protected user store. The portable app uses these same data locations by default. Moving its executable does not move the library.

Use a single local profile initially. Use stable application-generated IDs for exported records. Use integer UTC timestamps in milliseconds for instants, local calendar dates for study-day grouping, and save the zone and cutoff used for historical events. Preserve the original text and maintain separate normalized search keys. Use application-managed integer versions for optimistic concurrency. Enable foreign keys for every connection. Write facts once and treat indexes, summaries and caches as rebuildable.

## Relationships

This diagram shows the central path. A card gives a question a scheduling identity. Several decks may share it. An exam can also use a question that has never been a flashcard.

```mermaid
erDiagram
    SUBJECT ||--o{ TOPIC : contains
    TOPIC |o--o{ TOPIC : parentOf
    TOPIC ||--o{ QUESTION : groups
    QUESTION ||--|{ QUESTION_REVISION : versions
    QUESTION ||--o| FLASHCARD : schedules
    FLASHCARD ||--o| REVIEW_SCHEDULE : has
    FLASHCARD ||--o{ REVIEW_HISTORY : records
    QUESTION_REVISION ||--o{ CITATION : cites
    DOCUMENT_CHUNK ||--o{ CITATION : supports
    SOURCE_VERSION ||--o{ DOCUMENT_CHUNK : contains
    SOURCE_DOCUMENT ||--|{ SOURCE_VERSION : versions
    QUESTION_REVISION ||--o{ STUDY_ATTEMPT : presentedAs
    STUDY_SESSION ||--o{ STUDY_ATTEMPT : records
    QUESTION_REVISION ||--o{ EXAMINATION_ITEM : freezes
    EXAMINATION ||--o{ EXAMINATION_ITEM : includes
    EXAMINATION ||--o{ EXAMINATION_ATTEMPT : receives
```

## Logical schema

Every entity has a primary key. A pair or tuple marked unique on a pure join can serve as its primary key. Foreign keys are required unless marked optional. A revision carries the exact wording seen by the student. Tables are added incrementally as their features arrive.

| Records | Important fields and constraints |
| --- | --- |
| Subject, Topic | Subject has display name, normalized key and archive time. Topic belongs to a subject, with optional parent in that same subject, sort key and name. Unique active names among siblings, separate index for roots with null parent. Composite parent and subject FK plus cycle check on moves |
| Note, NoteRevision | Note belongs to a topic. Revision stores text, language, optional originating tutor message and revision number unique per note. Save edits with expected version |
| SourceDocument, SourceVersion | Document belongs to a subject with title, format and status. Version has content digest, optional managed file reference, import time, parser version and text quality. Unique document and version number. Detect repeated bytes before copying |
| DocumentChunk, ChunkTopic | Chunk belongs to a version with unique ordinal, heading path, nullable page range, paragraph or character bounds, text and text digest. ChunkTopic relates a chunk to one or more topics within the same subject |
| Deck, DeckCard, Tag, QuestionTag | Deck belongs to a subject. Unique deck-card pair with order. Unique normalized tag name, unique question-tag pair. Disallow cross-subject deck links. Each card has one scheduling policy even if it appears in multiple decks |
| Question, QuestionRevision | Question has one primary topic, lifecycle state and current revision. Revision has unique question and sequence, prompt, canonical answer, explanation, form, difficulty, language, objective, provenance and optional generation ID. Verify current revision belongs to this question |
| AcceptedAnswer, AnswerOption | Both reference a revision. Unique normalized alternative per revision. Option has stable ID, text, position and correct flag. Enforce unique positions and option text. Validate exactly one correct option for single-choice forms at acceptance |
| Citation | Revision, chunk, start and end within that chunk plus excerpt digest. Unique revision, chunk and span. Validate bounds and match to supplied evidence. AI source-grounded revisions require at least one valid link |
| Flashcard, SchedulePolicy | Unique question per flashcard, optional owning deck for preferences, suspension state. Immutable policy versions store engine name, parameters, daily defaults and optional deck override. A removed owning deck falls back to library policy explicitly |
| StudySession, SessionItem | Mode, selection snapshot, local study day, start, end, status and cursor. SessionItem freezes position, question revision and presentation ID. Each retry gets its own presentation, linked to the first |
| StudyAttempt, GradeDecision | Unique presentation ID referencing SessionItem, revision, topic at attempt, response, answer time, outcome, hints, first try and grading method. GradeDecision appends decisions by attempt and sequence with prior decision, actor and optional reason. No overwrite of an original mark |
| ReviewHistory, ReviewSchedule | History has unique event ID, card, optional unique rated attempt, event type, review time, optional 1–4 rating, elapsed time, previous and resulting interval, due time, engine and policy version. Schedule keyed by card stores next due, phase, last event, version and nullable engine-specific stability, difficulty and state |
| TopicMastery | Derived by topic, model version and as-of day. Include eligible counts, distinct items, sessions, last success, evidence watermark and label. Invalidate when decisions change. Rebuild from facts |
| Examination, ExaminationItem | Exam stores title, topic scope, language, blueprint, optional scheduled time, timer duration, feedback rule and AI provenance. Frozen items link a revision, topic at assembly, points and position. Unique exam and position |
| ExaminationAttempt, ExamResponse | Attempt has exam, start, optional deadline, latest saved position, status and final submission ID. One response per attempt and item, with option order, selected IDs or text, flag and version. Enforce membership in the same exam. Each exam attempt has a unique StudySession. Finalization maps each response to one SessionItem and StudyAttempt in that session. Duplicate submits return the existing report |
| TutorConversation, TutorMessage, MessageCitation | Conversation has scope, language, level and retention setting. Messages have author, order and validated text. Links to chunks use the same bounds checks as cards. Persist only if history is enabled |
| ProviderConfiguration, ProviderCapability | Profile has label, allowed base URI, model, limits, temperature, timeouts, concurrency and opaque credential reference. One observation per profile, model, server version and capability with time, state and optional manual preference |
| ApplicationSettings | Typed local preferences for appearance, motion, goals, timezone, study day, network mode, backup and retention. Never store keys or authorization headers |
| ImportJob, GenerationJob, JobPart, Draft | Job stores status, immutable inputs, target language, options, template and schema versions, model and request identity. Unique job and part ordinal with progress and last safe error. Validated draft stores candidate fields, citations and reviewer state. Unique acceptance link prevents duplicate promotion |

Use normalized child tables for facts queried individually. Reserve versioned JSON for immutable parameters, small request settings, scheduler-specific state and validated temporary draft envelopes. Enforce positive intervals where scheduled, valid ranges, known statuses, nonblank prompts and end times at or after start. Constrain single correct options and cross-row invariants within the accepting transaction. Reject invalid imports with a readable reason.

## Queries, transactions and deletion

- Index topic by subject, parent and order. Index active names, version digests, chunk version and ordinal, citation chunk, deck membership in both directions, active schedules by due time and card ID, and history by card and time.
- Index attempts by topic and time, session and position, exams by status and deadline, messages by conversation and order, and jobs by status and updated time. Index dependent foreign keys used for impact previews. Check query plans on realistic fixtures before adding more.
- Start with indexed titles and tags. If supported by the chosen SQLite build, use a rebuildable FTS5 index over chunk text, notes and approved prompts. Bind search inputs and restrict query syntax. Keep a paged fallback and verify bilingual matching.
- Autosave notes after a short idle delay and flush before navigation. Persist ratings, submitted answers and flags immediately. Queue writes in order. A visible saved indicator follows commit only. Never report a failed save as complete.
- Archive by default. Preview counts of topics, documents, cards, questions, scheduled reviews, attempts, exam links and notes before destructive actions. Archive excludes items from future selection while keeping historical views. A card still in another active deck stays available.
- Restrict deletion of referenced revisions, chunks, topics and immutable evidence. Cascade only owned disposable rows such as tag joins, draft options and cache entries. Removing a deck unlinks its memberships. An archived source remains available for old citations.
- Offer explicit permanent removal with a dependency preview, optional export and confirmation. Allow retaining independent content only after explicitly detaching it into a new manual revision and marking unavailable sources. For full erasure remove affected dependent copies, evidence, messages and cached outputs in the confirmed scope, then rebuild summaries. Explain that older backups and exports may still contain the data. Never remove the student's original file.

## Crash, upgrade and restore procedure

1. **Stage imports.** Work under a temporary ID. Copy only the selected input if retention is enabled. Verify size and digest, move the immutable file into place, then commit its manifest. A crash can leave an orphan. Reconcile against current and pending manifests at startup and quarantine mismatches. Mark incomplete jobs resumable.
2. **Take a consistent snapshot.** Coordinate file retention with the writer. Use the SQLite online backup API and a manifest for exactly the referenced immutable files. Include schema version, export version, timestamp, row counts and file digests. No secrets, logs, transient caches or absolute machine paths. Verify a temporary snapshot before marking complete. Keep the previous good copy.
3. **Upgrade a copy.** Block competing writers. Require space for the original, snapshot and working copy. Apply ordered EF migrations to a staged library. Test table rebuilds, indexes, foreign keys, integrity, counts, selected histories and due dates. Refuse unknown newer schemas. On failure leave the original active and offer diagnostics or read-only export. Never reset an abandoned migration lock without checking ownership and recovery state.
4. **Restore deliberately.** Validate manifest, sizes, paths, hashes and schema in isolation. Reject traversal, unexpected links and unsupported formats. Show date, contents and replacement impact. Back up the current library before switching. Close connections, checkpoint and isolate WAL sidecars. Switch the active library pointer to the verified directory using a recoverable replace with a last-good marker.
5. **Reopen and confirm.** Run a read and write smoke check. If interrupted, choose the last verified complete library using the marker and retain both copies for recovery. Restored providers start disabled and must be reconnected. Explain missing originals if the student retained only extracted text.

Offer versioned UTF-8 JSON for relationships, history, revisions and provenance, CSV for cards and attempts with safe spreadsheet escaping, and Markdown for notes. Label exports as readable copies. A complete backup is the recovery format. Explain that local backups on the same disk cannot protect against disk loss.

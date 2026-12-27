# Documents, AI and the tutor

[Overview](../README.md) · [Security](../SECURITY.md) · [Provider tests](validation.md) · [Data model](data.md)

## From a lesson to a verifiable draft

1. **Select and inspect.** Permit pasted text, plain text, Markdown, PDF and DOCX. Verify file type, size, text encoding and parser limits. Reject unsupported, locked or damaged inputs with a reason. Treat all content as untrusted. Importing does not contact a model.
2. **Extract locally.** Preserve Unicode, page boundaries, headings, paragraphs, lists, table labels, units, equations and negations where possible. Normalize line endings and remove clearly repeated decorations only in a derived view. Retain a mapping to the original extracted text. Show the preview before generation.
3. **Detect gaps.** Flag blank, sparse or garbled pages for review. A PDF with no usable text gets “No readable text found. This file may be scanned. Paste text or import a searchable copy.” Do not claim certainty about scans. Permit partial extraction with an explicit page list. DOCX follows headings and paragraph ordinals. Do not invent page numbers for reflowable text.
4. **Partition.** Split on heading boundaries, then paragraphs and sentences. Start around 500–900 estimated tokens per chunk with up to one sentence of overlap. Split an oversized block with explicit bounds. Keep table headers with rows. Preserve the source version, locator, offsets, overlap and digest for every chunk. Deduplicate overlapping passages when retrieving or counting coverage.
5. **Choose concepts.** Start with headings, user-selected objectives, named terms and text search. An optional model may propose concept labels linked to valid chunks. The student approves topic assignments. Restrict retrieval to chosen sources and versions before ranking. Diversify across sections. No embedding model is required.
6. **Generate in batches.** Show scope, endpoint, requested language and count. Check the context budget for each request. Plan small batches, normally three to five items, with a measurable stop condition. Save valid work per completed batch. A shortage produces a count and reason. No open-ended retries.
7. **Review and accept.** Validate form, evidence and policy before showing a draft beside its excerpt. Edit, reject, merge a duplicate or accept. Store the accepted revision and links together. A changed source is a new version. Older references either open the original excerpt or state why it is unavailable.

**Example.** A handout says “Plants take in carbon dioxide and release oxygen during photosynthesis.” The generated answer “oxygen” to “Which gas enters the plant during photosynthesis?” can pass a span check. Show the full sentence beside that answer. A reviewer should reject it or correct the answer to “carbon dioxide.” Exact source matching proves the sentence exists. It cannot establish that the model understood it.

## Provider contract

Use a profile-driven compatible adapter first. Configure display name, base URL including any version prefix, optional credential reference, model ID, context limit, maximum output, temperature, timeouts, concurrency and capability overrides. A standard compatible server should require settings only. A server with a different wire protocol may need a separately reviewed adapter. No downloaded plugin code.

| Operation | Expected outcome | Safe fallback |
| --- | --- | --- |
| Test connection | User-initiated, bounded probe with no student content. Distinguish reachable, authorized and ready | Show actionable endpoint, authentication or model-loading error |
| Discover and select | Optional model list and a verified selection. A minimal generation test needs clear user intent if it may cost money | Manual ID when discovery is missing or blocked |
| Generate text | Ordinary chat request with supported parameters only | On incompatible chat, stop and preserve offline use |
| Stream | Parse bounded event frames including split Unicode and partial lines. Expose validated units only | Use a complete response if streaming is unsupported |
| Produce structured results | Prefer schema constraints, then JSON mode, then plain text with strict local validation | Quarantine invalid output in memory and offer a bounded retry |
| Count context | Use verified tokenizer or server count when available | Conservative estimate with margin and smaller chunks |
| Cancel and report | Stop reading, release resources and ignore late results. Distinguish local cancellation from acknowledged server stop | Show that external work may continue and never auto-resubmit |

Record **unknown**, **supported**, **unsupported** or **temporarily failed** per capability, endpoint, model and server build. Record when the result was observed and whether a user override is active. An override cannot bypass security or validation. Invalidate stale results when identity changes. A successful model listing proves neither generation nor schema support. Optional routes returning 404 need not disable working chat.

### Compatibility matrix to verify

| Target | First experiment | Specific uncertainty |
| --- | --- | --- |
| Deterministic mock | Offline fixtures for text, streams, errors, bad JSON and delays | Must allow reproducible cancellation and late completion |
| PolyStrata with external Qwen 4 35B A3B | One local request, manual ID, then a bilingual grounded batch | Cold start, actual model alias, context reporting, streaming and cancellation on the installed build |
| Strata | Repeat the same suite on a separately identified version | Never inherit PolyStrata capabilities |
| RustingStrata | Use the endpoint displayed by that server, then test optional routes separately | Model listing, stop behavior and structured mode |
| llama.cpp server | Check model readiness and a small non-streamed reply | Loading state, template support and schema behavior |
| LM Studio | List models if available, choose one and test chat | Loaded model identity and structured output support |
| Ollama | Test compatible chat first | Local versus hosted model choice, context configuration and optional fields |
| Other compatible local or cloud API | Require explicit profile and remote consent where applicable | Authentication, cost, rate limits, retention and dialect |

All entries are planned tests. No real server has been certified. Store test date, build, model, feature-specific outcome and sanitized diagnostics. Never infer compatibility from the family name. Do not auto-scan ports, start servers, download models or silently fall back to a cloud service.

## Request lifecycle

The application owns the task, versioned template, allowed source IDs, output contract and budget. The provider receives only the selected text, task settings and required conversation context. No database handles, file paths, tools, clipboard, system commands, external fetches or permission decisions.

**Working budget** equals the effective context limit minus reserved output, fixed instructions, schema, question, retained history and a safety margin. Use the smaller of a verified server limit and the configured limit. For an 8,192-token window, reserve 1,024 output, 1,200 for instructions and schema, 600 for question and history, and 820 safety. That leaves **4,548 tokens** for sources including delimiters and locators. Count those overheads again after assembly. A reported 256K window is never a reason to fill it.

Without an accurate counter, use a conservative UTF-8 byte estimate, a larger reserve and a small trial. Never promise an exact fit from a character ratio. If the budget is nonpositive, trim old history, reduce the batch or ask for a changed limit. Keep instructions, the question and evidence boundaries intact. On context overflow, shrink once within the same attempt limit.

| Stage | Rule |
| --- | --- |
| Plan | Assign request ID, task, source versions, template and schema version, provider fingerprint and cancellation scope |
| Queue | One active local generation across all local profiles by default, at most eight waiting job IDs. Allow explicit overrides after profiling. Give interactive work the next slot without starving background jobs |
| Send | Suggested initial limits are 5 seconds to connect, 120 seconds to first output, 60 seconds idle and 5 minutes overall per batch. Allow tuning for cold starts. Use bounded response size and memory |
| Validate | Enforce maximum depth, lengths, allowed fields, unique property names, types, enums, count, language review, citation membership, span match and form invariants. Never execute markup or follow model-provided URLs |
| Recover | At most two total generation attempts per batch. A local transient failure or invalid item may consume the single retry. Retry only failed entries, using compact validation errors. Respect Retry-After within the time budget. Never retry cancellation, authentication failure or uncertain billable work without consent |
| Commit | Recheck that the job is active and the source version matches, then save validated drafts and the checkpoint atomically. Never insert raw failed text into the library or logs |
| Resume | After restart offer explicit resume of incomplete parts. Recheck provider, budget and scope. Discard late results belonging to an old job generation |

Use a short-lived, bounded per-library cache of validated draft results only when requested. Key by task, template, schema, model, provider, parameters, language, source versions, chunk digests and objective. Invalidate on changes, deletion or explicit regenerate. Do not cache grading, secrets or tutor turns across conversations. Send no library data as part of a connection test.

## Educational output contracts

A card candidate carries a form, prompt, correct answer, optional alternatives, explanation, difficulty estimate, proposed topic, objective, language, options if applicable and at least one allowed source span for grounded generation. The application stamps model, profile, template, schema, timestamp and review status. Treat model difficulty as an estimate.

| Form | Acceptance check |
| --- | --- |
| Question and answer | One clear retrieval target with a supported answer |
| Definition | Term and meaning are distinct and the prompt does not reveal the definition |
| Fill in the blank | One unambiguous blank and reviewed acceptable completions |
| True or false | One testable assertion and a correction when false |
| Multiple choice | Distinct plausible choices, stable IDs and exactly one supported key |
| Concept explanation | Explicit required ideas and an editable rubric |
| Comparison | Two named concepts and an explicit comparison dimension |
| Application | Enough facts to solve the scenario and a reasoned answer |

Compare normalized prompt and answer keys within topic and language. Flag similar wording using token overlap for human review. Do not merge concepts automatically. Reject unknown references, repeated options and missing answers. Partial success displays accepted draft count, discarded count, reasons and remaining work. Free-form answers require a rubric or self-review.

## Tutor boundaries

Offer Explain, Simplify, Example, Compare, Guide me, Explain my mistake, Summarize selected notes and Create practice. Start from the selected topic, level and language. Give a guiding question or hint before a solution unless the student explicitly asks to reveal it. Offer smaller hints without requiring a prolonged chat.

Separate **From your materials** with verified excerpt links from **Additional model explanation**. When sources are insufficient, state what is missing and offer a narrower selection or an explicitly labeled general explanation. The tutor cannot access hidden exam keys or unrelated notes. For structured output, buffer until complete. For prose, release only complete, bounded, validated sections with their references. If the adapter cannot frame them safely, display progress until final validation. Never expose internal reasoning streams.

Save a useful explanation as an editable note or send a proposed card through the same draft inbox. Preserve provenance and source links. History is local and optional. When disconnected, retain access to saved turns and allow copying to notes. No tutor call is required to study.

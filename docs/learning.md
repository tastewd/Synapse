# Learning rules

[Overview](../README.md) · [Evidence storage](data.md) · [Validation](validation.md)

## Three questions with different answers

| Student question | Source of truth | What it cannot tell us |
| --- | --- | --- |
| When should I see this card again? | A review rating, its history and a versioned schedule | Whether the whole topic is understood |
| How did I do on this question? | The frozen key, a grading rule and any recorded correction | How I will do on an official exam |
| What should I practice next? | Recent independent attempts, recurring mistakes, coverage and due items | A precise probability of future success |

Keep these separate. A student can honestly rate a familiar card Easy and still miss an application question. The next session should offer a different example. It should never rewrite the earlier rating.

## Practice and feedback

| Mode | Student action | Evidence |
| --- | --- | --- |
| Recall | Attempt silently, reveal, then rate Again, Hard, Good or Easy | Explicit rating changes that card's schedule. Self-report is separate from scored accuracy |
| Multiple choice | Choose one stable option ID before reveal | Compare with the frozen answer ID. Show the reason and any reviewed misconception note |
| Written | Type a response or choose to reveal | Match approved short answers deterministically. Free explanations use a rubric or remain pending |
| Mixed | Alternate question types and topics where available | Preserve the original grading method and prevent immediate duplicates |
| Weakness review | Work on repeated errors with new examples | Prioritize missing concepts with sufficient evidence and explain the selection |
| Quick review | Specify minutes or a number of items | Estimate a finite count, prioritize due items and finish with remaining work visible |

For short text, apply Unicode NFC, trim and collapse whitespace. Use case folding only when the question allows it. Preserve diacritics, negation, punctuation with meaning, signs and units. “CO₂” and “CO2” match only when approved as alternatives. A numeric item needs an explicit unit rule, accepted decimal format and tolerance. An unsupported expression goes to review. Never evaluate typed expressions as code.

AI semantic evaluation is opt-in. Show a rubric, evidence, missing ideas, uncertainty and a suggested result. Offer Accept, Correct and Leave ungraded. Preserve the original response and every decision. A student override updates the report and rebuilds affected summaries. Only an independently verified correction to a deterministic key can enter the objective series. Show self-marked, AI-assisted and disputed results separately. No silent change to a recall event.

## Scheduling

First evaluate a maintained, suitably licensed FSRS implementation against a pinned reference and fixed review traces. Compare new, same-day, lapse, long-gap and rescheduled states including due times with fuzz disabled. Store the exact algorithm and package versions, parameters, state, review times and outputs. Never recompute earlier schedules with new defaults at startup. See the [qualification decision](decisions.md).

If qualification fails, name the fallback **Basic intervals v1**. The following is a testable product proposal with no FSRS compatibility or retention claim.

| Rating | First scheduled review | Later reviews based on the previous scheduled interval |
| --- | --- | --- |
| Again | 10 minutes | Reset to 10 minutes |
| Hard | 1 day | Greater of 1 day and the prior interval in days multiplied by 1.2, rounded up |
| Good | 2 days | Greater of 2 days and twice the prior interval in days, rounded up |
| Easy | 4 days | Greater of 4 days and three times the prior interval in days, rounded up |

For Basic v1, use elapsed UTC durations from the committed review, with a day defined as 24 hours. Cap the interval at 365 days. A 10-minute step counts as a fraction of a day. A Good after a 2-day interval is due in 4 days. Again after that schedules 10 minutes, even if overdue. Explicit postponement records its own event and preserves the baseline interval. A changed engine requires preview and an explicit migration choice. Preserve the old history and allow rollback.

Daily preferences group work by the chosen timezone and day boundary, initially local midnight. Keep due instants unchanged through timezone changes. Separate overdue, due now and due later today. Respect per-deck new-card and review preferences with a voluntary Show more action. Limits manage workload and never delete, mark correct or silently move unseen items. A shared card is counted once. Cap same-session relearning repetitions and let a student finish before a ten-minute retry.

## Explainable mastery proposal

Use the following initial heuristic to test usefulness. The thresholds require evaluation with learners.

1. Select the latest 20 eligible attempts per primary topic in the last 30 study days. Take the first unassisted response for each underlying question per study day. Consolidate repeated presentations before applying the window limit. Include submitted objective exam answers once.
2. Exclude hints, revealed solutions, ungraded responses, unresolved disputes, repeated retries, timeouts without an answer and AI-only marks. Keep these events visible in the history. Self-ratings and duration do not enter the accuracy numerator or denominator.
3. Require at least five eligible responses, three distinct questions and two sessions. Below any minimum show **Building evidence**, with the counts still needed. Older results remain visible separately.
4. Show correct out of eligible. Below 60% suggests **Needs practice**, 60% to below 80% suggests **Developing**, and 80% or more suggests **Strong on tested items**. Require successful attempts on two distinct days for Strong. Otherwise show **Developing · revisit another day**. Display last success, difficulty mix and coverage alongside the label.
5. Track question types, difficulty, gaps, mistakes and recall ratings for selection, without hidden score multipliers. Label narrow coverage explicitly. Aggregate parent topics from distinct underlying attempts, never an average of child percentages. Rebuild after a correction, date change or deletion.

| Example | Student-facing outcome |
| --- | --- |
| 0 of 2 correct | Building evidence · two responses so far |
| 2 of 5 across four questions in two sessions | Needs practice · review the three misses |
| 4 of 5 across four questions, with successes on two days | Strong on tested items · 4 of 5 |
| 5 of 5 on one question across five days | Building evidence · try different questions |
| Correct after a hint | Assisted practice · shown separately |

## Selecting the next session

Use a finite plan. For a time-based session, start with 45 seconds per item and allow the student to change the count. Later use the student's typical pace for time planning only. Choose oldest due first, then repeated misses, then untested concepts within the new-item preference. For mixed practice, try two due items, one weakness item and one coverage item per group of four. Fill empty slots from remaining eligible items. Prefer a different topic or format from the previous item when it will not hide urgent reviews. Break ties by stable ID. Do not repeat the same underlying question except an explicit relearning step.

Attach a reason such as “Due yesterday” or “Missed in two sessions.” When no relevant questions exist, offer manual creation or a targeted generation request requiring review. Check improvement with a later independent question on that concept. Do not count the model generating a new example as progress.

## Practice examinations

- Pick subject, topics or sources, count, difficulty mix, formats, language, optional timer and immediate or delayed feedback. Preview available unique questions in each category. When short, offer fewer items, revised filters or reviewed generation. No silent duplicates or invented keys.
- Freeze approved revisions and order, language, points and feedback policy. Mark generated papers **AI-generated practice · unofficial**. Start only after the student confirms. Persist a UTC deadline and use a monotonic countdown while running. Time continues through closure. On resume reconcile the saved deadline, flag suspicious clock changes and disclose the resolution. No silent time extension.
- Save answers and flags before navigation. Allow jumping and revisiting. Show unanswered and flagged counts before voluntary submission. At expiry lock inputs, save accepted responses and finalize once under the announced rule. If a write fails, preserve work and retry finalization without starting a new paper.
- Score objective questions locally. Default to one point per item, zero for wrong or blank and no negative marking. Report provisional points, pending count and total possible while rubric items await review. For a ten-item paper with six correct, two wrong, one blank and one pending, show “6 points earned · 1 pending · 10 possible.” Keep blank items distinct from attempted mistakes in topic evidence.
- In delayed mode hide keys, tutor access within the exam and explanations until submission. Immediate feedback locks a graded answer after reveal. The report includes correct answers, missed items, explanations, per-topic counts, disputed marks and a finite follow-up set. Exam answers never implicitly rate a flashcard.

## Analytics definitions

Display distinct cards reviewed, cards due, review ratings over time, scored accuracy with denominator, exam history, frequent mistakes and recent sessions. Define “learned” conservatively as cards with Good or Easy on two different study days and label the definition. Report source coverage as unique eligible chunks with a cited approved question divided by eligible extracted chunks. Show tested coverage separately using attempted questions. List unavailable pages separately. A question linked to several chunks counts each once. These are coverage measures, never proof of comprehension.

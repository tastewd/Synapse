# Product and interaction design

[Overview](../README.md) · [Delivery plan](../ROADMAP.md) · [Learning rules](learning.md)

## Design around the next useful action

Open Study directly on a question. Keep the prompt, possible answers and reveal action in one reading column. A new library starts empty and makes deck creation the first action.

The visual anchor is a quiet reading surface. Keep a compact navigation rail on the left, a title and provider status above the content, and one prominent action near the current task. On wide windows, show source evidence to the right of a draft. On narrow windows, open the same evidence in a keyboard-reachable panel and restore focus when it closes.

| Destination | Main task | Key states and behavior |
| --- | --- | --- |
| Home | Create or continue a deck | Show the current deck, daily goal, active decks and recent materials. Allow zero active decks |
| Library | Organize and locate a lesson | Subject tree, topic and subtopic moves, notes editor, source versions, decks, search, tags, archive, export and restore. Show dependent item counts before removal |
| Flashcards | Create, review and maintain items | Deck selector, new manual card, filtered list, edit, delete, tag, bulk archive and a separate draft inbox. Compare a draft with its source before acceptance |
| Study | Practice with a clear end | Start directly on a card. Choose, type or reveal in place. Offer a retry for missed cards at the end |
| AI Tutor | Understand the active topic | Choose source scope, level, language and hint depth. Offline shows saved conversations and a link to study the topic manually |
| Examinations | Plan and attempt practice papers | Upcoming dates, blueprint, available count, flags, optional clock, resume, submitted answers and follow-up practice |
| Analytics | Understand progress | Show seven local days of review counts, scored answers, active days and an optional history list |
| Settings | Control the experience and data | Theme, motion, language, daily goal, providers, network policy, storage, export, backup and restore |

Introduce destinations as features become usable. No dead sidebar links. Keep connection status discreet and explicit with text such as **AI off**, **Local · ready**, **Remote · approval needed** or **Unavailable**. Display when a status was last checked. Offer a manual check. The status never blocks Home.

## Three design walkthroughs

**A first manual review.** Create Science → Biology → Photosynthesis. Create a deck and type “Anong gas ang kinukuha ng halaman sa hangin para sa photosynthesis?” Accept “carbon dioxide” and “CO₂”. Choose a suggested answer, type a response or press Space to reveal the back. A revealed card offers Practice again and Got it. Neither counts toward accuracy.

**A lesson with imperfect extraction.** Drop a handout onto Library. Preview page boundaries and warnings. A three-page document with one image-only page shows “Text found on 2 of 3 pages. Page 2 needs OCR.” Choose pages 1 and 3, a topic, language and five questions. The first draft displays its excerpt alongside the answer. Edit a misleading explanation, discard a duplicate, approve three and leave one for later. If the server disconnects, approved cards are available immediately and the outstanding job shows its last completed page.

**A short review after a missed week.** Open Study to see the first scheduled question. Leave with End session when time is up. Completed attempts stay saved and the daily goal never blocks another review.

## Visual and accessibility specification

| Element | Starting proposal | Verification |
| --- | --- | --- |
| Typography | Segoe UI Variable with Segoe UI fallback. 14–16 device-independent pixels for controls, 18–20 for reading, 24–30 for questions. Aim for 55–75 characters per line | Long Filipino text, subscripts, 200% scaling and system text changes |
| Color | Light canvas #F7F8FC, surface #FFFFFF, ink #172033, action #5036B8 with white text. Dark canvas #10131B, surface #191E2B, ink #F3F5FB, action #B9ACFF with dark ink | Verify normal text at 4.5 to 1, large text and meaningful UI edges at 3 to 1. Respect Windows contrast themes. Never use color alone |
| Layout | Multiples of 4 for spacing, 16–24 panel padding, 8 corner radius and a 216-wide sidebar that collapses to labeled navigation on demand | Resize down to 800 × 560 effective pixels, allow scrolling at smaller sizes. Preserve primary actions and focus |
| Motion | Short opacity transitions up to 150 ms, no card-spin requirement | System or in-app reduced motion disables transitions. No pulsing reminders |
| Input | Native controls, persistent focus cues, edit-safe shortcuts, predictable tab order, accessible names, headings and status announcements | Keyboard-only run and Narrator checks. Esc closes a panel without losing a draft. Ctrl+K focuses library search |

Use a single reading column for questions. Keep difficulty and timestamps out of the recall area until reveal. Label feedback **Correct**, **Try again** or **Needs review** with text, a reason and an optional explanation. Announce save failures without moving focus unexpectedly. Avoid reading out the timer every second. Test per-monitor DPI changes with the window open.

## Language and control

Store Unicode, retain the original spelling and language tag, and distinguish study language from interface language. M1 must accept English, Filipino and mixed-language manual content. Prepare UI strings as resources from the start. Full interface translation is a separate localization task. If a provider responds in the wrong language, flag the draft and offer edit or retry. Never silently translate an official term or alter a cited excerpt.

Analytics should answer “What should I practice next?” with a count and a reason. Example wording is “Cellular respiration · 2 correct out of 5 across two sessions. Review the difference between oxygen and carbon dioxide.” Each recommendation opens the supporting attempts and can be dismissed.

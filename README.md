# Synapse

**A local-first study app for Windows 11.** Turn a lesson into practice you can take with you, even after you shut down the model.

> **Planning only · 27 December 2026**
>
> This repository contains the development plan. There is no application build or tested integration yet. Implementation requires the project owner's explicit approval. Apache-2.0 is the proposed license, pending owner confirmation before a software release.

## The first five minutes

A student opens Science, creates a Photosynthesis deck and writes a question in Filipino. They try it from memory, reveal the answer, rate it **Hard**, and close the app. Tomorrow the answer, rating and next review are still there. The student never connects a model.

Later they can import a handout, select a section, and ask a local model for five more questions. Each draft appears beside its evidence. If the model confuses oxygen with carbon dioxide, the student can correct or discard the card before it reaches the deck. The review session works with the server switched off.

That first offline session is the first build target. Everything else builds on evidence that it survives a restart.

## Read the plan

| If you want to… | Start here |
| --- | --- |
| Decide what to approve and see the build order | [Roadmap and acceptance gates](ROADMAP.md) |
| Walk through the eight destinations and accessibility requirements | [Product and interaction design](docs/product.md) |
| Inspect the C# boundaries, concurrency and major tradeoffs | [Architecture](ARCHITECTURE.md) |
| Follow an answer through SQLite, backup and recovery | [Data model](docs/data.md) |
| Review recall, grading, adaptive practice and exams | [Learning rules](docs/learning.md) |
| Understand imports, providers, budgets, citations and the tutor | [Documents and AI](docs/ai.md) |
| Check privacy and trust boundaries | [Security plan](SECURITY.md) |
| See what must pass on an ordinary PC and beside a local model | [Validation plan](docs/validation.md) |
| Inspect candidate licenses, evidence and unresolved choices | [Dependency review](docs/decisions.md) |

## Product commitments

- Free and intended for open-source release. No required account, ads, subscription, telemetry, or paid model. Students own their data. No artificial card or quiz quotas.
- Native WPF and XAML. One Windows desktop app with a local SQLite library. No embedded browser, UI server, or bundled model weights.
- English and Filipino study content from the first slice. AI output quality depends on the chosen model. Manual editing always works.
- Keep studying when AI fails. Explain recommendations, show evidence and let the student stop. No streak loss, exam predictions or endless sessions.
- Build an original interface and use original materials. Never commit student data, secrets, copied product assets or third-party prompts.

**Next decision** · Approve M1 only to start a small, reversible offline prototype. Reviewing or publishing this plan does not grant that approval.

# Synapse

**A native Windows 11 study app with optional AI.** Create a deck, turn notes into editable practice questions and keep reviewing after the model shuts down.

**0.3.0 · Windows x64 development preview** — C# · WPF · .NET 10 · SQLite

## Try it

Extract the entire portable ZIP into a folder and open **Synapse.exe**. Keep the other files beside it. The optional per-user installer adds a Start menu shortcut. Preview builds are unsigned. If Windows blocks an unfamiliar binary, review the source and build locally.

1. Select **Create deck** and enter a name. Subject and topic are optional. You can delete the last deck and start again.
2. Add a question and answer in **Flashcards** or import a trusted TXT, Markdown, PDF or DOCX file in **Library**.
3. Open **Study** to start immediately. Use a numbered choice, type an answer, ask for a hint or reveal the back. Cards use your saved choices when available. Otherwise, Synapse draws up to two other answers from this deck. When no alternatives exist, type or reveal.
4. Use **Space** to reveal or advance when focus is outside a control. After revealing, use **1** to practice again or **2** for Got it. You can end a session at any time. A daily goal never limits the cards you can study.
5. Open **Analytics** for seven days of reviews, correct answers and days studied. Self-ratings stay separate from accuracy. Expand **Study history** for details.
6. Use **Examinations** for an unofficial written practice paper with an optional timer and autosaved answers. Change theme and motion in **Settings**.

### Changes since 0.2.0

- Flashcards lists questions only. Existing AI drafts become playable cards on first load. **Edit** still opens the full answer.
- **Library → Delete deck** removes that deck, its cards, sources, tutor conversations, exams and history after confirmation. Deleting just one card preserves past attempts and saved exam questions. Use **Settings → Export JSON backup** if you may need to undo a deletion.
- Previously hidden decks and cards stay hidden. **Settings → Recover hidden items** appears when there are items to recover.
- The AI tutor and answer explanations display formatted Markdown. Click or press a key to skip the startup animation. **Settings → Motion → Reduced** turns app animations off.

### Upgrading from 0.1.0

Close the older app first. Installer and portable builds share the same local library. On the first launch, Synapse removes unchanged example decks and their associated practice history. Before doing so it writes a recovery export named **before-upgrade-*.json** in the local Synapse data folder. Use **Settings → Restore backup** to bring back that snapshot if needed. Edited decks and decks containing personal notes, drafts, tutor conversations or unfinished answers stay in your library. Backups exclude AI configuration and keys.

The upgraded library uses schema version 2. Earlier builds cannot open it. Keep an export before switching versions.

### Optional AI

Start a compatible server separately. In **Settings**, enter its actual API base ending in `/v1`, the model ID and an optional key. Save, test the model and try **Library → Make cards**. If listing models fails, set the ID manually. Choose all notes or a subset and enter one total card count. The app checks the structure, source quotes and duplicates, then saves cards directly. You can inspect the source and answer with **Flashcards → Edit**. The tutor sends one question at a time with a selected excerpt if requested. Check all AI output against your material.

Loopback HTTP and HTTPS are available. Non-loopback requests require confirmation. A local service may itself relay data. No model weights, subscriptions, account or automatic cloud fallback. The app supports standard chat completions and optional SSE transport. Streamed answers are assembled before display. Individual server builds including PolyStrata remain unverified.

### Data and limitations

Data stays in `%LOCALAPPDATA%\Synapse`. **Settings → Export JSON backup** includes source text and tutor history. It omits AI settings and credentials. Restoring replaces the library after saving a recovery copy. Saved keys use Windows current-user protection. The library and exported JSON are unencrypted.

This is an early implementation. Use trusted files, review extraction and keep original documents. No OCR or parser sandbox. SQLite stores rotating JSON snapshots, so very large libraries may be slow. The native screens use WPF code-behind and a separate learning model. The scheduler is Basic intervals v1. Reviews are ordered by schedule without a mode picker. Exams use exact matching and saved alternatives. The design documents describe additional work including normalized storage, MVVM separation, verified FSRS, advanced provider capabilities, large-library performance and richer exam formats.

## Build on Windows

Install the .NET 10 SDK. In PowerShell from the repository root run

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -o publish
.\publish\Synapse.exe
```

For the WPF navigation smoke test run the executable with `--smoke-test` using a separate process. It opens a temporary library and exits. To create an installer, use Python 3 and NSIS 3 on PATH and run `python package.py` after publishing. The portable package is the complete publish folder.

## Design documents

These are forward-looking specifications. Use the feature list above when testing this version.

[Roadmap](ROADMAP.md) · [Architecture](ARCHITECTURE.md) · [Interface](docs/product.md) · [Data](docs/data.md) · [Learning](docs/learning.md) · [AI](docs/ai.md) · [Privacy](SECURITY.md) · [Validation](docs/validation.md) · [Decisions](docs/decisions.md)

Design references include [Gizmo's deck workflow](https://help.gizmo.ai/en/articles/13011434-how-do-i-use-gizmo), [Anki's recall ratings](https://docs.ankiweb.net/manual/studying) and [Quizlet's practice modes](https://help.quizlet.com/hc/en-us/articles/360030841732-Studying-on-Quizlet). Synapse uses original styling and starts with an empty library.

The proposed project license is Apache-2.0, pending owner selection. The notices directory contains licenses for bundled dependencies.

# Synapse

**A native Windows 11 study app with optional AI.** Create a deck, turn notes into editable practice questions and keep reviewing after the model shuts down.

**0.1.0 · Windows x64 development preview** — C# · WPF · .NET 10 · SQLite

## Try it

Extract the entire portable ZIP into a folder and open **Synapse.exe**. Keep the other files beside it. The optional per-user installer adds a Start menu shortcut. Preview builds are unsigned. If Windows blocks an unfamiliar binary, review the source and build locally.

1. Open **Life in a leaf** and choose **Start review**. Press Space to reveal, then 1–4 to rate. Restart and check Analytics.
2. Choose **Library → New deck**. Enter a subject, topic and deck name. Add a card by hand, paste notes or preview a trusted TXT, Markdown, PDF or DOCX file.
3. Use **Flashcards** to edit a question or add choices. Multiple choice uses reviewed options and falls back to written practice when none exist.
4. Use **Examinations** for an unofficial written practice paper. Choose an optional timer and feedback policy. Answers autosave. Keep a backup before testing with important material.

### Optional AI

Start a compatible server separately. In **Settings**, enter its actual API base ending in `/v1`, the model ID and an optional key. Save, test the model and try **Library → Make cards**. If listing models fails, set the ID manually. Approve useful drafts in **Flashcards**. The tutor sends one question at a time with a selected excerpt if requested. Check all AI output against your material.

Loopback HTTP and HTTPS are available. Non-loopback requests require confirmation. A local service may itself relay data. No model weights, subscriptions, account or automatic cloud fallback. The app supports standard chat completions and optional SSE transport. Streamed answers are assembled before display. Individual server builds including PolyStrata remain unverified.

### Data and limitations

Data stays in `%LOCALAPPDATA%\Synapse`. **Settings → Export JSON backup** includes source text and tutor history. It omits AI settings and credentials. Restoring replaces the library after saving a recovery copy. Saved keys use Windows current-user protection. The library and exported JSON are unencrypted.

This is an early implementation. Use trusted files, review extraction and keep original documents. No OCR or parser sandbox. SQLite stores rotating JSON snapshots, so very large libraries may be slow. The native screens use WPF code-behind and a separate learning model. The scheduler is Basic intervals v1. Estimates use recent answers across days. Exams use exact matching and saved alternatives. The design documents describe additional work including normalized storage, MVVM separation, verified FSRS, advanced provider capabilities, large-library performance and richer exam formats.

## Build on Windows

Install the .NET 10 SDK. In PowerShell from the repository root run

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -o publish
.\publish\Synapse.exe
```

For the WPF navigation smoke test run the executable with `--smoke-test` when Synapse is closed. It opens a temporary library and exits. To create an installer, use Python 3 and NSIS 3 on PATH and run `python package.py` after publishing. The portable package is the complete publish folder.

## Design documents

These are forward-looking specifications. Use the feature list above when testing this version.

[Roadmap](ROADMAP.md) · [Architecture](ARCHITECTURE.md) · [Interface](docs/product.md) · [Data](docs/data.md) · [Learning](docs/learning.md) · [AI](docs/ai.md) · [Privacy](SECURITY.md) · [Validation](docs/validation.md) · [Decisions](docs/decisions.md)

Design references include [Gizmo's deck workflow](https://help.gizmo.ai/en/articles/13011434-how-do-i-use-gizmo), [Anki's recall ratings](https://docs.ankiweb.net/manual/studying) and [Quizlet's practice modes](https://help.quizlet.com/hc/en-us/articles/360030841732-Studying-on-Quizlet). Synapse uses original styling and starter material.

The proposed project license is Apache-2.0, pending owner selection. The notices directory contains licenses for bundled dependencies.

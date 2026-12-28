# Synapse

Synapse is a native Windows 11 study app. Keep notes and flashcards together, practise with hints, then try the same questions in a written exam. Your library lives on your PC, and you can study offline without an account or an AI model.

**0.3.0 development preview** · Windows x64 · C# · WPF · .NET 10 · SQLite

[Get the Windows build](#get-the-windows-build) · [Watch the demos](#demos) · [Set up optional AI](#optional-ai) · [Build from source](#build-from-source)

![Synapse Home in dark mode with an Astronomy deck, a daily goal of 10 reviews and recent study materials](docs/media/home.png)

## Get the Windows build

1. Sign in to GitHub and open [Windows desktop checks](https://github.com/tastewd/Synapse/actions/workflows/windows.yml?query=branch%3Amain).
2. Open the latest successful run on `main`. Under **Artifacts**, download **Synapse-win-x64**.
3. Extract the entire ZIP and open **Synapse.exe**. Keep the other files beside it.

Preview builds are unsigned. GitHub keeps these downloads for 14 days. If the artifact has expired or you prefer to inspect the source, [build locally](#build-from-source).

## Your first deck

Synapse starts with an empty library. The screenshots and demos use sample decks.

1. Select **Create deck** and give it a name, such as *Astronomy*.
2. Go to **Flashcards → New card**. Try *Which planet has the shortest year?* with the answer *Mercury*.
3. Select **Study this deck**. Type your answer or reveal the back. As you add cards, Synapse can use other answers in the deck as multiple-choice options.
4. Open **Analytics** to see the last seven days. Each review counts toward your daily goal. Only typed answers and selected choices count toward accuracy.

| Library | Analytics |
| --- | --- |
| [![Biology source notes and document import controls](docs/media/library.png)](docs/media/library.png) | [![Seven days of reviews with correct answers and days studied](docs/media/analytics.png)](docs/media/analytics.png) |
| Paste notes or import TXT, Markdown, PDF and DOCX files. | Open **Study history** to revisit individual attempts. |

## Demos

### Recall an answer with a hint

Choose **Hint** to see the first letter and length of the answer. Select **Type answer**, enter your guess and choose **Check** to see the explanation.

![A learner uses a hint, types Mercury, checks the answer and advances to the next card](docs/media/study.gif)

Use the number keys to choose an option. With focus outside the controls, press **Space** to reveal or advance. After revealing, press **1** to practise again or **2** for *Got it*.

### Take a practice exam

Open **Examinations** and set the timer to zero for untimed practice. Write an answer, flag it for another look and move on. Synapse autosaves answers. A timed exam keeps running if you close the window.

![Starting an untimed three-question exam, answering the first question, flagging it and moving to question two](docs/media/exam.gif)

Grading uses exact matches against the saved answer and accepted alternatives. After submission, choose **Practice missed questions** to review mistakes.

## Optional AI

Connect a compatible chat completions server to generate flashcards, ask the tutor a question or get an explanation during study. Synapse includes no model or automatic cloud fallback.

1. Start your server. In **Settings**, enter its API base URL ending in `/v1`, the model ID and a key if required.
2. Select **Enable & save**, then **Test saved model**.
3. Open **Library → Make cards**, select your sources and set the total number of cards. Choose **Generate cards**.
4. Open **Flashcards → Edit** to check each answer against its source. Saved cards remain available when the server stops.

AI requests send prompts and relevant study material to the configured server. Synapse asks for confirmation before contacting a non-loopback address. A local server can still forward requests elsewhere.

## Data and backups

Synapse stores your library in `%LOCALAPPDATA%\Synapse`. **Settings → Export JSON backup** includes source text and tutor history. It excludes AI settings and keys. Windows protects saved keys for the current user. **The library and JSON exports are unencrypted.**

Use trusted documents and check imported text against the originals. The importer has no OCR or parser sandbox. Large libraries may be slow because SQLite stores snapshots of the library.

<details>
<summary>Restoring, deleting and upgrading</summary>

- **Restore backup** saves a recovery copy before replacing the current library. Portable and installed copies share this library.
- **Library → Delete deck** removes its cards, sources, tutor conversations, exams and history. Export a backup first. Deleting an individual card preserves past attempts and saved exam questions.
- When upgrading from 0.2.0, existing AI drafts become playable cards. Hidden items stay hidden until you choose **Settings → Recover hidden items**.
- Before upgrading from 0.1.0, close the old app and keep an export. Earlier builds cannot open the upgraded database. Synapse saves a `before-upgrade-*.json` recovery file before removing unchanged example decks and their history. Edited decks and decks with personal work are preserved.

</details>

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Run these commands in PowerShell from the repository root.

```powershell
dotnet test tests -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -o publish
.\publish\Synapse.exe
```

Run `.\publish\Synapse.exe --smoke-test` to exercise navigation with a temporary library. To package the installer, put Python 3 and NSIS 3 on your PATH and run `python package.py` after publishing.

## Project documentation

The design documents include planned features. The current preview uses basic review intervals.

[Roadmap](ROADMAP.md) · [Architecture](ARCHITECTURE.md) · [Interface](docs/product.md) · [Data](docs/data.md) · [Learning](docs/learning.md) · [AI](docs/ai.md) · [Privacy](SECURITY.md) · [Validation](docs/validation.md) · [Decisions](docs/decisions.md)

Design references include [Gizmo’s deck workflow](https://help.gizmo.ai/en/articles/13011434-how-do-i-use-gizmo), [Anki’s recall ratings](https://docs.ankiweb.net/manual/studying) and [Quizlet’s practice modes](https://help.quizlet.com/hc/en-us/articles/360030841732-Studying-on-Quizlet).

A project license has yet to be selected. Apache-2.0 is proposed. See [third-party notices](notices/) for bundled dependency licenses.

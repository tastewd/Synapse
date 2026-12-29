# Synapse

Synapse is a study app for Windows 11 and Android. Keep notes and flashcards together, practise with hints, then try the same questions in a written exam. Your library lives on your device, and you can study offline without an account or an AI model.

**You can start studying without an API key.** Open **Home → Starter decks**, pick **Math** or **Languages**, then choose **Create & study**. Curious about the AI features? [See what needs AI and what works offline](#optional-ai).

## [Download Synapse for Android (.apk)](https://github.com/tastewd/Synapse/releases/download/v0.5.0-android/Synapse-Android.apk)

**Android 8.0 or later · 0.5.0 preview · 71.4 MB** · Open **Synapse-Android.apk** on your phone to install it. Use the menu at the top left to switch sections.

[Android screenshots and setup](android/README.md) · [Transfer your library](#data-and-backups) · [Release notes and SHA-256 checksum](https://github.com/tastewd/Synapse/releases/tag/v0.5.0-android)

## [Download Synapse for Windows (.exe)](https://github.com/tastewd/Synapse/releases/latest/download/Synapse-Setup.exe)

Run **Synapse-Setup.exe**, then open **Synapse** from the Start menu. No GitHub account or separate .NET installation is needed.

**Windows 11 x64 · 0.5.0 development preview** · The installer is unsigned, so Windows may show a publisher warning.

[Portable ZIP](https://github.com/tastewd/Synapse/releases/latest/download/Synapse-Windows-x64.zip) · [All releases](https://github.com/tastewd/Synapse/releases) · [Watch the demos](#demos) · [Set up optional AI](#optional-ai) · [Build from source](#build-from-source)

![Synapse Home in dark mode with an Astronomy deck, a daily goal of 10 reviews and recent study materials](docs/media/home.png)

## Your first deck

Synapse starts with an empty library. The screenshots and demos use sample decks.

1. Select **Create deck** and give it a name, such as *Astronomy*.
2. Go to **Flashcards → New card**. Try *Which planet has the shortest year?* with the answer *Mercury*.
3. Select **Study this deck**. Type your answer or reveal the back. As you add cards, Synapse can use other answers in the deck as multiple-choice options.
4. Open **Analytics** to see the last seven days. Each review counts toward your daily goal. Only typed answers and selected choices count toward accuracy.

### Try a starter deck

Open **Home → Starter decks** to preview a sample card. **Create & study** saves ten editable cards in a new deck and starts practice. Starter decks work offline and can also be used in exams.

- **Math** covers multiplication and division, fractions and percentages, and solving for x. Choose **New numbers** to generate another set before saving. Type a whole number or, for equations, an answer like `x = 5`. Choose **Hint** for a first step and check your answer to see the solution.
- **Languages** covers ten everyday words in Filipino, Spanish or French. Translate from English or into English and see the words in example sentences. Grading uses the saved spellings and alternatives, including accents.

Use **Type answer** to hide choices for the rest of a session. **Show choices** brings them back. Math decks start in typed mode. You can also write a custom hint for any card under **Flashcards → New card → More options**.

| Library | Analytics |
| --- | --- |
| [![Biology source notes and document import controls](docs/media/library.png)](docs/media/library.png) | [![Seven days of reviews with correct answers and days studied](docs/media/analytics.png)](docs/media/analytics.png) |
| Paste notes or import TXT, Markdown, PDF and DOCX files. | Open **Study history** to revisit individual attempts. |

## Demos

### Recall an answer with a hint

Choose **Hint** to see a saved hint or the first letter and length of the answer. Select **Type answer**, enter your guess and choose **Check** to see the explanation.

![A learner uses a hint, types Mercury, checks the answer and advances to the next card](docs/media/study.gif)

Use the number keys to choose an option. With focus outside the controls, press **Space** to reveal or advance. After revealing, press **1** to practise again or **2** for *Got it*.

### Take a practice exam

Open **Examinations** to pick up your most recently saved unfinished exam, even if you’ve switched decks. Synapse restores the question and your answer. Use **Previous** and **Next** to move through the paper.

Choose **Save & exit** to start another exam, switch decks, continue an older attempt or see results. Set the timer to zero for untimed practice. A timed exam keeps running if you close the window.

![Starting an exam, saving progress and returning to the second question with the answer restored](docs/media/exam.gif)

Grading uses exact matches against the saved answer and accepted alternatives. After submission, choose **Practice missed questions** to review mistakes.

## Optional AI

### Do I need AI to study?

No. For example, you can import a PDF, write your own questions about it and take a practice exam entirely offline. Asking Synapse to **write the questions for you** is the part that needs AI.

| Works offline | Needs an AI connection |
| --- | --- |
| Import notes and write flashcards | Generate cards from notes with **Make cards** |
| Use starter decks, hints and saved solutions | Ask for a new explanation with **Explain with AI** |
| Take exams and review your progress | Chat with **AI Tutor** |

### What is an API key?

An AI provider runs the software that answers your questions. An **API key** is a secret code that lets the provider identify which account or project a request belongs to. **BYOK** means “bring your own key.” Synapse includes no key or AI credits.

Keep keys private. Never put one in a screenshot, shared note, chat message or GitHub issue. AI requests can also include parts of your notes, so leave sensitive material out.

### Is Google AI Studio free?

Google offers a limited amount of Gemini API usage for free. That allowance is called a **quota**. A key alone doesn’t guarantee free or unlimited use.

**Who can use it?** [Google’s terms](https://ai.google.dev/gemini-api/terms#age-requirements) require users of Google AI Studio and the Gemini API to be at least 18. They also prohibit using these services in apps aimed at or likely to be used by people under 18.

**What happens to my notes?** Under [Google’s unpaid service terms](https://ai.google.dev/gemini-api/terms#unpaid-services), human reviewers may see prompts and replies. The rules vary by region and billing status. Keep private details such as student names and grades out of prompts and study materials you send.

### Optional AI settings

Synapse can connect to a compatible chat completions server. It includes no AI model and never switches to a cloud service automatically.

Choose English, Filipino, Spanish or French under **Settings → AI study language**. You can also choose a language for a single batch in **Make cards**. The interface stays in English.

1. Start your server. In **Settings**, enter its API base URL ending in `/v1`, the model ID and a key if required.
2. Select **Enable & save**, then **Test saved model**.
3. Open **Library → Make cards**, select your sources and set the total number of cards. Choose **Generate cards**.
4. Open **Flashcards → Edit** to check each answer against its source. Saved cards remain available when the server stops.

### Chat with the tutor

Open **AI Tutor** and type a question. Press **Enter** to send or **Shift + Enter** for a new line. Choose a source to ask about your notes, or use **General knowledge**. The sliders beside the source let you change the teaching style and level.

![Example chat with simulated replies about Mercury’s orbit and a follow-up comparing it with Earth’s](docs/media/tutor.png)

Each deck has its own chat history. **New chat** starts a separate conversation. The tutor can send up to eight recent exchanges from the same chat and source to your configured server. Changing sources starts fresh context. Check answers against the **Source** excerpt when available.

AI requests send prompts and relevant study material to the configured server. Synapse asks for confirmation before contacting a non-loopback address. A local server can still forward requests elsewhere.

## Data and backups

**To move your library between Windows and Android**, choose **Settings → Export JSON backup**, copy the JSON file to the other device, then choose **Settings → Restore backup** there. Restoring replaces the destination library and saves a recovery copy. Changes on the two devices do not sync automatically.

Windows stores the library in `%LOCALAPPDATA%\Synapse`. Android uses app-private storage. Backups include source text, study history, exams and tutor conversations. AI settings and keys stay on the original device. **The library and JSON exports are unencrypted.**

Use trusted documents and check imported text against the originals. The importer has no OCR or parser sandbox. Large libraries may be slow because SQLite stores snapshots of the library.

<details>
<summary>Restoring, deleting and upgrading</summary>

- **Restore backup** saves a recovery copy before replacing the current library. Portable and installed copies share this library.
- **Library → Delete deck** removes its cards, sources, tutor conversations, exams and history. Export a backup first. Deleting an individual card preserves past attempts and saved exam questions.
- When upgrading from 0.2.0, existing AI drafts become playable cards. Hidden items stay hidden until you choose **Settings → Recover hidden items**.
- Before upgrading from 0.1.0, close the old app and keep an export. Earlier builds cannot open the upgraded database. Synapse saves a `before-upgrade-*.json` recovery file before removing unchanged example decks and their history. Edited decks and decks with personal work are preserved.

</details>

## Build from source

For the APK, follow the [Android build and signing instructions](android/README.md#build-and-test).

For the Windows app, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. Run these commands in PowerShell from the repository root.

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

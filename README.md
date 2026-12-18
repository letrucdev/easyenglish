<img src="docs/logo-horizontal.svg" alt="EasyEnglish" width="360">

# EasyEnglish

A Windows 11 app (WinUI 3) for Vietnamese learners of English. Select English text in any app, open the
translation popup next to the cursor, and tick what you want to keep in your notebook for spaced-repetition review.

- Words and phrases: meaning in the sentence you are reading, US/UK pronunciation, memory hook.
- Sentences: translation, word-by-word meanings, structure, grammar points and tenses.
- Paragraphs: full translation, then analysis of any sentence on demand.
- Review: FSRS scheduling with three question types (recall the meaning, fill the blank, type the word), a daily
  limit for new items, and an "Often forgotten" tag with a new AI memory hook on request.
- Notebook: search, filter by kind, edit meanings, delete, and export or import everything as JSON.
- Reminders: Windows notifications at the times and weekdays you choose, with up to 3 reviews answered inside the
  notification, held back during full-screen apps, games, presentations and Focus, and a weekly report on Sunday
  evening. They come only while EasyEnglish runs, so turn on "Start with Windows" in Settings.
- AI providers: Claude (Anthropic), OpenAI and OpenAI-compatible endpoints, Google Gemini, local Ollama.

Product decisions are recorded in [docs/decisions.md](docs/decisions.md) and code conventions in
[docs/conventions.md](docs/conventions.md); the current phase plan is in
[docs/assessment-phase-3.md](docs/assessment-phase-3.md) (earlier: [phase 1](docs/assessment-phase-1.md),
[phase 2](docs/assessment-phase-2.md)), and the current assessment, fixes after the second review, is
[docs/assessment-review-round-2.md](docs/assessment-review-round-2.md).

## Requirements

- Windows 11 (version 21H2, build 22000) or later, with **Developer Mode** on (Settings > System > Advanced > For
  developers).
- .NET SDK 10.0.404 or a later 10.0 patch (pinned in `global.json`).
- [WinApp CLI](https://github.com/microsoft/WinAppCli) 0.7 or later: `winget install Microsoft.WinAppCli`.

## Build, run and test

```powershell
.\tools\build-dictionary.ps1                       # once, and again when the dictionary format changes (16 MB)
dotnet build EasyEnglish.slnx -p:Platform=x64      # never AnyCPU for the app
winapp run src\EasyEnglish.App\EasyEnglish.App.csproj --detach   # packaged run with MSIX identity
dotnet test tests\EasyEnglish.Core.Tests
dotnet format EasyEnglish.slnx --verify-no-changes
.\tools\check-layout.ps1                           # page layout rules (docs/ui-layout.md)
```

EF Core migrations live in `src/EasyEnglish.Core/Data/Migrations` and are created with the local tool:

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src\EasyEnglish.Core --startup-project src\EasyEnglish.Core --output-dir Data/Migrations
```

## Layout

| Path | Contents |
|---|---|
| `src/EasyEnglish.App` | WinUI 3 app: selection capture (mouse hook, hotkey, UI Automation, clipboard fallback), popups, notebook and review pages, tray icon, settings, onboarding. User-facing texts are in `Strings/vi-VN/Resources.resw`. |
| `src/EasyEnglish.Core` | Notebook storage (EF Core + SQLite), FSRS review scheduling (`Review/`), export and import, AI analysis for all providers, selection classification. |
| `tests/EasyEnglish.Core.Tests` | MSTest unit tests for Core. |
| `tools/EasyEnglish.DictionaryBuilder` | Converts the Wiktionary extract and ECDICT lemma list into the offline dictionary file (see THIRD-PARTY-NOTICES.md). |
| `docs/` | Decision log and phase assessments. |

## Data and privacy

Everything stays on this computer, in the app's package folder
(`%LOCALAPPDATA%\Packages\<package>\LocalState`): `easyenglish.db` (notebook, AI cache, usage),
`settings.json`, `reminder-state.json` (when the last reminder and weekly report were sent), `keys\` (API keys encrypted with DPAPI for the current Windows user) and `logs\app.log`.
Settings > Data exports the notebook, its review schedule and history to a JSON file you choose.

Words are looked up in the offline dictionary on this computer. Selected text is sent to an AI provider only when you press an AI button in a popup. Password managers and password fields are never
read; apps you mark as private, and apps whose name cannot be read, are analysed only by an Ollama server on this
computer, never by an Ollama cloud model. An endpoint on another computer must use `https`.

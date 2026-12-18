# Assessment: phase 1 (selection capture, translation popup, saving, tray)

Status: approved 2026-12-15; the owner accepted every recommendation (decisions D17 revised, D34-D40). Written
2026-12-15 before any code.

## Problem

The owner reads English in many apps and wants to select a word, phrase, sentence or paragraph anywhere in
Windows, see the Vietnamese meaning (plus structure, grammar and tenses for sentences) in a popup next to the
cursor, and tick items to save them for later review. Concrete case: selecting "took off" in an email must show
"take off" (phrasal verb), the offline meanings instantly, the meaning in this sentence from the AI a moment later,
and a tick box that saves the phrase with the sentence as context.

Phase 1 delivers that loop end to end, plus the tray icon, the hotkey, first-run level selection and the settings
it needs. Notebook screens and FSRS review are phase 2 (decision D32).

## Versions in use

Nothing is installed in the repository yet. Machine: .NET SDK 10.0.404 and 11.0.100; Windows 11 26300.

| Library / tool | Version to use | Licence | Why this version |
|---|---|---|---|
| .NET | net10.0-windows10.0.26100.0, SDK pinned to 10.0.404 with `global.json` | MIT | D29: .NET 10 LTS |
| Microsoft.WindowsAppSDK | 2.7.2 | MIT | Latest stable, "Current" channel |
| WinUI C# templates | Microsoft.WindowsAppSDK.WinUI.CSharp.Templates 0.0.8-alpha | MIT | The only official CLI generator (prerelease) |
| CommunityToolkit.Mvvm | 8.4.2 (latest stable at install time) | MIT | D29 |
| Microsoft.Windows.CsWin32 | 0.3.371 | MIT | Win32 interop: hooks, hotkey, UIA COM, SendInput, clipboard, window styles |
| H.NotifyIcon.WinUI | 2.4.1 | MIT | Tray icon with MenuFlyout menu |
| Microsoft.EntityFrameworkCore.Sqlite (+ Design, Tools) | 10.0.16 | MIT | EF Core 11 needs the .NET 11 runtime |
| Microsoft.Extensions.AI | 11.1.0 | MIT | One `IChatClient` abstraction for all providers |
| Anthropic | 13.21.0 | Apache-2.0 | Official SDK, ships `AsIChatClient` |
| Microsoft.Extensions.AI.OpenAI / OpenAI | 11.1.0 / 2.15.0 | MIT | OpenAI and OpenAI-compatible endpoints |
| Google.GenAI | 2.5.0 | Apache-2.0 | Official Gemini SDK with `AsIChatClient` |
| OllamaSharp | 5.5.3 | MIT | Implements `IChatClient`, `IsRunningAsync` |
| System.Security.Cryptography.ProtectedData | 10.0.16 | MIT | DPAPI for API keys (see open question Q1) |
| MSTest | 4.5.3 | MIT | Unit tests |

## Technical concerns

| Concern | Choice | Source |
|---|---|---|
| Detect a selection system-wide | `WH_MOUSE_LL` hook on a dedicated message-loop thread; drag past `SM_CXDRAG` with an I-beam cursor, double/triple click via `GetDoubleClickTime`, Shift+click; callback only queues work (1000 ms hook timeout) | https://learn.microsoft.com/en-us/windows/win32/winmsg/lowlevelmouseproc |
| Read the selected text | UI Automation `IUIAutomationTextPattern.GetSelection` via CsWin32 COM, on an MTA worker, 250-300 ms budget, walking up from the focused element; skip `IsPassword` elements | https://learn.microsoft.com/en-us/windows/win32/api/uiautomationclient/nf-uiautomationclient-iuiautomationtextpattern-getselection , https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-threading |
| Fallback read | Only after the user clicks the floating button: save clipboard text, `SendInput` Ctrl+C, wait on `GetClipboardSequenceNumber` (500 ms, 1200 ms for Electron), mark with `ExcludeClipboardContentFromMonitorProcessing`, restore text; never for terminals, VS Code or a changed foreground window | https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats , https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getclipboardsequencenumber |
| Excluded and private apps | `GetForegroundWindow` + `GetWindowThreadProcessId` + `QueryFullProcessImageName` (works for elevated processes) | https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-queryfullprocessimagenamew |
| Popup window | Secondary `Window`, `OverlappedPresenter` without border/title bar, always on top, `AppWindow.Show(false)`, `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`, `DesktopAcrylicBackdrop`; position with `DisplayArea.GetFromPoint` and clamp to `WorkArea`, convert with `RasterizationScale` | https://learn.microsoft.com/en-us/windows/apps/develop/ui/windowing-overview , https://learn.microsoft.com/en-us/windows/apps/develop/ui/system-backdrops |
| Global hotkey | `RegisterHotKey` with `MOD_NOREPEAT`, `WM_HOTKEY` via `SetWindowSubclass` (delegate kept in a field) | https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey |
| Single instance, start with Windows | Custom `Program.Main` with `AppInstance.FindOrRegisterForKey`; packaged `uap5:StartupTask` | https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/applifecycle/applifecycle-single-instance , https://learn.microsoft.com/en-us/uwp/api/windows.applicationmodel.startuptask |
| Text-to-speech US/UK | `Windows.Media.SpeechSynthesis.SpeechSynthesizer` voice picked by `Language`, played with `MediaPlayer`; tell the user how to add an en-GB voice when none is installed | https://learn.microsoft.com/en-us/uwp/api/windows.media.speechsynthesis.speechsynthesizer |
| AI calls, all providers | `IChatClient` per provider and model in a registry; typed `GetResponseAsync<T>` with JSON schema (no `oneOf`, no length limits, `additionalProperties: false`); validate and retry once | https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai , https://platform.claude.com/docs/en/build-with-claude/structured-outputs |
| Anthropic specifics | Fixed system prompt + schema first with `cache_control`; refusal `fallbacks: "default"` enabled per Anthropic guidance for current models; verify both through the adapter | https://platform.claude.com/docs/en/build-with-claude/prompt-caching |
| Ollama detection | `OllamaApiClient.IsRunningAsync` (GET /api/version) | https://docs.ollama.com/capabilities/structured-outputs |
| AI result cache | Own cache table keyed by SHA-256 of (normalized text, kind, level, prompt version, provider, model) | Microsoft.Extensions.AI `DistributedCachingChatClient` keys on whole history, so not used |
| Cost and monthly limit | Sum `ChatResponse.Usage` (`UsageDetails`) x a user-editable price table seeded from vendor pricing pages; money stored as integer micro-dollars | https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.usagedetails , https://platform.claude.com/docs/en/about-claude/pricing |
| API key storage | DPAPI `ProtectedData` (CurrentUser) file, pending Q1 | https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata , https://learn.microsoft.com/en-us/uwp/api/windows.security.credentials.passwordvault |
| Dates | `DateTimeOffset` <-> INTEGER Unix ms via one `ValueConverter` in `ConfigureConventions` (D31) | https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions , https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations |
| Lemmas and phrases | ECDICT `exchange` field as lemma lookup; phrasal verbs/idioms from Wiktionary lists matched on lemma sequences with a gap for separable particles; Catalyst only if quality is not enough (Q4) | https://github.com/skywind3000/ECDICT , https://kaikki.org/dictionary/rawdata.html |
| Offline EN-VI meanings | Vietnamese Wiktionary (kaikki extract, CC BY-SA) bundled, converted at build time into a read-only SQLite file; optional user import of StarDict files (Q3) | https://kaikki.org/viwiktionary/index.html |
| IPA US/UK | ipa-dict `en_US` (MIT) and Britfone (MIT), Wiktionary for gaps | https://github.com/open-dict-data/ipa-dict , https://github.com/JoseLlarena/Britfone |

## Searches

Four research passes were run (official docs first, then open-source projects): WinUI 3 platform features,
selected-text capture, multi-provider AI in .NET, data and language resources. Key findings that changed the plan:

- Easydict.Win32 (GPL-3.0, https://github.com/xiaocang/easydict_win32) and STranslate (MIT, .NET 10,
  https://github.com/ZGGSONG/STranslate) solve the same capture problem with hook + UIA + click-time clipboard
  fallback; their logic is studied, no GPL code is copied. Class: tutorial or guide (open-source projects), each
  paired with the official pages for the same point: the low-level mouse hook
  (https://learn.microsoft.com/windows/win32/winmsg/lowlevelmouseproc) and the UI Automation Text and TextRange
  patterns (https://learn.microsoft.com/windows/win32/winauto/uiauto-implementingtextandtextrange).
- `PasswordVault` does not isolate secrets between full-trust desktop apps and roams them to other devices (D17 is
  re-opened as Q1). Class: official documentation,
  https://learn.microsoft.com/en-us/uwp/api/windows.security.credentials.passwordvault .
- No official FSRS C# library exists; Fsrs.Sharp 2.0.0 (MIT, FSRS-6, checked against py-fsrs) is the candidate for
  phase 2. Class: tutorial or guide (open-source projects), https://github.com/open-spaced-repetition/py-fsrs ,
  https://github.com/Overmiind/FSRS-Sharp .
- Oxford 3000/5000 lists are not licensed for reuse; CEFR-J and Octanove lists are used for levels instead (phase 2+).
- Gemini's free tier uses submitted content to improve Google products; the settings screen will say so.

The sources in "Technical concerns" are official documentation (learn.microsoft.com, platform.claude.com,
docs.ollama.com), except the data projects (ECDICT, kaikki.org, ipa-dict, Britfone), which are the data publishers'
own pages. Agent skills: see "Agent skills for the libraries".

## Library tooling

- Project creation: `dotnet new install Microsoft.WindowsAppSDK.WinUI.CSharp.Templates@0.0.8-alpha` then
  `dotnet new winui` (official generator, prerelease); class libraries and tests with `dotnet new classlib` /
  `dotnet new mstest`.
- Migrations: `dotnet ef migrations add` with a design-time factory in the data project (never the WinUI project as
  startup project).
- MCP servers: none configured; none proposed.

## Agent skills for the libraries

| Library / area | Skill found (source, installs) | Owner's decision |
|---|---|---|
| WinUI 3 / Windows App SDK | Microsoft's `win-dev-skills` WinUI skills are listed on skills.sh but no longer in the repository; `openai/skills@winui-app` (3.8K, licence not stated); `github/awesome-copilot@winapp-cli` (8.4K, for the winapp CLI we do not use) | Official docs only (D39); then Microsoft's skills found in `microsoft/WinAppCli` installed: winui-design, winui-dev-workflow, winui-setup, winui-packaging, winui-code-review, winui-ui-testing, plus WinApp CLI 0.8.0 (D39 revised) |
| C# / .NET | `dotnet/skills@csharp-expert`, `@dotnet-pinvoke`, `@test-authoring`, `@dotnet-test-runner` (official .NET team repo, MIT) | Install (D39) |
| EF Core / SQLite | `dotnet/skills@optimizing-ef-core-queries` (official); no vendor skill for SQLite | Install optimizing-ef-core-queries (D39); no SQLite skill to install |
| Anthropic SDK | `claude-api` (bundled with Claude Code, already used) | in use |
| Microsoft.Extensions.AI, OpenAI, Gemini, Ollama | only low-install community skills found | docs only (recommended) |

## Database (phase 1 tables)

- Naming: PascalCase (D30). Date-times: INTEGER Unix ms UTC (D31). Defaults in the schema (`CreatedAt`).
- `Items` (Id, Kind CHECK IN ('WORD','PHRASE','SENTENCE','STRUCTURE','GRAMMAR','TENSE'), Term, NormalizedTerm,
  Meaning, ExplanationJson, CreatedAt; UNIQUE(Kind, NormalizedTerm)). `ExplanationJson` keeps the AI explanation
  as one document (shown, never queried); recorded as a deliberate choice.
- `Contexts` (Id, ItemId FK ON DELETE CASCADE, Sentence, SurfaceForm NULL, SourceApp NULL, CapturedAt; index on
  ItemId because SQLite does not index foreign keys).
- `AiResults` (CacheKey CHAR(64) PK, Provider, Model, PromptVersion, ResultJson, CreatedAt).
- `AiUsage` (Id, Provider, Model, InputTokens, CachedInputTokens, OutputTokens, CostMicroUsd, CreatedAt; index on
  CreatedAt for the monthly sum).
- 3NF holds; no denormalization. FSRS tables arrive in phase 2 by migration.

## Options

1. **Hook + UIA, clipboard fallback only on click** (STranslate's approach). Fits D6 (button first) and never
   touches the clipboard silently. Source: STranslate `MouseHookService.cs`, `UiaTextReader.cs`.
2. **Clipboard copy on every selection** (pot-desktop). Simpler, works everywhere, but overwrites the clipboard
   and history constantly and breaks terminals. Rejected.
3. **UIA events only** (`TextSelectionChanged`). Cleaner in theory, but few apps raise it reliably. Rejected.

## Choice and why

Option 1, in a three-project solution sized to the app (no extra layers):

- `src/EasyEnglish.App` (WinUI 3, MSIX): windows, popup, tray, hotkey, Win32 capture, TTS, settings UI.
- `src/EasyEnglish.Core` (net10.0 class library): domain (items, kinds, analysis records), AI registry and
  prompts, lemma/phrase lookup, cost, EF Core DbContext and migrations, offline dictionary reader.
- `tests/EasyEnglish.Core.Tests` (MSTest): logic tests with a fake `IChatClient` and SQLite in memory.

Full MSIX signed with a self-signed certificate (identity needed for StartupTask and notifications later).

## What changes

- Code: the solution above; capture pipeline; popup views for word, phrase (loading state, already-saved notice),
  sentence and paragraph as designed; tray menu; hotkey; first-run level page; settings for trigger mode, hotkey,
  level, accent, providers, keys, monthly limit, private and excluded apps.
- Tests: normalization and lemma lookup, phrase detection with separable particles, cache key stability, cost
  calculation, saving and merging an existing item (adds a context), provider fallback order, private-app routing
  (never calls a remote provider). Manual checklist for capture in Edge, Chrome, Word, Notepad, VS Code,
  Windows Terminal and a PDF in Edge.
- Docs: README (build, sign, install), conventions file (layers, constants and texts holders, naming), decision log
  updates from the answers below, third-party data attributions (Wiktionary CC BY-SA, Britfone, ipa-dict, ECDICT).

## Open questions for the owner

Q1-Q7 were asked in the chat on 2026-12-15 and the owner accepted every recommendation; the answers are recorded in
`docs/decisions.md`. Q1, Q3, Q4 and Q7 are named in this assessment; the wording of Q2, Q5 and Q6 was not kept, so
their answers are listed together.

## Answers (2026-12-15)

- Q1 (API key storage): DPAPI (`ProtectedData`, CurrentUser) encrypting a local file instead of Windows Credential
  Locker (D17 revised).
- Q3 (offline dictionary): bundle Vietnamese Wiktionary (kaikki extract, CC BY-SA, attributed); StarDict files are a
  user import for personal use (D35).
- Q4 (lemmas and phrases): ECDICT `exchange` lookup plus Wiktionary phrasal-verb and idiom lists; Catalyst only if
  quality is insufficient (D36).
- Q7 (agent skills): install the `dotnet/skills` csharp-expert, dotnet-pinvoke, optimizing-ef-core-queries,
  test-authoring and dotnet-test-runner; WinUI from official docs only (D39), later revised to Microsoft's WinUI
  skills in `microsoft/WinAppCli` and WinApp CLI 0.8.0 (D39 revised).
- Q2, Q5 and Q6: default Claude model `claude-opus-5-5` at low effort, others selectable (D34); three projects
  created with the official `dotnet new winui` template (D37); `.editorconfig`, .NET analyzers at
  `latest-recommended`, `EnforceCodeStyleInBuild` and `dotnet format` (D38); initial commit on `main`, then
  `feat/phase-1-capture-popup`, no push (D40).

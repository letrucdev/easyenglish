# Decision log

Decisions settled with the project owner. Newest entries at the bottom. Each entry states the decision and why.

## 2026-12-15 Requirements interview (grilling session)

### Product scope

| # | Topic | Decision | Why |
|---|---|---|---|
| D1 | Audience | Personal use first; may be published later. | Keeps setup simple (user-supplied API keys, self-signed MSIX), while code stays publishable. |
| D2 | Learning goals | All four: everyday conversation, restarting from basics, reading for work, IELTS/TOEIC. | Owner learns for several purposes; explanations and tags must cover each. |
| D3 | Adapting to level | User picks a CEFR level (A1-C1) at first run; every popup has "Simpler" / "More detail" to re-explain. | One setting covers the default; the buttons handle exceptions without changing the setting. |
| D4 | UI language | Vietnamese UI; texts kept in resource files so English can be added later. | Owner's language; WinUI resource files make a second language cheap. (Confirmed 2026-12-15.) |
| D5 | Look and feel | Native WinUI 3 / Fluent, Segoe Fluent Icons, no emoji, follows Windows light/dark theme. | Owner's explicit requirement. |

### Text capture and popup

| # | Topic | Decision | Why |
|---|---|---|---|
| D6 | Trigger | Default: a small floating button next to the cursor after selection; click to translate. Alternatives in Settings: auto-popup, hotkey only (default Ctrl+Alt+E). | Does not interrupt plain copy selections and only calls the AI when wanted. |
| D7 | Single words | Offline dictionary result shows instantly; the AI then adds the meaning in the current sentence (1-2 s). | Words are the most frequent lookup: instant and offline-capable, with context when online. |
| D8 | Word forms | Save the lemma (run) and note the form met (running); phrasal verbs and idioms (take off, look forward to) are detected and saved whole. | Avoids duplicate cards for inflections; phrases carry meaning their words do not. |
| D9 | Long selections | Translate the whole paragraph; sentences are listed and each is analysed on click. | Lower latency and AI cost than analysing every sentence up front. |
| D10 | Saving | Checkbox per item (sentence, each word, structure, grammar, tense); ticking saves immediately, unticking removes. | Fewest clicks; matches the approved design direction. |
| D11 | Duplicates | Saving an item already in the notebook merges it (adds the new context sentence) and counts as a lapse, so it comes back for review soon. | Needing to look it up again means it was forgotten. |
| D12 | Pronunciation and IPA | Both US and UK: two IPA lines and two play buttons; default accent chosen in Settings. Uses Windows built-in voices. | IELTS uses both accents; built-in voices are free and offline. |

### AI providers, privacy and cost

| # | Topic | Decision | Why |
|---|---|---|---|
| D13 | Providers | Version 1 supports Claude (Anthropic), OpenAI and OpenAI-compatible endpoints (OpenRouter, Groq, LM Studio...), Google Gemini, and local Ollama, behind one provider interface. | Owner wants a free choice of provider. |
| D14 | Privacy | Text is sent only when the user clicks Translate or presses the hotkey. Password managers and password fields are excluded by default; the user can add apps to an exclusion list. Apps marked "private" use local Ollama only. | Selected text can be sensitive (work email, credentials). |
| D15 | Private app without Ollama | Use the offline dictionary only; sentence analysis shows "Ollama is needed for private analysis". Never send the text out. | A private app must never leak text, even by fallback. |
| D16 | Cost control | Cache every AI result (same text = no second call), plus a monthly spending limit set by the user: warning near the limit, AI paused above it. | Prevents surprise bills with paid providers. |
| D17 | API keys storage | Stored in Windows Credential Locker (`Windows.Security.Credentials.PasswordVault`), never in the database or settings file. | Keys are secrets; the OS store protects them per user. (Confirmed 2026-12-15.) |

### Learning and review

| # | Topic | Decision | Why |
|---|---|---|---|
| D18 | Scheduler | FSRS with a user-set desired retention (default 90%). | Anki documentation reports fewer reviews than SM-2 for the same retention: https://docs.ankiweb.net/faqs/what-spaced-repetition-algorithm |
| D19 | Question types | Recall meaning, cloze (fill the blank), type the word, listen and write (dictation), say it aloud. Types are interleaved within a session. | Active recall and interleaving; covers reading, listening and speaking goals. |
| D20 | Pronunciation check | Basic and free: Windows speech recognition checks the recognised text and confidence. No per-phoneme scoring in version 1. | No extra account or cost; detailed scoring (Azure Speech) can come later. |
| D21 | AI mnemonics | AI suggests a memory hook (association, word roots) and example sentences tuned to the user's level and goals. | Elaboration helps retention; owner asked for it. |
| D22 | Leeches | An item lapsed many times (threshold to be tuned, start at 6) is tagged "Often forgotten"; the AI generates a new mnemonic and new examples for it. | Re-learning the same way rarely works; a different angle does. |

### Reminders and presence

| # | Topic | Decision | Why |
|---|---|---|---|
| D23 | Reminders | Windows notifications at several user-set times on chosen weekdays, a repeat if ignored, and do-not-disturb during presentations, full-screen games and Focus. | As designed on the Reminders screen. |
| D24 | Review inside notifications | Notification shows a question with a text box; after submitting, a second notification shows the answer and the four rating buttons. At most 3 items per reminder, then "Continue in app" if more are due. | Reviews without opening the app, short enough not to break work. |
| D25 | Tray icon | Right-click menu: pause capture for 1 hour, quick review, count of items due. | App runs in the background; the user needs a fast way to pause it. |
| D26 | Weekly report | End-of-week notification: items learned, retention, most-forgotten items. | Habit and motivation. |
| D27 | Word of the day | An item due for review shown on the Windows 11 Widgets board. | Passive exposure between sessions. |

### Data and engineering

| # | Topic | Decision | Why |
|---|---|---|---|
| D28 | Storage | Local only, on this machine; manual Export/Import in Settings. No sync. | Owner's choice; simplest and private. |
| D29 | Stack | C# on .NET 10 LTS, WinUI 3 (Windows App SDK), CommunityToolkit.Mvvm, SQLite. | Most samples and libraries, long-term support. Exact library versions are chosen during research before coding. |
| D30 | Database naming | PascalCase table and column names (ReviewLogs, CreatedAt). | Matches EF Core and C# defaults, no extra package. |
| D31 | Date-time storage | INTEGER Unix epoch milliseconds in UTC (SQLite has no native timestamp type; text storage is avoided). | Sortable, indexable, time-zone safe. (Confirmed 2026-12-15.) |
| D32 | Delivery | In phases, each usable on its own: 1) selection capture, popup translation and saving, tray icon; 2) notebook and FSRS review, leech tagging; 3) reminders, review in notifications, weekly report; 4) listening, pronunciation, AI mnemonics, word-of-the-day widget. Owner tries each phase before the next starts. | Early feedback on the core loop. |
| D33 | Workflow | Git repository on `main`, work on feature branches; skills research-first-workflow, research-first-review, grilling and find-skills installed in `.agents/skills`. | Owner's choice. |

## 2026-12-15 UI design approved

The design canvas (14 screens) was approved by the owner on 2026-12-15.

## 2026-12-15 Phase 1 assessment approved

Answers to the open questions of `docs/assessment-phase-1.md`; the owner accepted every recommendation.

| # | Topic | Decision | Why |
|---|---|---|---|
| D17 (revised) | API key storage | DPAPI (`ProtectedData`, CurrentUser scope) encrypting a local file; replaces Windows Credential Locker. | `PasswordVault` does not isolate secrets between full-trust desktop apps and roams them to other devices: https://learn.microsoft.com/en-us/uwp/api/windows.security.credentials.passwordvault . No local scheme protects against malware running as the same user. |
| D34 | Default Claude model | `claude-opus-5-5` at low effort for popups; Sonnet 5.5 and Haiku 5.5 selectable in Settings. | Best analysis quality by default; the owner can trade quality for speed and cost. |
| D35 | Offline dictionary | Bundle Vietnamese Wiktionary (kaikki extract, CC BY-SA, attributed); let the user import StarDict files (e.g. Ho Ngoc Duc EN-VI) for personal use. | Redistributable primary source; GPL dictionaries stay a user import. |
| D36 | Lemmas and phrases | ECDICT `exchange` lookup plus Wiktionary phrasal-verb and idiom lists; add Catalyst only if quality is insufficient. | Small footprint first. |
| D37 | Solution layout | Three projects: `EasyEnglish.App` (WinUI 3, full MSIX, self-signed), `EasyEnglish.Core` (class library), `EasyEnglish.Core.Tests` (MSTest). Created with the official `dotnet new winui` template (0.0.8-alpha). | Sized to the app; the template is the framework's own generator. |
| D38 | Lint and format | `.editorconfig`, .NET analyzers at `latest-recommended`, `EnforceCodeStyleInBuild`, `dotnet format`. | Ships with the .NET SDK; one config for every editor. |
| D39 | Agent skills | Install `dotnet/skills`: csharp-expert, dotnet-pinvoke, optimizing-ef-core-queries, test-authoring, dotnet-test-runner. WinUI: official docs only. | Official .NET team skills; no official WinUI skill is currently published. |
| D40 | Commits | Initial commit on `main` (docs, skills, `.gitignore`), then `feat/phase-1-capture-popup` with commits as work progresses; no push. | Owner's choice. |

| D39 (revised) | WinUI tooling | Microsoft's WinUI skills moved to `microsoft/WinAppCli` (`plugins/winui`); installed winui-design, winui-dev-workflow, winui-setup, winui-packaging, winui-code-review, winui-ui-testing, plus WinApp CLI 0.8.0 (winget). Approved by the owner on 2026-12-15. | Official Microsoft skills and tooling, pointed to by the WinUI template's `AGENTS.md`. |
| D41 (approved 2026-12-17) | CA1707 in tests | `.editorconfig` turns CA1707 off for `tests/**.cs` only. | Test names follow `MethodName_Scenario_ExpectedBehavior`, which CA1707 flags. |
| D43 | No trimming | `PublishTrimmed` is off for Release. | UI Automation is called through built-in COM interop, which trimming disables (`BuiltInComInteropSupport`); a larger package is acceptable for a personal app. |
| D44 | Tray menu | No "translate current selection" item in the tray menu; Ctrl+Alt+E does that. | Clicking the tray moves focus to the taskbar, so the other app's selection can no longer be read. |
| D42 | Generated migrations | `.editorconfig` marks `Data/Migrations/**.cs` as generated code. | Files written by `dotnet ef` are not edited by hand. |

### Open items

- FSRS library for phase 2: Fsrs.Sharp 2.0.0 (MIT) candidate, to confirm in the phase 2 assessment. Closed: settled
  by D51 (2026-12-16).

## 2026-12-16 Owner feedback after trying phase 1

| # | Topic | Decision | Why |
|---|---|---|---|
| D7 (revised) | Offline first, AI on request | Words and phrases show the offline dictionary result; a sentence shows the dictionary meaning of its words; a paragraph lists its sentences. The AI is called only when the user presses an AI button: "explain in context" for a word, "translate and analyse" for a sentence, "translate the paragraph" for a paragraph. A phrase missing from the dictionary shows the meaning of each word. | Owner's request: the local dictionary is instant, free and private; the AI is for when it is needed. |
| D34 (revised) | Model picker | Models are picked from a list, fast and cheap models first with a "fast, cheap, enough to translate" label. Claude: the documented current models (Haiku 5.5, Sonnet 5.5, Opus 5.5, Fable 5.2); new Claude rows start on Haiku 5.5, an existing setting is kept. OpenAI-compatible and Gemini: the provider's own model list (with the key), models that cannot chat removed, ranked by name markers (mini, nano, flash, lite, haiku). Ollama: the model name is typed. | Owner's request: picking is easier than typing, and translation does not need the strongest model. Model ids: https://platform.claude.com/docs/en/about-claude/models/overview |
| D45 | Saved API key | A saved key is shown as "saved ••••last4" with Change and Remove buttons (icons; Remove is red and asks for confirmation in a flyout); the key field appears only when there is no key or the user chooses Change. | The empty password box made users think the key was lost and type it again. Note: the Remove confirmation is a ContentDialog per D50; the flyout wording is superseded. |
| D46 | Dictionary data | English entries of Vietnamese Wiktionary from kaikki.org (CC BY-SA 4.0) and the ECDICT lemma list (MIT) are converted by `tools/EasyEnglish.DictionaryBuilder` into `Assets/Dictionary/en-vi.db` (about 110,000 entries, 16 MB). The file is generated by `tools/build-dictionary.ps1` and not committed; without it the app says the dictionary is missing. | Implements D35 and D36 with redistributable data; a generated 16 MB binary does not belong in git history. https://kaikki.org/viwiktionary/ , https://github.com/skywind3000/ECDICT |
| D47 | Floating windows | The toolbar and popup have no Windows 11 frame line (`DWMWA_BORDER_COLOR` = none); the three toolbar buttons share the subtle style so none looks pressed; the toolbar shows a busy ring while the selection is read through the clipboard, and every popup shows a ring while it looks up or waits for the AI. | Owner's request. |
| D48 | AI provider settings | Each provider is a SettingsExpander like Windows Settings: name, model and key status in the header, "Default" badge and a "..." menu (make default, move up, remove); expanded rows Provider, Model, API key, Endpoint with the label on the left and the control on the right. Provider, model and endpoint save as soon as they change; a key saves with its own button. Onboarding shows the same rows. | Owner found the earlier grid unbalanced; this follows the layout of Windows Settings and the rest of this page. |
| D49 | Privacy app lists | Apps are added from a "Add app" menu: pick from the apps that have a window open (searchable, several at once, system shell apps hidden) or pick .exe files. Each listed app shows its icon, its name from the file version info and its .exe name, with a remove button. The .exe path is remembered in settings (`AppPaths`) for the name and icon; matching still uses the process name. Typing a process name is no longer offered. | Owner's request: typing process names was error-prone and the list looked unbalanced; follows Windows Settings app lists. |
| D50 | Confirm before deleting | Every delete or remove action asks in a ContentDialog first: remove API key, remove AI provider, remove an app from a privacy list, clear saved AI results. Cancel is the default button, so Enter never deletes. Unticking a save box in a popup is not asked: it undoes the tick the user just made (D10). | Owner's request after an app was removed with one click. |

## 2026-12-16 Phase 2 assessment approved

Answers to the open questions of `docs/assessment-phase-2.md`; the owner accepted every recommendation.

| # | Topic | Decision | Why |
|---|---|---|---|
| D51 | FSRS library | Fsrs.Sharp 2.0.0 (MIT) behind our `ReviewScheduler`. It reproduces the py-fsrs reference vectors (interval history `[0, 2, 11, 46, 163, 498, 0, 0, 2, 4, 7, 12, 21]`, memo-state stability 53.62691 and difficulty 6.3574867, learning and relearning steps), checked in `ReviewSchedulerTests`. Fuzz is on in the app, off in tests and in the interval labels. | Library first; the reference vectors guard against a wrong port. https://github.com/open-spaced-repetition/py-fsrs/blob/main/tests/test_basic.py |
| D52 | Cards | One card per saved item; the question type rotates with the card's review count. | Fewer reviews per item; interleaving comes from the rotation. |
| D53 | Question types | Words and phrases: recall the meaning, fill the blank in the newest saved sentence that contains the form met (or the term), type the English from the Vietnamese meaning. Sentences, structures, grammar points and tenses: recall the meaning. Dictation and speaking stay in phase 4. | The blank and the typed word need a single English answer, which only words and phrases have. |
| D54 | Daily limits | 15 new items a day (a new item counts once it is first answered, by local day), no cap on due reviews; both retention (70-97 %) and the new-item limit (0-200) are in Settings. A card due again within 20 minutes (a learning step) comes back in the same session. | Phase 2 Q4; the 20-minute rule is Anki's learn-ahead limit (default 20 minutes): https://docs.ankiweb.net/preferences.html |
| D55 | Typed answers | Compared after normalising case, spaces, curly quotes and end punctuation; the difference is shown letter by letter (missing in green, extra struck through in red) with "exact", "close" or "wrong", and the learner rates Again/Hard/Good/Easy. | Phase 2 Q5: self-rating keeps the learner's judgement on near misses. |
| D56 | Lapses and leeches | A lapse is Again on a card in the Review state, or saving an already learned item again (D11), which applies Again and logs a `Lookup` review; undoing that save restores the card. At 6 lapses the item is tagged "Often forgotten" (sticky) and the notebook offers "New memory hook (AI)", stored as one JSON document in `Items.MemoryHookJson`. | D11, D22; failing a card still in its learning steps is not forgetting something learned. |
| D57 | Export and import | Settings > Data writes one JSON file (`easyenglish-notebook`, format 1) with items, contexts, cards and review history. Import adds missing items whole; an item already in the notebook keeps its card and history and gains only the sentences it lacks. A file from a newer format is refused. | D28, phase 2 Q6; merging never overwrites review progress. |
| D58 | Hand-written migration step | `ReviewScheduling` has one hand-written `INSERT` that gives every phase 1 item a new card; the rest of the file is generated. | Exception to D42: EF Core cannot generate data backfills. |
| D59 | Responsive layout | The navigation pane is `Auto` (expanded from 1008 px, icons from 641 px, menu button below); the pane button is in the title bar so it never covers a page. Each page switches to a narrow layout below 640 px of its own width (notebook: below 760 px, list and detail take turns), measured from the page, so opening or closing the pane re-lays it out. Content columns sit in a full-width grid inside the scroll viewer. Minimum window size 420 x 480. | Owner's report: with the pane collapsed the home page content moved right and was cut off, because a `ScrollViewer` placed its `MaxWidth` panel from the panel's desired width. |
| D60 | Layout rules | Written down in `docs/ui-layout.md` and checked by `tools/check-layout.ps1`: content in `ContentColumn` (left-aligned, no `MaxWidth` on stretched elements), a narrow state on every page from its own width, shared page padding, search and filters inside the list pane, one control per settings card with secondary text in its description, one `EmptyState` at a time, buttons with a verb and no "...". The notebook was redesigned on these rules: list pane with search and filters, detail in a card, first item selected when side by side. | Owner's report after D59: the notebook search box sat centred away from the title, two empty messages showed at once, and the spending-limit box drifted from the right edge (further when narrow). The same cause (MaxWidth or fixed widths in stretched containers) had come back, so the rules are now checked by a script. |
| D61 | App icon | A teal "Aa" speech bubble in front of a blue notebook with a gold bookmark. Sources: `src/EasyEnglish.App/Assets/AppIcon.svg` (full detail) and `AppIconFavicon.svg` (simplified for 16-24 px); `AppIcon.ico` (16-256 px) is used for the window, title bar and tray, the PNG tile and splash assets for the package; `docs/logo-horizontal.svg` is the README logo (light and dark). | Owner supplied the icon set; the SVGs are kept so every size can be regenerated. |

## 2026-12-16 Phase 3 assessment approved

Answers to the open questions of `docs/assessment-phase-3.md`; the owner accepted every recommendation.

| # | Topic | Decision | Why |
|---|---|---|---|
| D62 | Where reminders are set | A "Reminders" section in Settings, next to the review settings: on/off, the times, the weekdays, the weekly report, and a "Send a test reminder" button. | Phase 3 Q1; fewer navigation items, the same layout as the rest of Settings. |
| D63 | Reminder times | 12:30 and 21:00 every day by default; up to 6 local times, each on the ticked weekdays; removing a time asks first (D50). A reminder is sent only when reviews are due. | Phase 3 Q2. |
| D64 | Ignored and missed reminders | A reminder still unanswered in Notification Center 30 minutes later, with no review answered since, is sent once more; a dismissed one is not. A reminder time missed while the computer was asleep or off is sent when it is back, if the time was within the last hour. | Phase 3 Q3, Q4. Windows reports no "dismissed" event; a notification still listed by `GetAllAsync` was ignored. |
| D65 | Busy | Before sending, `SHQueryUserNotificationState` must return "accepts notifications" and no Focus session may be active; otherwise the reminder waits, at most until the next reminder time. The first reminder uses the default scenario, so Windows' own Do not disturb sends it silently to Notification Center. | Phase 3 Q5, D23. There is no API to read the Do not disturb toggle; the Reminder scenario would break through it. |
| D66 | Review in notifications | Due reviews only (new items are first shown in the app), at most 3 per reminder. A meaning question shows the term and sentence with "Show answer"; a typed question shows a text box and "Check". The answer replaces the question in the same notification, with a line saying when each rating brings the item back, four buttons Again / Hard / Good / Easy (one word each, so they fit one row) and "Continue in app" in the notification's "..." menu; after the third item, or when nothing is left, a closing notification says how many are still due. Buttons never open a window, except "Continue in app". | Phase 3 Q6, D24. |
| D67 | Weekly report | Sunday at 20:00 local time (sent at the next start if missed, until the next Sunday), for the ISO week Monday to Sunday: items learned (first answered this week), reviews, retention (share of answers on cards in the Review state that were not Again, Anki's "true retention"), days studied and the 3 items rated Again most often. The Home page shows the same numbers in a "This week" card. A week without any review sends no report; a lookup in a popup counts towards "most forgotten" but not as a review. | Phase 3 Q7, D26. https://docs.ankiweb.net/stats.html |
| D68 | Sending and activation | Reminders are timed inside the running tray app, not with scheduled notifications, which cannot check what is due or whether the learner is busy and are dropped after 5 minutes. Notification clicks reach the app through the manifest's COM activator; `Program.Main` attaches the click handler and calls `Register()` before reading the activation (Windows App SDK issue #2961). What was last sent is kept in `reminder-state.json` next to `settings.json`. | Assessment option 1. https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-quickstart , https://github.com/microsoft/WindowsAppSDK/issues/2961 |

## 2026-12-17 Owner feedback: popups flicker when shown

| # | Topic | Decision | Why |
|---|---|---|---|
| D69 | Showing floating windows | The popup and the selection toolbar fade in (160 ms) and out (110 ms) with a cubic ease-out, through the window's layered alpha (`WS_EX_LAYERED` + `SetLayeredWindowAttributes`, `Infrastructure/WindowFade.cs`). A window is shown fully transparent and starts fading only after XAML has drawn its new content (`CompositionTarget.Rendered`, at most 120 ms). A timer paces the fade, because XAML raises `Rendering` only for the frames it draws. A new selection while the popup is still open (pinned, or not yet faded out) also starts from transparent, so the move to the new place is never seen; changing the content in place (back, opening a sentence) does not fade again. A press of the mouse outside an unpinned popup closes it: a popup opened by a selection in another app does not get focus, so it would never hear that the user clicked away, and the next selection would move it while visible. When Windows' "Animation effects" setting is off, the window appears at once, still after its first frame. | Owner's report: popups jumped and flashed when shown. Windows showed the frame drawn before the window was last hidden, at the old size, before the new content. The acrylic backdrop belongs to the window, so an XAML opacity animation (such as CommunityToolkit.WinUI.Animations) would fade only the content while the backdrop appeared at once. https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setlayeredwindowattributes |

## 2026-12-17 Review fixes approved

Answers to the questions of the research-first review of phases 1-3 (`docs/assessment-review-fixes.md`); the owner
accepted every recommendation.

| # | Topic | Decision | Why |
|---|---|---|---|
| D70 | API keys per provider row | Each provider row has a stable id; its key is `keys/<id>-<Provider>.bin` (DPAPI, D17 revised), so switching a row to another vendor never sends it the previous key. Removing a row (confirmed, D50) deletes its keys. At the first start after this change an old `keys/<Provider>.bin` moves to the first row of that provider; the old file is deleted only after the move. | Two OpenAI-compatible rows (OpenAI and Groq, D13) shared one key file, so one vendor's key could be sent to the other's endpoint. |
| D71 | Private sources | A private app uses only an Ollama row whose endpoint is loopback (`localhost`, `127.0.0.1`, `::1`, or none) and whose model is not an Ollama cloud model (tag `cloud` or ending in `-cloud`). A selection whose process name cannot be read is treated as private. | D14, D15: private text must never leave the machine. Cloud models run on ollama.com: https://docs.ollama.com/cloud/models.md |
| D72 | Unknown prices | Above the monthly limit, a paid model with no known price is paused too; the spending card says when some calls had no known price. | D16: the limit must hold even for models the price table does not know. |
| D73 | Notebook list in memory | The notebook page loads the filtered list in one query (sorted and filtered in SQL) without paging, and searches with `LIKE`. Leeches are counted with `COUNT`. | A personal notebook holds a few thousand items; the ListView virtualises its rows. Exception to database.md section 7, approved by the owner. |
| D74 | Dictionary queries per word | The offline dictionary may run several small queries per word. | SQLite runs in-process, so many small queries are cheap: https://www.sqlite.org/np1queryprob.html . Notebook import is batched instead. |
| D75 | Defaults in the schema | `Cards` (State New, Due now, Reps 0, Lapses 0, IsLeech false; `Step` stays without a default because null is a valid value EF would otherwise leave out) and `ReviewLogs.ReviewedAt` (now) get schema defaults; "now" is `unixepoch('subsec')` in milliseconds (SQLite 3.42+, bundled 3.54). SQLite rebuilds both tables and copies their rows. | database.md section 4; the hand-written backfill (D58) then needs no repeated values. |
| D76 | Derived lookup keys | `Items.NormalizedTerm` (made by `TermNormalizer`) and the dictionary's `NormalizedHeadword` (made by `DictionaryText.Normalize`) are copies of the term; every write path computes them. | The unique `(Kind, NormalizedTerm)` index and the dictionary lookups need a .NET normalisation SQLite cannot compute. Exception to 3NF, approved by the owner. |
| D77 | Part of speech codes | The dictionary stores kaikki's English `pos` code (`verb`, `noun`, ...) for comparisons and the Vietnamese label in a separate column. The dictionary version goes up; run `tools\build-dictionary.ps1` again. | database.md section 3: compared columns hold English codes. |
| D78 | Typed-answer diff | DiffPlex (Apache-2.0) `Differ.CreateCharacterDiffs` makes the letter-by-letter difference of D55. | Library first; replaces a hand-written LCS. https://github.com/mmanela/diffplex |
| D79 | Provider and model boxes | The provider and model ComboBoxes and the endpoint box are 320 px; every other value control stays 200 px. | Model ids and addresses are long and would be cut at 200 px. Recorded in `docs/ui-layout.md`. |
| D80 | Private field names | Private fields are `camelCase` without a prefix; `.editorconfig` follows the code. | The whole code base already uses it. |
| D81 | Automation ids | `AutomationProperties.AutomationId` is set on controls that UI tests drive (rating, save, delete, menu and navigation buttons); other controls are waived. | Accessible names are already set; ids matter only for tests. |
| D82 | D56 details | A lookup of a card still in its learning or relearning steps applies Again but does not count a lapse; "New memory hook (AI)" shows only for items tagged "Often forgotten". | D56 as written: "failing a card still in its learning steps is not forgetting something learned"; the notebook offers the hook for leeches. |
| D83 | Pause and hotkey | Pausing capture (D25) also stops the Ctrl+Alt+E hotkey. Choosing another hotkey is left for a later phase. | A pause means nothing is captured. |
| D84 | "Show answer" | Pressing "Show answer" in a notification counts as answering for D64, so the 30-minute repeat does not replace the answer on screen. | The learner is busy with the reminder, not ignoring it. |
| D85 | Smaller choices | Review notifications expire after 12 hours. Endpoints must use `https` unless the host is loopback. The dictionary sources are pinned (ECDICT commit `61e71e93`) and checked by SHA-256. The redirect path of `Program.Main` also calls `Register()` before reading the activation. The suffix rules in `DictionaryText` supplement ECDICT's `exchange` list (D36). | Owner's answers to the review's open questions. |

## 2026-12-18 Second review fixes approved

Answers to the questions of the second research-first review of phases 1-3 (`docs/assessment-review-round-2.md`);
the owner accepted every recommendation and asked for the theme to apply at once.

| # | Topic | Decision | Why |
|---|---|---|---|
| D86 | File logger | Keep `FileLoggerProvider` (warnings and above, rolling at its size limit); it never throws: a failed write drops the line. | Microsoft.Extensions.Logging ships no file provider (https://learn.microsoft.com/dotnet/core/extensions/logging-providers); a 60-line provider avoids a dependency; a logger must not break the code that logs. |
| D87 | Private apps | No Ctrl+C fallback for apps on the private list (UI Automation only); "New memory hook (AI)" is private when any context of the item came from an app now on the private list. | D15: a private app never leaks text, even by fallback; another app's copy lands in clipboard history and cannot be kept out by us. |
| D88 | Security baseline | No user accounts; secrets with DPAPI (D17 revised); no compliance target (D1); OWASP agent skills looked up and declined (web-oriented); TLS left to the OS: TLS 1.3 when the server offers it, TLS 1.2 otherwise, as an approved exception (see "Security"), to review before publishing. | security.md sections 1, 3 and 5; Microsoft recommends not pinning TLS versions. |
| D89 | Concurrent ratings | The first rating of a card wins; a second one for the same card state is ignored silently and the notification moves on. `Cards.Reps` is the concurrency token and travels with each question. | database.md section 8; a double click or the app and a notification together must not rate twice. |
| D90 | Review queue | The session queue loads every due card in one query, without paging. | A personal notebook keeps the due list small; extends D73. |
| D91 | Column lengths | Term 1000, Meaning 2000, Sentence 2000, SurfaceForm 200, SourceApp 260 (Windows MAX_PATH) are chosen limits. | database.md section 3 asks for a recorded source. |
| D92 | Near the monthly limit | From 80 % of the limit: a warning InfoBar on the Settings spend card and one line in AI popups. | D16 "warning near the limit". |
| D93 | Prices of other providers | Each OpenAI-compatible or Gemini row has "price per million tokens (input / output)" in USD, stored in `CustomPrices` as micro-USD. | Without prices those calls cost 0 and the D16 limit never applies. |
| D94 | Fallback billing | A Claude call served by a fallback is priced per attempt at the model that ran it, and the usage row records that model. | https://platform.claude.com/docs/en/build-with-claude/refusals-and-fallback |
| D95 | Paragraph popup | Gets "Simpler" / "More detail" like the sentence popup. | D3 "every popup". |
| D96 | Formatting culture | Dates and numbers use the culture of the app's first runtime language (`ApplicationLanguages.Languages[0]`, vi-VN today). | D4: a second UI language must bring its formats with it. |
| D97 | Wording | "ứng dụng" instead of "app"; "AI" and "model" stay. | One term per concept in the Vietnamese UI. |
| D98 | Look | Native Fluent (D5) with the system accent colour and no brand colour; purposeful motion only (WinUI's built-in transitions and the D69 fades); category warmth through friendly copy, accent on the primary action and Fluent semantic colours, no mascot. Comparable products studied: see "Searches". | native-ui-design steps 2-3. |
| D99 | Theme | Settings offers Light / Dark / Use system setting (default); a change applies at once to every open window, its title bar and dialogs. | Owner's request; Windows app settings guidelines ask for an immediate change. Amends D5. |
| D100 | Minimum Windows | Windows 11 (10.0.22000.0). | Mica, DWM border and corner attributes and TLS 1.3 by default are Windows 11 features; matches README. |
| D101 | Tests for App rules | The pure logic of D70, D71 and D85 moves into Core and is tested there; no App test project. | Keeps D37's three projects. |
| D102 | Sentence splitter | The hand-written splitter stays. | Windows.Data.Text has word segmenters only; ICU4N and Catalyst are large for one feature (D36). |
| D103 | Lint | IDE1006 at warning; local constants in PascalCase (as the code writes them); `charset = utf-8`, `end_of_line = crlf` and a `.gitattributes`. | Naming rules at suggestion are not enforced in the build. |
| D104 | Template leftovers | `.vscode/`, the Unpackaged launch profile and the x86 platform are removed. | Nothing uses them; the app needs package identity. |
| D105 | Dictionary sources | The kaikki SHA-256 pin stays; using a newer dump means updating the hash on purpose, and the script says so when it fails. | A pin that never moves silently is the point of D85. |
| D106 | Agent skills and MCP | grill-me and native-ui-design installed (letrucdev/agent-skills 3f19412); analyzing-dotnet-performance, openai/skills@winui-app and Microsoft Learn MCP declined; docs are read directly. | Owner's choice. |
| D107 | Package patches | CsWin32, Anthropic, Google.GenAI and OllamaSharp patch updates in one `chore:` commit at the end of this round. | Keep fixes and upgrades apart. |
| D108 | Busy check failure | When `SHQueryUserNotificationState` fails, the reminder is sent. | A failing call must not hold reminders back forever; Windows' own Do not disturb still applies (D65). |
| D109 | Branches | Phases 1-3 were built on stacked branches (owner's choice). After this round, a fresh review and the owner's trial, `feat/phase-3-reminders` merges into `main` with `--no-ff` and the phase branches are deleted. | SKILL.md step 0. |
| D110 | Libraries in use | Recorded here because they were added without an entry: CommunityToolkit.WinUI.Controls.SettingsControls 8.3.261208 (`SettingsCard` and `SettingsExpander` for the Settings page, D48); Microsoft.Extensions.DependencyInjection 11.0.1 (app composition); Microsoft.Extensions.Logging 11.0.1 (logging, with the file provider of D86); Microsoft.Extensions.TimeProvider.Testing 11.1.0 (`FakeTimeProvider` in tests); CommunityToolkit.Mvvm 8.4.2 (observable properties and commands, D29). | Library first: each covers a concern the app would otherwise write by hand. Versions as in the project files. |

## 2026-12-18 Licence and terms of use

| # | Topic | Decision | Why |
|---|---|---|---|
| D111 | Licence | The code is under the MIT licence (`LICENSE`, copyright letrucdev). The offline dictionary keeps CC BY-SA 4.0 (D46) and is named as an exception in `LICENSE`. | Owner's choice; MIT is the common licence of comparable open-source desktop apps and leaves the ShareAlike data under its own licence. |
| D112 | Terms of use | Vietnamese terms in `TERMS.md`: no warranty, dictionary and AI output can be wrong, the user's own AI providers with their terms and costs (spending shown is an estimate), what selected text is read and sent, data only on the computer, user responsibility, limited liability, changes by commit. Settings gains a "Giới thiệu" group with the version, the source code, the terms and the licence, each card linking the file on GitHub `main`. | Owner's choice: terms both in the repository and in the app. Links instead of an in-app copy keep one text to maintain. |

## 2026-12-18 Agreeing to the terms of use

The owner's answers in the interview of 2026-12-18; the owner accepted every recommendation.

| # | Topic | Decision | Why |
|---|---|---|---|
| D113 | Agreeing to the terms | Onboarding opens with a "Chào mừng" step: a short introduction, four lines summing up the terms (no warranty, dictionary and AI can be wrong, the user's own AI providers and costs, data only on this computer), "Đọc toàn văn Điều khoản sử dụng" linking `TERMS.md` on GitHub `main` (as D112) and the box "Tôi đã đọc và đồng ý với Điều khoản sử dụng"; "Tiếp tục" is disabled until it is ticked, "Thoát ứng dụng" ends the app. `settings.json` keeps `AcceptedTermsVersion`, the effective date of the agreed terms; `TermsOfUse.CurrentVersion` in Core holds the date at the top of `TERMS.md` (a test keeps them equal). A user who finished onboarding before this, or whose agreed version is older, is asked once at start in a dialog with the same summary, link and box ("Đồng ý và tiếp tục", "Thoát ứng dụng"; no default button); not agreeing ends the app. Until the user agrees, nothing runs in the background: no selection capture, hotkey, tray icon, reminders or notification clicks, and closing the window ends the app. `TERMS.md` section 8 now says the app asks again when the terms change. | Owner's choice: an explicit agreement before any text can be read or sent, the same agreement from existing users, and a new one for each change of the terms. |
| D114 | Ending the app | "Thoát" (tray, onboarding, terms dialog) is queued on the dispatcher, then closes the selection toolbar, the popup and the main window before `Application.Exit`; their `Closing` handlers stop hiding the window once the app is exiting. | Found while testing D113: `Application.Exit` left the process running in its message loop (the main window and the popup cancel `Closing` to hide themselves, and the toolbar and popup windows created at start stay open), and a button pressed through UI Automation (Narrator, UI tests) runs inside an input-synchronous call, where the shutdown's COM calls fail with `RPC_E_CANTCALLOUT_ININPUTSYNCCALL`. |

## 2026-12-18 Phase 4a: listening and speaking in review

The owner split phase 4 in two (4a listening and speaking, 4b AI mnemonics and the widget) and asked Claude to decide
by its recommendations and build without a separate approval; each decision below was taken on that authority.
Assessment: `docs/assessment-phase-4a.md`.

| # | Topic | Decision | Why |
|---|---|---|---|
| D115 | Question types | Two new types for words, phrases and sentences: "Nghe và viết" (Dictation: the item is played by the Windows voice of the default accent, once by itself and again with "Nghe lại" or "Nghe chậm" at rate 0.6; the learner types it; compared without punctuation, so "well-known" and "well known" match and a spoken apostrophe stays) and "Đọc to" (Speak: the item is shown, "Bấm để nói" or M listens once; Windows says what it heard; "Hiện đáp án" works without speaking). They join the rotation after the existing types; the learner still rates themselves (D55). Settings > Ôn tập has a switch for each (both on); a type is asked only when its switch is on and Windows has a voice for the accent, or English (United States) speech recognition. Notifications never ask them. | D19, D20; a type that cannot work on this PC must not appear. |
| D116 | Speech recognition | `Windows.Media.SpeechRecognition` on the device: an SRGS grammar with the expected words or a GARBAGE rule, one recognition per press, 5 s initial silence, 1.2 s end silence; "Windows nghe được (chưa chắc)" when the confidence is Low. No online dictation. | D14 and D20: free, offline, no privacy prompt. Free dictation is a web service; whisper.net would add a 75-142 MB model. |
| D117 | Missing pieces | Settings shows "Chưa có nhận dạng giọng nói tiếng Anh" with "Mở cài đặt ngôn ngữ" (`ms-settings:regionlanguage`) when speaking is on but en-US recognition is missing; the listening card says when no voice exists. A denied microphone shows "Mở cài đặt micro" (`ms-settings:privacy-microphone`) under the question. | The learner must know why a switched-on type never appears. |
| D118 | Schema | `ReviewLogs.QuestionType` allows `Dictation` and `Speak` (generated migration `AudioQuestions`; SQLite rebuilds the table). Tested first on a copy of the owner's database: row counts unchanged, foreign keys intact. | Conventions: enums are stored by name with a CHECK constraint. |

## 2026-12-18 Phase 4b: memory hooks for every item, word-of-the-day widget

The owner's answers in the interview of 2026-12-18; the owner took every recommended option. Assessment:
`docs/assessment-phase-4b.md`.

| # | Topic | Decision | Why |
|---|---|---|---|
| D119 | Memory hooks for every item | "Tạo mẹo nhớ mới (AI)" is offered for every item (D82 is lifted), on the notebook detail and on the review answer, for words, phrases, sentences, structures, grammar points and tenses. A split button picks the style: "Để AI chọn kiểu" (default), "Gốc từ" (for sentences and grammar "Mẫu câu", a short formula of the structure), "Liên tưởng âm thanh" (a Vietnamese sound-alike) and "Câu chuyện, hình ảnh". The AI runs only when pressed (D7) and the private-app rule applies (D87). Hook requests skip the AI result cache, so each press brings a new hook; their cost is still recorded. No hook is made automatically when an item becomes "Often forgotten". | D21, D22: a learner who fails an item in review wants a new angle there, not only for leeches; a cached answer would repeat the hook just turned down. |
| D120 | Keeping the old hook | An item without a hook keeps the first one at once. Otherwise the new hook is shown under "Mẹo mới" with "Dùng mẹo này" and "Giữ mẹo cũ"; the stored hook changes only on "Dùng mẹo này". No history of hooks. | A worse hook must never silently replace a better one. |
| D121 | Widget host | The widget provider (`IWidgetProvider`) lives in the app's own process, registered as an out-of-process COM class (`com:ExeServer` with `-RegisterProcessAsComServer`, `CoRegisterClassObject` from a thread-pool thread) in every run, so the board talks to a running app. Microsoft documents only a separate exe; the app already serves toast activation from its own exe. | Owner's choice: one process, the existing services and privacy rules. |
| D122 | Widget content | One definition, "Từ của ngày", sizes small and medium. It shows a word or phrase and its meaning, never a context sentence, and never an item with a sentence from a private app (or an unknown app, D71). Small: the term and one button, "Hiện nghĩa", then "Ôn ngay". Medium: kind and status, the term, the meaning once turned over, "Hiện nghĩa" and "Ôn ngay (n)". No rating on the widget, so the FSRS schedule never changes there. | The widget may sit on the lock screen; D27 asks for passive exposure, and the review still happens in the app. |
| D123 | Which item | The due word or phrase overdue the longest; it stays until it is reviewed (in the app or a notification) or for 3 hours, then the next one in order is shown. With nothing due, the learned word or phrase due soonest, captioned "Chưa có mục đến hạn". An empty notebook says so; before the terms are agreed to (D113) the widget only says to open EasyEnglish and reads nothing. Each widget keeps the item, the time it was shown and whether it was turned over in its `CustomState`. | Owner's choice; `CustomState` is the platform's per-widget storage, so no new file is needed. |
| D124 | Widget-only process | When the board starts the app, it runs only the widget: no window, tray icon, capture, hotkey or reminders. It ends one minute after the board last showed a widget. Opening the app (Start, a second launch) or pressing a widget button turns it into the full app in the same process; a launch by Windows startup starts the services without a window. | The user may have pressed "Thoát"; the widget must not bring capture back. |

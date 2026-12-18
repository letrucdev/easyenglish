# Assessment: fixes after the second research-first review

Status: approved 2026-12-18; the owner accepted every recommendation (decisions D86-D109) and asked for the theme to
apply at once. Written before any code.

## Problem

The second research-first review of `feat/phase-3-reminders` (phases 1-3, after the D70-D85 fixes) found about 70
must-fix items. The worst, with a concrete case each:

- A Groq row whose endpoint was typed as `http://api.groq.com/openai/v1` sends the Groq key to api.openai.com as
  soon as Settings opens: `ProviderRowViewModel.LoadModelsAsync` drops the endpoint check and the OpenAI SDK falls
  back to its default host.
- A selection in an app on the private list is still copied with Ctrl+C when UI Automation cannot read it; the copy
  lands in Windows clipboard history (and the cloud clipboard when sync is on), against D15.
- A review notification button clicked twice rates the card twice: two `ReviewLogs` rows, `Reps` + 2 and possibly a
  false lapse, because nothing guards the card write.
- Choosing Dark in Settings does nothing until the app restarts.

The rest are convention, database, UI, business and record findings, each listed under "What changes".

## Versions in use

.NET 10 (SDK 10.0.404), Windows App SDK 2.7.2, EF Core 10.0.16 with Microsoft.Data.Sqlite (SQLite 3.54.0),
Microsoft.Extensions.AI 11.1.0, Anthropic 13.21.0, OpenAI via Microsoft.Extensions.AI.OpenAI 11.1.0, Google.GenAI
2.5.0, OllamaSharp 5.5.3, CommunityToolkit.Mvvm 8.4.2, CommunityToolkit.WinUI.Controls.SettingsControls 8.3.261208,
H.NotifyIcon.WinUI 2.4.1, Microsoft.Extensions.DependencyInjection and Logging 11.0.1, CsWin32 0.3.371,
System.Security.Cryptography.ProtectedData 10.0.16, Fsrs.Sharp 2.0.0, DiffPlex 1.9.0, MSTest 4.5.3,
Microsoft.Extensions.TimeProvider.Testing 11.1.0. Patch updates (D107) at the end: CsWin32 0.3.374, Anthropic
13.22.0, Google.GenAI 2.6.0, OllamaSharp 5.5.6.

## Technical concerns

| Concern | Choice | Source (official) |
|---|---|---|
| Theme change at run time | `FrameworkElement.RequestedTheme` on each open window's `Content` root (ThemeResource references are re-evaluated); `Application.RequestedTheme` is no longer set at startup, because it throws after start and pins `ElementTheme.Default`; caption buttons through `AppWindowTitleBar.PreferredTheme` and their colours set again after a change; ContentDialogs take the root's `ActualTheme`; Mica and acrylic follow the element theme through the default backdrop configuration | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.application.requestedtheme , https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.frameworkelement.requestedtheme , https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.windowing.appwindowtitlebar.preferredtheme , https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.media.systembackdrop.getdefaultsystembackdropconfiguration , https://learn.microsoft.com/windows/apps/design/app-settings/guidelines-for-app-settings |
| Lost updates on a card | EF Core application-managed concurrency token on `Cards.Reps` (raised by every answer and lookup); `DbUpdateConcurrencyException` means "already answered" | https://learn.microsoft.com/ef/core/saving/concurrency |
| Duplicate save of a term | Catch `SqliteException.SqliteExtendedErrorCode` 2067 (`SQLITE_CONSTRAINT_UNIQUE`) and merge in a fresh context; the AI cache catches 1555 (`SQLITE_CONSTRAINT_PRIMARYKEY`) only | https://learn.microsoft.com/dotnet/api/microsoft.data.sqlite.sqliteexception.sqliteextendederrorcode , https://www.sqlite.org/rescode.html |
| Atomic undo | `Database.BeginTransactionAsync` around `ExecuteDeleteAsync` and `SaveChangesAsync` | https://learn.microsoft.com/ef/core/saving/execute-insert-update-delete , https://learn.microsoft.com/ef/core/saving/transactions |
| Import enums | `JsonStringEnumConverter(allowIntegerValues: false)` | https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonstringenumconverter.-ctor |
| Money in the UI | `decimal` through one `Pricing` helper pair | https://learn.microsoft.com/dotnet/api/system.decimal |
| Fallback billing | Price each entry of `usage.iterations` at the model that ran it, read from `ChatResponse.RawRepresentation` (`BetaMessage`); record `ChatResponse.ModelId` | https://platform.claude.com/docs/en/build-with-claude/refusals-and-fallback |
| Fade easing | `CubicEase { EasingMode = EaseOut }.Ease(progress)` | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.media.animation.easingfunctionbase.ease |
| Window icon | `Path.Combine(AppContext.BaseDirectory, ...)` | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.windowing.appwindow.seticon |
| Injected Ctrl+C | Check the count `SendInput` returns (UIPI blocks are not reported) | https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-sendinput |
| Clipboard history | Private apps get no Ctrl+C fallback at all; another app's copy cannot be kept out of history by us | https://learn.microsoft.com/windows/win32/dataxchg/clipboard-formats |
| TLS | No `SslProtocols` set: the OS decides (Windows 11 Schannel enables TLS 1.3 by default); TLS 1.3 is RFC 9846, BCP 195 is RFC 9852, RFC 9325, RFC 8996 (checked 2026-12-18) | https://learn.microsoft.com/dotnet/core/extensions/sslstream-best-practices , https://learn.microsoft.com/windows/win32/secauthn/protocols-in-tls-ssl--schannel-ssp- , https://www.rfc-editor.org/info/rfc9846 , https://www.rfc-editor.org/info/bcp195 |
| Manifest text | `Description="ms-resource:AppDescription"` | https://learn.microsoft.com/windows/apps/windows-app-sdk/mrtcore/localize-strings |
| Formatting culture | `CultureInfo.GetCultureInfo(ApplicationLanguages.Languages[0])` | https://learn.microsoft.com/windows/apps/design/globalizing/manage-language-and-region |
| Screen-reader headings | `AutomationProperties.HeadingLevel` in the shared text styles | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.automation.automationproperties.headinglevel , https://learn.microsoft.com/windows/apps/design/accessibility/landmarks-and-headings |
| Serialised saves | `ConfigureAwaitOptions.SuppressThrowing \| ContinueOnCapturedContext` on the previous turn | https://learn.microsoft.com/dotnet/api/system.threading.tasks.configureawaitoptions |
| Naming rules in the build | `dotnet_diagnostic.IDE1006.severity = warning` with `EnforceCodeStyleInBuild` | https://learn.microsoft.com/dotnet/fundamentals/code-analysis/style-rules/naming-rules |
| XAML checks | `System.Xml.Linq.XDocument.Load(path, LoadOptions.SetLineInfo)` in `check-layout.ps1` | https://learn.microsoft.com/dotnet/api/system.xml.linq.xdocument.load |

## Searches

Official documentation (opened directly, 2026-12-18): every page in the table above, plus
https://learn.microsoft.com/dotnet/core/extensions/logging-providers (no built-in file provider; third-party only),
https://learn.microsoft.com/uwp/api/windows.data.text (word segmenters only, no sentence segmenter) and
https://learn.microsoft.com/ef/core/what-is-new/ef-core-9.0/breaking-changes (pending model changes check).

Tutorials and guides, each with the official page that covers the same point: WinUI Gallery `ThemeHelper.cs` and
`TitleBarHelper.cs` (https://github.com/microsoft/WinUI-Gallery) for looping over open windows and re-setting caption
colours, next to the FrameworkElement and AppWindowTitleBar pages above; the official pages do not say whether
`PreferredTheme` alone recolours caption buttons over an extended title bar, so the app sets them and the result is
checked on a screenshot.

Comparable products (native-ui-design step 2), opened 2026-12-18:

| Product | URL | What it shows |
|---|---|---|
| Easydict for Windows (WinUI 3) | https://github.com/xiaocang/easydict_win32 | Floating button after a selection opens a compact window; follows the Windows theme; plain copy. |
| STranslate | https://github.com/ZGGSONG/STranslate , https://stranslate.zggsong.com/ | Selection or hotkey translation, results per service, settings for services and hotkeys. |
| Anki desktop | https://docs.ankiweb.net/studying.html | Due counts by state, "Show answer", then Again / Hard / Good / Easy with their intervals. |
| Duolingo (personality reference) | https://blog.duolingo.com/hub/design/ | Warm, colourful, mascot-led; its look is not carried over (D98). |
| Windows app settings guidelines | https://learn.microsoft.com/windows/apps/design/app-settings/guidelines-for-app-settings | One column of SettingsCards; theme combo "Light / Dark / Use system setting" applied immediately. |

Agent skills (`npx skills find`, run 2026-12-18): see the table under "Agent skills".

## Library tooling

- `dotnet ef migrations add` (or `has-pending-model-changes`) for the concurrency token; it changes the model
  snapshot only, no DDL.
- `dotnet format`, `tools/check-layout.ps1`, `winapp run` and `winapp ui screenshot` for checks.
- MCP servers: Microsoft Learn MCP considered and declined by the owner (D106); docs are read directly.

## Agent skills

| Library or area | Skill found (source, installs) or none | Owner's decision |
|---|---|---|
| WinUI / Windows App SDK | microsoft/WinAppCli winui-* (installed, D39); openai/skills@winui-app 3.9K | Keep installed ones; decline winui-app (D106) |
| UI design | letrucdev/agent-skills@native-ui-design (installed) | Use (D106) |
| EF Core | dotnet/skills@optimizing-ef-core-queries 9.7K (installed) | Use |
| SQLite | martinholovsky SQLite Database Expert 3.5K (community) | Docs only |
| Performance | dotnet/skills@analyzing-dotnet-performance 8.1K | Decline (D106) |
| Tests | test-authoring, dotnet-test-runner (installed); dotnet/skills@writing-mstest-tests 5.6K | Keep installed ones |
| P/Invoke | dotnet-pinvoke (installed); dotnet/msbuild@cswin32-interop 10 | Keep installed one |
| Security | usestrix/strix@owasp-top-10-testing 22.2K, microsoft/hve-core@owasp-top-10 1.5K, agamm/claude-code-owasp 3.2K (web-oriented) | Docs only (D88) |
| CommunityToolkit.Mvvm | codewithmukesh/dotnet-agent-kit@desktop-mvvm 1K, github/awesome-copilot@mvvm-toolkit 126 (not the maintainers') | Docs only |
| Microsoft.Extensions.AI | managedcode/dotnet-skills@microsoft-extensions-ai 43 | Docs only |
| Anthropic SDK | claude-api (bundled with Claude Code) | Use |
| OpenAI .NET, Google.GenAI, OllamaSharp, H.NotifyIcon, SettingsControls, Fsrs.Sharp, DiffPlex | none for these .NET packages | Docs only |
| Accessibility (Windows) | none of quality (badhansen windows-accessibility-review 2) | Docs only |
| Secrets (DPAPI) | none relevant | Docs only |

## Security

- Authentication: none, a single local Windows user; authorization: none. Secrets: API keys with DPAPI CurrentUser
  (D17 revised, D70), https://learn.microsoft.com/dotnet/api/system.security.cryptography.protecteddata .
- Compliance: none (personal use, D1); revisit before publishing.
- Standards cited: OWASP ASVS 5.0.0 (V13 Configuration, V14 Data Protection), https://asvs.owasp.org/ ; TLS 1.3
  RFC 9846 and BCP 195, checked 2026-12-18.
- TLS 1.2 stays allowed for servers that lack TLS 1.3, as an approved exception (D88): user-supplied
  OpenAI-compatible and remote Ollama endpoints may not offer 1.3; Windows' TLS 1.2 is configured by the OS in line
  with RFC 9325, TLS 1.0 and 1.1 are off by default on Windows 11; it applies only when the server cannot negotiate
  1.3; approved by the owner on 2026-12-18, to be reviewed before the app is published.

## Database

- Naming (D30) and date-times (D31) unchanged; no new table or column.
- `Cards.Reps` becomes an application-managed concurrency token (snapshot only). Answers and lookups carry the
  expected `Reps`; a mismatch or `DbUpdateConcurrencyException` returns "already answered" (D89).
- `NotebookService.SaveAsync` maps `SQLITE_CONSTRAINT_UNIQUE` to the merge path (D11); `UndoAsync` runs in one
  transaction and restores the card only while `Reps` still equals the value after the save.
- `AnalysisService` treats only `SQLITE_CONSTRAINT_PRIMARYKEY` as "already cached"; other failures are logged as
  errors.
- The review queue stays loaded in one query (D90, an extension of D73); `HasDueAsync` and `HasActivityAsync` use
  `AnyAsync`.
- Column lengths recorded as chosen limits (D91).
- Concurrency tests: two contexts rating the same card; two saves of the same new term; a review between a save and
  its undo.

## Options

1. Fix everything on `feat/phase-3-reminders` in commits by area (security, database, business, UI, conventions,
   records), as the D70-D85 round did. Fits D33 and the owner's answer.
2. A new branch `fix/review-round-2`. Declined by the owner.

## Choice and why

Option 1. Each fix uses the installed library or platform API named in "Technical concerns"; new code only where no
API exists (the near-limit check, the per-row price fields, the theme loop over windows).

## What changes

**Security**
- `ProviderEndpoint.TryGetUsable` in Core, used by `ProviderRowViewModel.LoadModelsAsync` and
  `AiConfigurationSource`: a key is never sent when the endpoint is invalid or needs https.
- `ClipboardSelectionReader.MayCopy` refuses private apps (D87); a late copy after the deadline is still restored.
- Key files: every row that leaves settings removes its keys; rows with no model yet are kept; onboarding replaces
  only its own row; at start, key files without a row are deleted.
- Memory hook requests are private when any context of the item came from an app now on the private list (D87).
- Cached chat clients reset after a key is saved, changed or removed.

**Database**: as listed under "Database".

**Business**
- D16 near-limit warning at 80 % (D92): InfoBar on the spend card, one line in AI popups, Core test.
- Per-row prices for OpenAI-compatible and Gemini models (D93), written to `CustomPrices` in micro-USD; the false
  comment in `Pricing.cs` goes.
- Fallback calls priced per iteration at the model that ran it (D94).
- Paragraph popup gets "Simpler" / "More detail" and the footnote (D3, D95).
- Tray menu shows Pause or Resume from `capture.IsPaused` when it opens.
- A failed save unticks its box; `SaveSlot` no longer replays an old failure.
- Theme picker applies at once to every open window, title bar and dialogs; "System" follows Windows (D99); the
  "after restart" text goes.
- THIRD-PARTY-NOTICES: ShareAlike for `en-vi.db`, ECDICT's MIT notice, packaged with the app, licence link in
  Settings.

**UI**
- Headings: `HeadingLevel` in `PageTitleTextStyle` (1), group, card and detail headers (2), popup section labels (3).
- Popup section labels in sentence case with Body Strong; "A · B" strings rewritten as headings with captions or
  sentences; `Pair` removed where it joins label and fragment.
- Accessible names for composed buttons, per-row remove buttons, weekday toggles (full day name) and rating buttons
  (interval as HelpText); notebook row name includes "Hay quên".
- Running-apps dialog sized from the window; typed-answer diff wraps; weekday toggles use `MinWidth`.
- Page divider instead of `MenuFlyoutSeparator`; red remove-app icon; text styles instead of `FontWeight`; theme
  brush instead of `Transparent`.
- Shared resources: value widths 200/320, onboarding width, glyphs, spacing on the 4 px grid; shared controls and
  styles for the app identity row, the "Add app" button, popup sections, secondary captions and step numbers;
  `AppRowViewModel` exposes the exe path and the view loads the icon.
- Wording: "ứng dụng" instead of "app" (D97); dates and numbers in the app language's culture (D96).

**Conventions**
- `IPopupHost` removed; views take `PopupWindow`.
- Icon path, platform easing, `SetEvent` in `finally`, non-throwing file logger (D86), `TryEnqueue` with `Forget`,
  `SendInput` result checked, named values (`FocusSessionManager` type name, money format, regex timeout, suffixes,
  dictionary builder separators), hotkey label and manifest description in `Resources.resw`, text templates in
  `Texts`, double money conversion replaced, OpenAI connection helper, one "due" rule, import enums validated, dead
  and test-only members removed, `partial` dropped.
- Template leftovers: `.vscode/`, the Unpackaged launch profile, the x86 platform and its publish profile, duplicated
  `Nullable` / `ImplicitUsings` (D104).
- `.editorconfig`: IDE1006 at warning, local constants in PascalCase, `charset = utf-8`, `end_of_line = crlf`; a
  `.gitattributes` (D103).
- `check-layout.ps1` reads XAML with `XDocument`; the look-back is named.
- Minimum Windows 11 (10.0.22000.0) in the csproj and manifest (D100).
- App rules testable in Core (D101): key file naming and the legacy move plan, private and excluded app rules over
  lists, the provider row filter.

**Tests** (each fails without its change): endpoint guard, private app routing for memory hooks, near-limit warning,
custom prices, fallback pricing, concurrent rating, concurrent save, undo after a review, import with an integer
enum, D54 local day in Hanoi time, key file naming and orphan cleanup, private and excluded rules.

**Records**: decisions D86-D109; `docs/conventions.md` (layers, texts holders, named values, naming, date-times,
branches and commits, check commands) linked from README; phase 1 assessment marked approved with Q1-Q7 and the
D39 skill decisions; the stale FSRS open item closed; phase 2 assessment completed with technical concerns, tooling
and skills; source trust classes and URLs added to the earlier searches; libraries added without a record listed;
D45 wording aligned with D50; README minimum Windows version.

## Decisions (approved 2026-12-18)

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

## Open questions for the owner

None beyond approving this assessment.

## Implementation notes (2026-12-18)

- The `Cards.Reps` concurrency token needed no migration: `dotnet ef migrations has-pending-model-changes` reports no
  model change.
- A long typed answer scrolls sideways instead of wrapping: wrapping letter segments needs a wrap panel, which only a
  new package (CommunityToolkit.WinUI.Controls.Primitives) offers; answers are single words or phrases (D53). Adding
  the package is left for the owner to decide.
- The live theme change was checked in the running app (Light, Dark and "Use system setting", title bar included).
  Pages were checked at 1100 px and 480 px; the popups need a real selection and were not captured.

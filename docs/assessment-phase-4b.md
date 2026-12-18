# Assessment: phase 4b (AI memory hooks for every item, word-of-the-day widget)

Status: decided with the owner in the interview of 2026-12-18 (every recommended option taken); decisions D119-D124.
Written before the code.

## Problem

- A memory hook can be asked for again only on an item tagged "Often forgotten", only in the notebook, and only in
  one style the AI picks (D56, D82). A learner who fails "take off" twice in a session cannot ask for a better hook
  there, and a sentence or grammar point never gets one. A new hook also replaces the old one at once, even when the
  old one was better.
- Between sessions nothing shows the notebook (D27): an item is seen only when the learner opens the app or answers a
  reminder.

## Versions in use

.NET 10, Windows App SDK 2.7.2 (its `Microsoft.WindowsAppSDK.Widgets` part ships `Microsoft.Windows.Widgets.Providers`),
CsWin32 0.3.374, EF Core 10.0.16 (SQLite), Microsoft.Extensions.AI through the existing `AnalysisService`, MSTest 4.5.3.
No new package.

## Technical concerns

| Concern | Choice | Source |
|---|---|---|
| Widget provider | `IWidgetProvider` implemented in the app, registered as a COM class with `CoRegisterClassObject` (CLSCTX_LOCAL_SERVER, REGCLS_MULTIPLEUSE) through CsWin32, content pushed with `WidgetManager.UpdateWidget`, state kept per widget in `CustomState` and recovered with `GetWidgetInfos` | https://learn.microsoft.com/windows/apps/develop/widgets/implement-widget-provider-cs , https://github.com/microsoft/WindowsAppSDK-Samples/tree/main/Samples/Widgets/cs-console-packaged |
| Manifest | `com:ExeServer` with `-RegisterProcessAsComServer` and `uap3:AppExtension Name="com.microsoft.windows.widgets"` with one definition, sizes small and medium | https://learn.microsoft.com/windows/apps/develop/widgets/widget-provider-manifest |
| Card | Adaptive Card 1.5 template with `${}` binding and `$when`; texts come from `Resources.resw` through the data JSON; `Action.Execute` verbs reach `OnActionInvoked`; at most 1 action on small and 3 on medium | https://learn.microsoft.com/windows/apps/develop/widgets/widgets-create-a-template , https://learn.microsoft.com/windows/apps/design/widgets/widgets-interaction-design |
| Calls from the board | The provider is a CsWinRT object (agile), so the board's calls arrive on COM threads: it reads data through `IDbContextFactory` and posts window work to the dispatcher | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.widgets.providers.iwidgetprovider |
| Hook styles | One `HookStyle` enum; the prompt names the style; no structured-output change | Project code (`Prompts`, `AnalysisService`) |
| A new hook each press | Hook requests skip the AI result cache (read and write); usage is still recorded | Project code (D7 revised: AI only on request) |

## Searches

| Need | Found | Class |
|---|---|---|
| How a C# widget provider is built | Microsoft tutorial (updated 2026-12-03) and the `cs-console-packaged` sample: separate console exe, class factory, `-RegisterProcessAsComServer` | Official documentation, official sample |
| Provider in the same exe as a WinUI app | Not documented by Microsoft; a 2022 community post does it with a custom `Main` (https://nicksnettravels.builttoroam.com/windows-widget/). The app already serves toast activation from its own exe the same way | Tutorial |
| Known issues | WindowsAppSDK #6797 (open): a packaged provider process without a window is reported as hung during package updates; the tutorial's note that the ellipsis menu stops responding after the customization card (not used here) | Official issue tracker, official documentation |
| Store or sideload | Sideloaded packages show widgets with Developer Mode on (sample README, WindowsAppSDK #4041); the app already needs Developer Mode | Official sample, official issue tracker |
| Regions, lock screen | Adaptive Card widgets have no EEA limit; small widgets on the lock screen are an Insider feature without developer documentation (Windows Insider blog, 2025-02-03) | Official documentation, official blog |
| Alternatives | Taskbar badge (`BadgeNotificationManager`), shows a number only; rejected by the owner | Official documentation |

## Library tooling

No CLI generates a widget provider; the provider, factory and template are written after the official sample, adapted
to CsWin32 for the COM calls (D110 lists CsWin32). No MCP server is configured for Windows App SDK (D106).

## Agent skills

| Area | Skill found | Decision |
|---|---|---|
| Windows widgets | None (`npx skills find "windows widget"`, `"windows widgets adaptive cards"`: only Teams Adaptive Cards, a different host) | Official documentation only |
| WinUI 3 | winui-design, winui-code-review, winui-dev-workflow (installed) | Used |

## Database

No schema change. The hook stays one JSON document in `Items.MemoryHookJson` (D56). The widget reads cards and items
with existing indexes (`Cards.Due`); candidates are read in pages ordered by `Due`, and the private-app rule (D87,
`ProcessRules.AnyFromPrivateApp`) is applied to each page in memory, because process names are compared without
".exe" and ignoring case, which SQL would repeat by hand.

## Options

1. **Provider inside the running app** (chosen by the owner): one process, the services and settings it already has;
   when the app is not running, the board starts it in a widget-only mode. Fits D113 (nothing in the background before
   the terms) and the existing toast COM server.
2. Separate provider exe in the package: two processes reading SQLite, a second composition root, and #6797 applies
   to it in full.
3. Taskbar badge only: tiny, but shows no item (rejected).

## Choice and why

Option 1, as the owner chose: smallest change that reuses the composition, the data access and the privacy rules.

## What changes

- Core: `HookStyle`; `Prompts.MemoryHookContext` with the item kind and style, a task text for any item;
  `AnalysisService.CreateMemoryHookAsync` takes them and never caches hooks; `WordOfTheDayService` picks the item.
- App: `MemoryHookPanel` control and `MemoryHookViewModel` (styles, preview, "Dùng mẹo này" / "Giữ mẹo cũ") on the
  notebook detail and the review answer; `Widgets/` provider, factory, registration, template; widget-only mode in
  `App`; manifest extensions and provider assets.
- Tests: style and kind in the prompt, hooks bypass the cache, widget pick (oldest due, rotation after 3 hours,
  learned item when nothing is due, private items skipped, empty notebook).
- Docs: D119-D124, README, this file.

## Checked

- A new hook in the notebook: the first one is kept at once; "Gốc từ" then shows a proposal under the current hook,
  and "Giữ mẹo cũ" leaves the stored hook unchanged (wide and 480 px).
- The widget class started through COM (`CoCreateInstance` of its CLSID): the app starts with
  `-RegisterProcessAsComServer -Embedding`, shows no window and ends about a minute later; opened from Start while
  running for the widget, the same process shows the main window and keeps running.

## Not verified

- The card on the Widgets board itself, and the board's screenshot asset (`Assets/Widgets/WordOfTheDayScreenshot.png`
  is a placeholder copy of the wide tile until a real capture exists): the board could not be opened from the
  automated session.
- Whether the board brings the main window to the front after "Ôn ngay" (foreground rules for a process called
  through COM).
- How the board behaves when it calls a provider whose process ended after the idle minute (D124); it is expected to
  start the app again.
- The lock screen: needs a Windows build that has the feature.
- The hook panel on a review answer: nothing was due on this PC; it is the same control as on the notebook detail.

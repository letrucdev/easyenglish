# Assessment: phase 3 (reminders, review inside notifications, weekly report)

Status: approved 2026-12-16; the owner accepted every recommendation (decisions D62-D68). Written 2026-12-16 before any code.

## Problem

Phase 2 schedules every saved item with FSRS, but the learner has to remember to open the Review page. A concrete
case: on Wednesday at 20:30 "take off" and two other words are due; nothing tells the learner, they stay due for days,
and FSRS records them as forgotten. Phase 3 brings them to the learner (D23, D24, D26): a Windows notification at
the times the learner chose, up to 3 questions answered inside the notification without opening the app, and a
summary of the week on Sunday evening. It must not interrupt a presentation, a full-screen game or a Focus session.

## Scope (from D23, D24, D26, D32)

- Reminders: several times a day on chosen weekdays, sent only when something is due, repeated once if ignored,
  held back while the learner should not be disturbed.
- Review in notifications: question (with a text box for typed questions), then the answer with Again / Hard /
  Good / Easy, at most 3 items per reminder, then "Continue in app" if more are due.
- Weekly report: a notification at the end of the week with items learned, retention and the most forgotten items.
- Out of scope: word of the day and the widget, listening and speaking (phase 4, D32).

## Versions in use

.NET 10, Windows App SDK 2.7.2 (app notifications are part of it), CsWin32 0.3.371, EF Core 10.0.16 (SQLite),
H.NotifyIcon.WinUI 2.4.1, MSTest 4.5.3. No new package is needed.

## Technical concerns

| Concern | Choice | Source |
|---|---|---|
| Showing notifications, buttons, text box | Windows App SDK `AppNotificationManager` and `AppNotificationBuilder` (`AddTextBox`, `AddButton(...).SetInputId`, `AddArgument`, `SetTag`/`SetGroup`, `MuteAudio`); at most 5 buttons, 5 inputs, 3 text lines | https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-content , https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-schema |
| Activation by a click | Packaged app: `desktop:ToastNotificationActivation` + `com:ExeServer` entries in the manifest; `NotificationInvoked` is attached before `Register()`, and `Register()` runs before `GetActivatedEventArgs()` in our single-instance `Main` (open bug #2961 crashes otherwise). A click never opens a window unless we show one; "Continue in app" does. Handle both cold-start kinds (`AppNotification` and `Launch`), since the docs disagree. | https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-quickstart , https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.appnotificationmanager.register , https://github.com/microsoft/WindowsAppSDK/issues/2961 |
| Question, then answer, in the same notification | Replace by showing a new notification with the same Tag and Group, muted. Try `afterActivationBehavior="pendingUpdate"` (raw XML) so it stays on screen between steps; if it does not work with Windows App SDK activation, the follow-up notifications use the Reminder scenario, which stays until acted on (they only follow a click, so they never break into a quiet time). | https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-pending-update , https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.builder.appnotificationscenario |
| When to send | A timer in the running app (it starts with Windows and lives in the tray, D25). Windows App SDK has no scheduling API (#5050); `ScheduledToastNotification` works for packaged apps but its content is fixed in advance, it cannot check what is due or whether the learner is busy, and it drops a notification more than 5 minutes late. | https://github.com/microsoft/WindowsAppSDK/issues/5050 , https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-scheduled |
| Do not disturb | `SHQueryUserNotificationState` must return `QUNS_ACCEPTS_NOTIFICATIONS` (it reports full-screen, Direct3D games, presentation mode, locked screen, the first hour after sign-in) and `FocusSessionManager.IsFocusActive` must be false (checked only where `IsSupported`). The first reminder uses the default scenario, so Windows' own Do not disturb sends it silently to Notification Center (there is no API to read that toggle, and the Reminder scenario would break through it). | https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shqueryusernotificationstate , https://learn.microsoft.com/uwp/api/windows.ui.shell.focussessionmanager , https://support.microsoft.com/windows/notifications-and-do-not-disturb-in-windows-feeca47f-0baf-5680-16f0-8801db1a8466 |
| "Ignored" | No dismissed event exists. Ignored = still listed by `AppNotificationManager.GetAllAsync()` (it went to Notification Center unanswered) and no review answered since; dismissed = gone, so no repeat. | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.appnotificationmanager |
| Notifications turned off | `AppNotificationManager.Default.Setting`; Settings shows an info bar with a button to `ms-settings:notifications` when it is not `Enabled`. | https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.windows.appnotifications.appnotificationsetting |
| Local times, weekdays, daylight saving | Reminder times are local wall-clock times, computed with `TimeProvider.LocalTimeZone`; a time that does not exist on a daylight-saving day moves to the first valid minute after it. Sleep and resume: the timer is re-armed from the clock on every tick, not from elapsed time. | https://learn.microsoft.com/dotnet/api/system.timezoneinfo.isinvalidtime |
| Week boundaries | Monday 00:00 to Sunday 24:00, local time (ISO 8601 week). | https://www.iso.org/iso-8601-date-and-time-format.html |

## Searches

| Need | Found | Notes | Class |
|---|---|---|---|
| Notification API | Windows App SDK app notifications (installed) | Quickstart, content, schema, pending update, scheduled pages above. Known open issues: #2961 (crash without `Register()` before `GetActivatedEventArgs()`), #2894 (`REGDB_E_CLASSNOTREG` without the manifest COM entry), #3437 (a process that exits right after `Show()` may lose it). | Official documentation (learn.microsoft.com and the Windows App SDK issue tracker) |
| Scheduling | Windows App SDK #5050 (open), `ScheduledToastNotification` (Windows SDK) | Rejected as the main path, see Options. | Official documentation (issue tracker and learn.microsoft.com) |
| Busy and Focus state | `SHQueryUserNotificationState` (Win32 via CsWin32), `FocusSessionManager` (WinRT) | Both platform APIs; no library needed. | Official documentation (learn.microsoft.com, pages under "Technical concerns") |
| Weekly statistics | Existing `ReviewLogs` with the `ReviewedAt` index added in phase 2 for this report | Retention as Anki's "true retention": share of answers on cards in the Review state that were not Again. https://docs.ankiweb.net/stats.html | Official documentation (Anki manual) |

Agent skills: see "Library tooling and agent skills".

## Library tooling and agent skills

- `winapp run` and `winapp ui` for running and checking the Settings card; notifications are checked by hand, with a
  "Send a test reminder" button.
- Skills in use: `winui-design`, `winui-dev-workflow`, `winui-ui-testing`, `test-authoring`, `optimizing-ef-core-queries`.

## Database

No schema change. The report reads `ReviewLogs` (by `ReviewedAt`, index exists) joined to `Items` for the most
forgotten terms. What was last sent (the last reminder time, the last weekly report's week) is app state, not
notebook data: it goes next to `settings.json` in a small `reminder-state.json`.

## Options for sending reminders

1. **Timer in the running app** (recommended). Content is built at send time (what is due now, the first question),
   the busy and Focus checks run before sending, a held-back reminder is sent when the learner is free. Needs the app
   running, which it is when "Start with Windows" is on; the Reminders card says so when it is off.
2. **Scheduled notifications registered ahead** for the next 7 days. Arrive even if the app is closed, but cannot say
   how many items are due, cannot skip an empty day, ignore the busy state and are dropped after 5 minutes.
3. Both: scheduled notifications as a fallback when the app is closed. Two paths to keep consistent for a case the
   tray app already avoids; not recommended.

## Choice and why

Option 1 with platform APIs only: it is the only one that can meet D23 (skip when nothing is due, hold back while
busy) and D24 (a question built from the current queue).

## What changes

- Core: `Reminders/ReminderSchedule` (next time from times and weekdays, daylight saving, catch-up rule),
  `Reminders/ReminderPolicy` (send, hold back, repeat, drop), `Review/WeeklyReportService` (learned, reviews,
  retention, most forgotten, days studied), `ReviewService` queue of due cards for notifications (no new items, max 3).
- App: manifest COM activation entries; `Program.Main` registers notifications before reading the activation;
  `Notifications/NotificationService` (show, replace, remove, read clicks), `Notifications/NotificationReview`
  (question, answer, rating, next, "Continue in app"), `Notifications/ReminderHost` (timer, busy check, state file),
  Settings "Reminders" section, tray tooltip with the next reminder time, Vietnamese texts in `Resources.resw`.
- Tests: schedule across weekdays, midnight and daylight saving; policy (nothing due, busy then free, ignored then
  repeated once, dismissed, missed while asleep); weekly report numbers on a seeded database in the local week;
  notification queue takes due cards only and at most 3.
- Docs: decision log (D62 onward), README (reminders need "Start with Windows" and notifications on).

## Open questions for the owner

1. **Where reminders are set**: a "Reminders" section in Settings (recommended, next to the review settings), or a
   separate "Reminders" page in the navigation?
2. **Default times**: 12:30 and 21:00 every day (recommended), or other times and days? The learner can add and remove
   times (up to 6) and untick weekdays; removing a time asks first (D50).
3. **Repeat if ignored**: once, 30 minutes later (recommended), or a different delay or number of repeats?
4. **Missed reminders** (computer asleep or off at the time): send one when the computer is back if the missed time
   was within the last hour (recommended), always send one on return the same day, or skip?
5. **Busy** (full screen, game, presentation, Focus): hold the reminder until the learner is free, at most until the
   next reminder time (recommended), or skip it?
6. **What notifications ask**: due reviews only, new items stay in the app where their meaning is first shown
   (recommended), or new items too? Meaning questions show the term and sentence with a "Show answer" button; typed
   questions show a text box.
7. **Weekly report**: Sunday at 20:00 (recommended) or another day and time; content: items learned, reviews done,
   retention, days studied, the 3 most forgotten items (recommended). Also show the same numbers as a "This week"
   card on the Home page (recommended), or only the notification?

## Answers (2026-12-16)

1. A "Reminders" section in Settings (D62).
2. 12:30 and 21:00 every day by default; up to 6 times; removing one asks first (D63).
3. Repeated once, 30 minutes later, when ignored (D64).
4. A reminder missed within the last hour is sent when the computer is back (D64).
5. Held back while busy, at most until the next reminder time (D65).
6. Due reviews only, at most 3 per reminder (D66).
7. Sunday 20:00, with items learned, reviews, retention, days studied and the 3 most forgotten items; also a "This
   week" card on the Home page (D67).

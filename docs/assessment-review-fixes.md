# Assessment: fixes after the research-first review of phases 1-3

Status: approved 2026-12-17; the owner accepted every recommendation (decisions D70-D85). Written before any code.

## Problem

A research-first review of `feat/phase-3-reminders` found 54 must-fix items. The worst, with a concrete case each:

- Two OpenAI-compatible rows (OpenAI and Groq) share one key file `OpenAiCompatible.bin`: saving the Groq key
  overwrites the OpenAI key, and the OpenAI row then sends the Groq key to api.openai.com.
- An Ollama row pointing at `http://192.168.1.20:11434` receives text selected in a "private" app (breaks D14, D15).
- A cache insert that fails after a successful AI answer discards the answer and calls (and bills) the next provider.
- Ticking then quickly unticking a save box leaves the item saved with its box unticked (breaks D10).

The rest are convention, database and business findings listed in the review; each is fixed or recorded below.

## Versions in use

.NET 10 (SDK 10.0.404), Windows App SDK 2.7.2, EF Core 10.0.16 with SQLitePCLRaw e_sqlite3 2.1.14 (SQLite 3.54.0,
checked with `select sqlite_version()`), CommunityToolkit.Mvvm 8.4.2, CsWin32 0.3.371, MSTest 4.5.3.
New: DiffPlex 1.9.0 (Apache-2.0, 52 M downloads, `dotnet package search DiffPlex`).

## Technical concerns

| Concern | Choice | Source |
|---|---|---|
| ISO week and report day | `System.Globalization.ISOWeek` (`GetYear`, `GetWeekOfYear`, `ToDateOnly` with `DateOnly`) | https://learn.microsoft.com/dotnet/api/system.globalization.isoweek |
| Local midnight for the daily new-item limit | Existing `LocalCalendar.ToInstant` (handles invalid daylight-saving times) | https://learn.microsoft.com/dotnet/api/system.timezoneinfo.isinvalidtime |
| Current time in SQL defaults | `unixepoch('subsec')` (SQLite 3.42+; bundled 3.54.0) | https://sqlite.org/lang_datefunc.html |
| Schema defaults | EF Core `HasDefaultValue` / `HasDefaultValueSql`; SQLite `AlterColumn` rebuilds the table ("AlterColumn ✔ (rebuild)") | https://learn.microsoft.com/ef/core/providers/sqlite/limitations , https://learn.microsoft.com/ef/core/modeling/generated-properties |
| Typed-answer letter diff | DiffPlex `Differ.CreateCharacterDiffs` | https://github.com/mmanela/diffplex |
| Loopback check | `Uri.IsLoopback` ("127.0.0.1, loopback, or localhost"); `[::1]` checked by a test | https://learn.microsoft.com/dotnet/api/system.uri.isloopback |
| Ollama cloud models | Names with the `cloud` tag ("use the `:cloud` name, such as `gemma4:cloud`") run on ollama.com; refused for private apps, together with tags ending in `-cloud` | https://docs.ollama.com/cloud/models.md , https://docs.ollama.com/cloud |
| Notification cold start | "the activation kind is reported as `Launch` … The notification arguments are then delivered through the `NotificationInvoked` event" | https://learn.microsoft.com/windows/apps/develop/notifications/app-notifications/app-notifications-quickstart |
| Atomic settings write | `File.Move(temp, path, overwrite: true)` | https://learn.microsoft.com/dotnet/api/system.io.file.move |
| Dictionary sources | ECDICT `lemma.en.txt` pinned to commit `61e71e93` (last change 2021-02-12) and both files checked with `Get-FileHash` SHA-256 | https://github.com/skywind3000/ECDICT/commits/master/lemma.en.txt |

## Searches

- `dotnet package search DiffPlex`: DiffPlex 1.9.0, the most used .NET diff library; replaces the hand-written LCS.
  Class: package registry query (NuGet), then the library's own repository, https://github.com/mmanela/diffplex .
- ISOWeek docs: the `DateOnly` overloads exist, so no week arithmetic is written by hand. Class: official
  documentation, https://learn.microsoft.com/dotnet/api/system.globalization.isoweek .
- Ollama docs: cloud model naming as above. Class: official documentation, https://docs.ollama.com/cloud/models.md .
- SQLite version in the bundled e_sqlite3: 3.54.0, run in a scratch `dotnet run` file. Class: local check, no
  external source.
- Agent skills: see "Library tooling and agent skills".

## Library tooling and agent skills

- `dotnet ef migrations add` for the schema defaults; `dotnet format` and `tools/check-layout.ps1` before each commit.
- Skills in use: `optimizing-ef-core-queries`, `winui-design`, `winui-code-review`, `test-authoring`; no new skill.

## Database

- Naming (D30) and date-times (D31) unchanged.
- Defaults move into the schema for `Cards` (State, Step, Due, Reps, Lapses, IsLeech) and `ReviewLogs.ReviewedAt`
  (D75); SQLite rebuilds both tables and copies their rows (approved).
- `Items.NormalizedTerm` and the dictionary's `NormalizedHeadword` are recorded as derived lookup keys (D76).
- `Entries.PartOfSpeech` holds kaikki's English `pos` code; the Vietnamese label moves to `PartOfSpeechLabel` (D77).
- Import loads existing items in one query and saves once (no N+1); the dictionary's per-word queries and the
  in-memory notebook list are accepted with reasons (D73, D74). The leech count uses `CountAsync`.

## Options

1. Fix every finding in one branch, in commits by area (security, business, database, conventions), recording the
   owner's answers. Fits the workflow and D33.
2. Fix only security and business now, conventions later. Leaves known rule breaks in the code; not chosen.

## Choice and why

Option 1, on `feat/phase-3-reminders` (owner's answer to Q1), so phase 3 merges with no open must-fix finding.

## What changes

- Security: per-row key files with a one-time move of old keys; loopback-only and no cloud models for private
  sources; unknown process treated as private; password fields skip the toolbar and the clipboard; the clipboard
  fallback checks the foreground window and restores in `finally`; endpoints validated (https unless loopback).
- Business: cache write outside the provider `try` and idempotent; unreadable cache rows dropped; unknown prices
  paused above the limit; immutable settings swapped atomically and written through a temp file; save and undo
  serialised per slot; Launch cold start; weekly report title by week; tray tooltip with the next reminder; the
  dictionary written through a temp file and version-checked; pin state and DPI fixes; typed "missing item" result;
  start-with-Windows state from the returned value; D56 lookup in learning steps; memory hook button for leeches;
  paused capture stops the hotkey; "Show answer" counts as answered.
- Database: migration with schema defaults and `unixepoch('subsec')`; batched import; `CountLeechesAsync`;
  parameterised test SQL; English part-of-speech codes.
- Conventions: the review's convention list (named values, enums, texts, reuse, comments, dead code, async errors,
  layout rules, theme brushes, `dotnet format`).
- Tests: a failing test for each Core behaviour change (loopback, cloud model, cache write failure, unknown price,
  D54 midnight daylight saving, D56 learning lookup, weekly report bounds, import query count, defaults).
- Docs: decisions D70-D85 and the D41 approval, `docs/ui-layout.md` (320 px exception), README.

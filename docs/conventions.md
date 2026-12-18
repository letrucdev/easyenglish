# Conventions

Rules the code follows. Each points to the decision in [decisions.md](decisions.md) that set it.

## Layers

| Project | Holds |
|---|---|
| `src/EasyEnglish.App` | WinUI 3 adapter: windows, pages, popups, tray, notifications, Win32 capture, settings UI. |
| `src/EasyEnglish.Core` | Domain and data: notebook, review scheduling, reminders, AI analysis, EF Core and SQLite. |
| `tests/EasyEnglish.Core.Tests` | MSTest tests for Core. |

There is no App test project (D37). Rules in the App that need tests, such as key file naming and the private and
excluded app rules, live in Core and are tested there (D101).

## User-facing texts

- The UI is in Vietnamese (D4); every text is in `src/EasyEnglish.App/Strings/vi-VN/Resources.resw`.
- XAML reads texts through `x:Uid`; code reads them through `Infrastructure/Texts.cs` and `Infrastructure/Texts.Fixed.cs`.
  Fixed texts are properties named after their resource key.
- A text that contains values is a `Texts` function that takes the values, never a string joined in the caller.
- Wording: one term per concept, "ứng dụng" instead of "app" (D97). Dates and numbers use the culture of the app's
  first runtime language (D96).

## Named values

- A constant lives next to the rule that owns it, with a name that says what it means.
- XAML sizes, glyphs and spacing are resources in `App.xaml`, not literals in pages.

## Enums

Closed sets are enums. In the database they are stored as their English names, with a CHECK constraint listing the
allowed names.

## Naming

- Tables and columns: PascalCase (D30).
- Private fields: camelCase without a prefix (D80).
- Local constants: PascalCase (D103). Naming rules are enforced in the build (IDE1006 at warning).

## Date-times

- Stored as INTEGER Unix epoch milliseconds in UTC (D31).
- The clock is read through `TimeProvider`, so tests use `FakeTimeProvider`.

## Layout

Page layout follows [ui-layout.md](ui-layout.md) and is checked by `tools/check-layout.ps1`.

## Logging

- No selected text, API keys or typed answers in logs.
- The file logger writes warnings and above and never throws: a failed write drops the line (D86).

## Branches and commits

- Work on feature branches off `main` (D33, D40); phase branches merge as recorded in D109.
- Conventional commits in English (`feat:`, `fix:`, `refactor:`, `chore:`, `docs:`).
- No push unless the owner asks.

## Checks before committing

```powershell
dotnet build EasyEnglish.slnx -p:Platform=x64
dotnet test tests\EasyEnglish.Core.Tests
dotnet format EasyEnglish.slnx --verify-no-changes
.\tools\check-layout.ps1
```

When scripts are disabled on the machine, run the layout check with
`powershell -ExecutionPolicy Bypass -File tools\check-layout.ps1`.

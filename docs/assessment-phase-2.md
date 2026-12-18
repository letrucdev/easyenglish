# Assessment: phase 2 (notebook and FSRS review, leech tagging)

Status: approved 2026-12-16; the owner accepted every recommendation (decisions D51-D57). Written 2026-12-16 before any code.

## Problem

Phase 1 saves words, phrases, sentences, structures, grammar points and tenses, but nothing brings them back. Concrete
case: "take off" saved on Monday with the sentence "The plane took off late" must come back for review when FSRS says
it is about to be forgotten, as a question (meaning, fill the blank, or type the word), be rated Again/Hard/Good/Easy,
and be rescheduled; looking it up again in a popup counts as a lapse (D11); after 6 lapses it is tagged "Often
forgotten" (D22). The owner also needs a notebook screen to browse, search, edit and delete what was saved.

## Scope (from D18, D19, D22, D25, D28, D32)

- Notebook page: list with search and kind filter, detail with contexts, edit meaning, delete, "Often forgotten" tag.
- Review page: due items first, then new items up to a daily limit; question, answer, four rating buttons; session
  summary. Tray "Quick review" and "N items due" (D25).
- Scheduler: FSRS-6 with desired retention from Settings (default 90 %).
- Leeches: lapse counter, tag at 6 lapses; "New memory hook" button that asks the AI (AI only on request, D7 revised).
- Phase 4 keeps dictation, say-it-aloud, notifications and the widget (D32).

## Versions in use

.NET 10, Windows App SDK 2.7.2, CommunityToolkit.Mvvm 8.4.2, EF Core 10.0.16 (SQLite), MSTest 4.5.3. No FSRS library
installed yet.

## Searches

| Need | Found | Notes | Class |
|---|---|---|---|
| FSRS algorithm | https://github.com/open-spaced-repetition/py-fsrs (reference implementation, FSRS-6, 21 parameters) | Reference test vectors for any port. | Official documentation (the FSRS project's reference implementation) |
| C# FSRS library | Fsrs.Sharp 2.0.0, MIT, https://github.com/Overmiind/FSRS-Sharp (about 5,400 downloads, 1 star, last push 2026-09) | Only licensed candidate. | Official documentation (the library's own repository) |
| | FSRS.Core 1.0.7, https://github.com/TranPhucTien/FSRS.Core (about 10,000 downloads) | No licence in the repository: cannot be used. | Official documentation (the library's own repository) |
| | The FSRS project's own list (https://github.com/open-spaced-repetition/awesome-fsrs) has no maintained C# library. | | Official documentation (the FSRS project) |

Agent skills: none found for Fsrs.Sharp; see "Agent skills for the libraries".

## Options for the scheduler

1. **Fsrs.Sharp 2.0.0** after checking it against the py-fsrs reference vectors in our tests. Library first, but a
   low-adoption dependency on the core of the review loop.
2. **Own FSRS-6 port** (one class, about 200 lines) in `EasyEnglish.Core/Review`, tested against the same py-fsrs
   vectors. No dependency; we own its maintenance.
3. SM-2 (Anki's old algorithm): rejected by D18.

Recommendation: option 1 if it passes the reference vectors, otherwise option 2 (Q1).

## Database (migration `ReviewScheduling`)

- `Cards` (ItemId PK and FK to `Items` ON DELETE CASCADE, State CHECK IN ('NEW','LEARNING','REVIEW','RELEARNING'),
  Stability REAL, Difficulty REAL, Due INTEGER (Unix ms, D31), LastReview INTEGER NULL, Reps, Lapses,
  IsLeech INTEGER 0/1). Index on Due. One card per item (Q2).
- `ReviewLogs` (Id, ItemId FK ON DELETE CASCADE, Rating CHECK IN ('AGAIN','HARD','GOOD','EASY'), QuestionType,
  ReviewedAt, ElapsedDays, ScheduledDays, State before; index on ItemId and on ReviewedAt for the weekly report).
- Existing items get a NEW card in the migration. Saving a duplicate (D11) records a lapse on its card.
- 3NF holds; no denormalization.
- Defaults: moved into the schema later (D75).
- Database skills: optimizing-ef-core-queries (installed, D39).

## What changes

- Core: `Review/` (scheduler, card and log entities, review queue with daily limits, answer checking), migration,
  `NotebookService` (merge counts as a lapse, list/search/edit/delete), Settings values (retention, new per day).
- App: Notebook page, Review page, Home "due today" card, tray quick review and due count, Settings card for review.
- Tests: scheduler against py-fsrs vectors, queue order and limits, lapse on duplicate save, leech threshold, delete
  cascades, answer normalisation.
- Docs: decision log, README.

## Technical concerns (added 2026-12-18 after the second review)

| Concern | Choice | Source |
|---|---|---|
| Local-day boundary of the daily new-item limit | `LocalCalendar` in Core with `TimeZoneInfo` (handles invalid daylight-saving times) | https://learn.microsoft.com/dotnet/api/system.timezoneinfo.isinvalidtime (official documentation) |
| JSON export format and versioning | System.Text.Json in `NotebookTransfer`, with a format number; a newer format is refused (D57) | https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/overview (official documentation) |
| Answer normalisation | String normalisation in Core (`AnswerChecker.Normalize` over `TermNormalizer`) | none: project rule (D55) |
| Letter diff of typed answers | Hand-written LCS at the time; replaced by DiffPlex in D78 | https://github.com/mmanela/diffplex (library repository) |

## Library tooling (added 2026-12-18 after the second review)

- `dotnet ef migrations add` for `ReviewScheduling`; its one data backfill `INSERT` is hand-written because EF Core
  cannot generate it (D58).
- `dotnet format` before each commit.

## Agent skills for the libraries (added 2026-12-18 after the second review)

| Library | Skill found (source, installs) or none | Owner's decision |
|---|---|---|
| EF Core | `dotnet/skills@optimizing-ef-core-queries` | Installed (D39) |
| MSTest | `dotnet/skills@test-authoring` | Installed (D39) |
| Fsrs.Sharp | none | Docs only |

## Choice and why (added 2026-12-18 after the second review)

Option 1: Fsrs.Sharp 2.0.0 behind our `ReviewScheduler`, kept only because it passes the py-fsrs reference vectors in
our tests; option 2, our own port, was the fallback had it failed (D51).

## Open questions for the owner

1. **FSRS library**: Fsrs.Sharp (MIT, little used) checked against py-fsrs, or our own small FSRS-6 port with the same
   tests? Recommended: Fsrs.Sharp if it passes, otherwise our own port.
2. **Cards**: one card per saved item, with the question type changing between reviews (recommended), or a separate
   card per question type (more reviews per item)?
3. **Question types in phase 2**: recall the meaning, fill the blank in the saved sentence, type the English word from
   the Vietnamese meaning (recommended); dictation and speaking stay in phase 4.
4. **Daily limits**: 15 new items a day and no cap on due reviews (recommended), or other numbers?
5. **Typed answers**: show the difference and let the user rate themselves (recommended), or grade automatically
   (exact = Good, small typo = Hard, wrong = Again)?
6. **Export / Import (D28)**: in phase 2 as a JSON file in Settings (recommended), or later?

## Answers (2026-12-16)

1. Fsrs.Sharp, which passes the py-fsrs reference vectors (D51).
2. One card per item, question type rotating (D52).
3. Recall the meaning, fill the blank, type the word (D53).
4. 15 new items a day, no cap on due reviews (D54).
5. Show the difference and let the learner rate (D55).
6. Export / Import as a JSON file in Settings, in phase 2 (D57).

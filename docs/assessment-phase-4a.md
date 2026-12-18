# Assessment: phase 4a (listening and speaking in review)

Status: decided 2026-12-18 by Claude on the owner's authority ("decide by the recommendations and build it"); decisions
D115-D118. Written before the App code; the Core part (question types, picker, answer checks) was started in parallel.

## Problem

Review asks only reading and writing questions (D53). A learner who knows "take off" on paper may not recognise it
when they hear it, or say it so that a listener understands. D19 planned "listen and write" and "say it aloud"; D20
asked for a free check by Windows speech recognition. Phase 4 was split (owner, 2026-12-18): 4a is listening and
speaking, 4b is AI mnemonics and the word-of-the-day widget.

## Versions in use

.NET 10, Windows App SDK 2.7.2, WinRT `Windows.Media.SpeechSynthesis` and `Windows.Media.SpeechRecognition`
(Windows SDK 10.0.26100), EF Core 10.0.16 (SQLite), DiffPlex (D78), MSTest 4.5.3. No new package.

## Technical concerns

| Concern | Choice | Source |
|---|---|---|
| Playing the item, slowly on request | `SpeechSynthesizer` already in use (D12); "Nghe chậm" sets `Options.SpeakingRate` to 0.6 (range 0.5-6.0, some voices have a higher minimum) | https://learn.microsoft.com/uwp/api/windows.media.speechsynthesis.speechsynthesizeroptions.speakingrate |
| Recognising speech in a packaged WinUI 3 app | `Windows.Media.SpeechRecognition.SpeechRecognizer` with `RecognizeAsync` (needs package identity, which the app has) and the `microphone` device capability | https://learn.microsoft.com/windows/apps/develop/input/speech-recognition , https://learn.microsoft.com/windows/apps/desktop/modernize/desktop-to-uwp-supported-api |
| Offline, no privacy prompt | A custom SRGS grammar file runs on the device; the dictation (topic) grammar is a web service that needs "Online speech recognition" (`0x80045509` when declined) | https://learn.microsoft.com/windows/apps/design/input/speech-interactions , https://learn.microsoft.com/windows/apps/design/input/speech-recognition |
| Not forcing speech onto the expected words | Grammar = the expected words or a `GARBAGE` rule; a rejected or garbage result means "not recognised". Only High or Medium `Confidence` counts as sure; `RawConfidence` is not used to accept | https://learn.microsoft.com/windows/apps/design/input/speech-interactions , https://learn.microsoft.com/uwp/api/windows.media.speechrecognition.speechrecognitionresult.rawconfidence |
| English recogniser missing (Vietnamese Windows) | `SpeechRecognizer.SupportedGrammarLanguages` must list en-US; otherwise Settings explains and opens `ms-settings:regionlanguage`. A new language needs a restart; `0x8004503A` when missing | https://learn.microsoft.com/windows/apps/design/input/specify-the-speech-recognizer-language , https://learn.microsoft.com/windows/apps/develop/launch/launch-settings |
| Microphone denied or absent | `MediaCapture` initialised for audio first: `UnauthorizedAccessException` = denied (button to `ms-settings:privacy-microphone`), `0xC00DABE0` (MF_E_NO_CAPTURE_DEVICES_AVAILABLE, -1072845856) = no device; any other failure is logged and shown as "thử lại sau" | https://learn.microsoft.com/windows/apps/develop/input/speech-recognition |
| Comparing what was heard or typed | `AnswerChecker` (D55, D78) with a new "words only" mode: punctuation becomes a space, a spoken apostrophe inside a word stays | Project code |
| Storing the new question types | `ReviewLogs.QuestionType` CHECK constraint widened by the generated `AudioQuestions` migration (SQLite rebuilds the table) | https://learn.microsoft.com/ef/core/providers/sqlite/limitations |

## Searches

| Need | Found | Class |
|---|---|---|
| Offline recognition | WinRT `SpeechRecognizer` with grammar constraints (chosen); System.Speech 11.0.1 (MIT, "compatibility only", desktop SAPI recognisers not documented for Windows 11, user reports of empty lists); whisper.net (MIT, 75-142 MB models) | Official documentation (learn.microsoft.com, nuget.org); whisper.net repository |
| Known issues | Continuous recognition stops when the window loses focus (WindowsAppSDK #107, closed); a crash on close after using `SpeechRecognizer` in packaged WinUI 3 (microsoft-ui-xaml #10697, open) | Official issue trackers |
| Deprecation | Windows Speech Recognition (the dictation feature) is deprecated and replaced by Voice access; the WinRT API is not on the deprecated list | https://learn.microsoft.com/windows/whats-new/deprecated-features |

## Options for "say it aloud"

1. **WinRT grammar recognition, expected words plus GARBAGE** (chosen): offline, free, no extra download; it says
   whether the words were recognised, not how well each sound was made.
2. Free dictation (topic grammar), then compare text: shows what was really heard, but it is an online service and
   needs a privacy setting; rejected for D14 (nothing leaves the machine unasked).
3. whisper.net: accurate and offline but a 75-142 MB model download and a native runtime for one question type;
   kept for later if option 1 proves too lenient.

## What changes

- Core: `QuestionType.Dictation` and `Speak`; `AudioQuestions` flags in `ReviewOptions`; `QuestionPicker` adds them for
  words, phrases and sentences; notifications always build without them; `AnswerChecker.WordsOnly`;
  `SpokenAnswerChecker`; migration `AudioQuestions`.
- App: `SpeechService` slow rate and `HasVoice`; `PronunciationListener`; manifest `microphone`; settings
  `ListeningQuestions`, `SpeakingQuestions` and two cards with an info bar; review page buttons "Nghe lại",
  "Nghe chậm", "Bấm để nói" (M), the heard text and a microphone settings button.
- Tests: picker rotation with audio, sentence and grammar items, notifications without audio, words-only comparison,
  spoken alternates.

## Not verified

- Real recognition of a spoken answer: no one spoke during the automated checks. The silent case ("Windows chưa
  nghe ra câu này") and microphone access were checked on this PC.
- How lenient the GARBAGE grammar is with accented speech; Microsoft publishes no accuracy figures.
- Because the grammar holds only the expected words or GARBAGE, a recognised answer always matches them exactly: a
  "Đọc to" question ends as "Windows nghe được ..." (sure or not) or "chưa nghe ra", never as "gần đúng".

## Review (2026-12-18)

A fresh reviewer read both commits of the branch. Fixed: the no-microphone HRESULT was wrong and unexpected speech or
capture errors were not caught, so pressing "Bấm để nói" could end the app; `Shutdown` could run twice; capture could
finish starting after "Thoát"; a recognition finishing after "Hiện đáp án" left a stale line; the audio abilities were
read once per queued item.

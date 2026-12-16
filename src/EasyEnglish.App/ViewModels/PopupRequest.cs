using EasyEnglish.Core.Capture;

namespace EasyEnglish.App.ViewModels;

// Context is the sentence around a word, when one was found; PrivateSource follows D15 and D71.
public sealed record PopupRequest(string Text, string? Context, ScreenPoint Point, string? ProcessName, bool PrivateSource, bool AutoSave);
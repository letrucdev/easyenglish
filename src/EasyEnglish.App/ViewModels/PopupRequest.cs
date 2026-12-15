using EasyEnglish.Core.Capture;

namespace EasyEnglish.App.ViewModels;

// What the user asked to translate: the text, the sentence or paragraph around it, and where it came from.
public sealed record PopupRequest(string Text, string? Context, ScreenPoint Point, string? ProcessName, bool PrivateSource, bool AutoSave);
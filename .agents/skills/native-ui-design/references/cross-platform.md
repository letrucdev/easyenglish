# Cross-platform frameworks

Ask the user (SKILL.md step 3) whether each platform shows its own native look or the app shows one shared look on
all of them. Recommend the native look of the platform the user names as the main one; for Electron and Tauri, the
operating system most of the users run. Then read each target platform's reference file.

| Framework | Native look per platform |
|---|---|
| Flutter | Material and Cupertino widgets; `.adaptive()` constructors switch to Cupertino on Apple platforms, and the text font follows the platform. https://docs.flutter.dev/ui/adaptive-responsive/platform-adaptations. Community packages for desktop looks: `fluent_ui` (Windows), `macos_ui` (macOS), `yaru` (Ubuntu), `libadwaita` (GNOME) on pub.dev; check each one's last release before choosing it. |
| React Native | Core components render the platform's own views. https://reactnative.dev/docs/intro-react-native-components. Windows and macOS: https://github.com/microsoft/react-native-windows and https://github.com/microsoft/react-native-macos |
| .NET MAUI | Renders native controls: WinUI 3 on Windows, Mac Catalyst on macOS. https://learn.microsoft.com/en-us/dotnet/maui/what-is-maui |
| Compose Multiplatform | Material widgets only; a native iOS look needs UIKit interop (https://kotlinlang.org/docs/multiplatform/compose-uikit-integration.html) or a community library such as `compose-cupertino`. |
| Electron, Tauri | No native widgets: both render web content (Tauri in the system's webview). Follow [web.md](web.md), styled after the target operating system's reference file. |

A shared look still uses each platform's conventions that users rely on: the back gesture and navigation pattern,
the menu bar on macOS, window controls, text scaling and the system's light or dark setting.

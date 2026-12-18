# Apple platforms: Human Interface Guidelines

Read these at the source before designing; they win over everything else in this skill. Appending `.md` to any HIG
URL returns the page as markdown, which is easier to fetch (`.../sf-symbols.md`).

- Human Interface Guidelines: https://developer.apple.com/design/human-interface-guidelines/
- The platform pages: `designing-for-ios`, `designing-for-ipados`, `designing-for-macos`, `designing-for-watchos`,
  `designing-for-tvos`, `designing-for-visionos`, under the HIG URL above.

## Native defaults

- **Font**: San Francisco (and New York for serif), through the built-in text styles so Dynamic Type works. Use the
  system font from the framework instead of embedding the font files.
  https://developer.apple.com/design/human-interface-guidelines/typography
- **Icons**: SF Symbols, through `Image(systemName:)` in SwiftUI, `UIImage(systemName:)` in UIKit and
  `NSImage(systemSymbolName:accessibilityDescription:)` in AppKit, with the symbol rendering modes. SF Symbols are
  licensed for Apple platforms only: a web, Android or Windows build needs another set.
  https://developer.apple.com/design/human-interface-guidelines/sf-symbols
- **Materials**: Liquid Glass belongs to the controls and navigation layer, above the content, and comes from the
  system components and the SwiftUI, UIKit and AppKit APIs.
  https://developer.apple.com/design/human-interface-guidelines/materials
- **Colour and theme**: system colours and the app's accent colour, adapting to light, dark and increased contrast.
  https://developer.apple.com/design/human-interface-guidelines/color and
  https://developer.apple.com/design/human-interface-guidelines/dark-mode
- **Accessibility**: https://developer.apple.com/design/human-interface-guidelines/accessibility
- **Right-to-left**: https://developer.apple.com/design/human-interface-guidelines/right-to-left

## Agent skill candidates

- `ehmo/platform-design-skills`: HIG rules for ios, ipados, macos, watchos, visionos and tvos (plus android and web).
  `npx skills add ehmo/platform-design-skills`
- `dickwu/apple-design-skill`: HIG-based review for Flutter, Tauri, Electron and React Native apps.
  `npx skills add dickwu/apple-design-skill`
- `hig-doctor`: an HIG audit CLI with an MCP server, `npx hig-doctor .`
  https://github.com/raintree-technology/hig-doctor

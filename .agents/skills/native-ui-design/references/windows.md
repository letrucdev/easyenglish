# Windows: Fluent 2 and WinUI 3

Read these at the source before designing; they win over everything else in this skill.

- Windows app design (layout, controls, patterns): https://learn.microsoft.com/en-us/windows/apps/design/
- Fluent 2 design system (principles, tokens, components across Microsoft platforms): https://fluent2.microsoft.design/
- WinUI 3 controls in action: the WinUI 3 Gallery app from the Microsoft Store, with code for each control.

## Native defaults

- **Font**: Segoe UI Variable, which XAML controls use by default; use the type ramp styles (`BodyTextBlockStyle`,
  `TitleTextBlockStyle`, ...) instead of sizes. https://learn.microsoft.com/en-us/windows/apps/design/style/typography
- **Icons**: Segoe Fluent Icons, through `SymbolIcon` or `FontIcon` with
  `FontFamily="{StaticResource SymbolThemeFontFamily}"`; it ships with Windows 11 (on Windows 10 it must be installed).
  https://learn.microsoft.com/en-us/windows/apps/design/style/segoe-fluent-icons-font
  Outside XAML (Fluent UI React, web): Fluent UI System Icons, npm `@fluentui/react-icons`.
  https://github.com/microsoft/fluentui-system-icons
- **Materials**: Mica and Acrylic through the WinUI backdrop APIs, never an imitation.
  https://learn.microsoft.com/en-us/windows/apps/design/style/mica
- **Colour and theme**: the system accent colour and light, dark and high-contrast themes through theme resources.
  https://learn.microsoft.com/en-us/windows/apps/design/style/color
- **Accessibility**: https://learn.microsoft.com/en-us/windows/apps/design/accessibility/accessibility-overview
- **Web and React apps in the Fluent style**: Fluent UI React v9, npm `@fluentui/react-components`.

## Agent skill candidates

- Microsoft's own WinUI plugin for Claude Code (preferred): `claude plugin marketplace add microsoft/win-dev-skills`,
  then `claude plugin install winui@win-dev-skills`. https://github.com/microsoft/win-dev-skills
- OpenAI's curated `winui-app` skill: https://github.com/openai/skills (folder `skills/.curated/winui-app`).

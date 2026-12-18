# Linux: GNOME and KDE

Ask which desktop the app targets when the request does not say; GTK and libadwaita apps follow GNOME, Qt and
Kirigami apps follow KDE. Read the guidelines at the source before designing; they win over everything else here.

## GNOME

- GNOME Human Interface Guidelines: https://developer.gnome.org/hig/
- libadwaita, the widgets and styles that implement them:
  https://gnome.pages.gitlab.gnome.org/libadwaita/doc/main/
- **Font**: Adwaita Sans, the system default (a variant of Inter); inherit it instead of setting a font.
  https://developer.gnome.org/hig/guidelines/typography.html
- **Icons**: symbolic icons from GTK and the Icon Development Kit, browsed with the Icon Library app.
  https://developer.gnome.org/hig/guidelines/ui-icons.html
- **Colour and theme**: libadwaita's style classes and named colours, following the system's light or dark setting
  and accent colour.

## KDE

- KDE Human Interface Guidelines: https://develop.kde.org/hig/
- **Font**: inherit the user's system font; the HIG names no fixed default.
- **Icons**: the Breeze theme by FreeDesktop icon names, through `QIcon::fromTheme()` in C++ or `icon.name` in QML,
  browsed with Icon Explorer from `plasma-sdk`. https://develop.kde.org/hig/icons/
- **Colour and theme**: the system colour scheme through Kirigami's theme, never fixed colours.

## Agent skill candidates

No maintained GNOME or KDE design skill was found. Run `npx skills find gnome`, `npx skills find gtk`,
`npx skills find kde` and `npx skills find qt` again; when nothing turns up, ask the user whether to go on with the
HIG alone or to write a project skill from it.

# Android: Material 3

Read these at the source before designing; they win over everything else in this skill.

- Material Design 3, including M3 Expressive (an update of Material 3): https://m3.material.io/
- Android design and Compose's Material 3 library:
  https://developer.android.com/develop/ui/compose/designsystems/material3

## Native defaults

- **Components and type**: the Material 3 components of the UI toolkit (`androidx.compose.material3` in Compose,
  Material Components for Android in views) and the M3 type scale from the theme, instead of fixed sizes and fonts.
- **Colour and theme**: the Material 3 colour scheme, with dynamic colour from the user's wallpaper on Android 12 and
  later, and light and dark schemes. https://developer.android.com/develop/ui/views/theming/dynamic-colors
- **Icons**: Material Symbols. In Compose, import the vector drawable from Google Fonts Icons; Google no longer
  recommends the `material-icons-*` artifacts.
  https://developer.android.com/develop/ui/compose/graphics/images/material
  On the web: the `Material Symbols Outlined` font. https://developers.google.com/fonts/docs/material_symbols
- **Accessibility**: https://developer.android.com/guide/topics/ui/accessibility

## Agent skill candidates

- `hamen/material-3-skill`: Material 3 components and their Compose mapping.
  `npx skills add hamen/material-3-skill --skill material-3`
- `ehmo/platform-design-skills` (its `android` skill): `npx skills add ehmo/platform-design-skills`

# UI and animation libraries

Choose in this order for components and for motion alike, and ask the user before adding a dependency:

1. The library the project already uses.
2. The platform's own controls and motion APIs, and its maker's official kit.
3. A maintained library that fits the framework: check its last release, its accessibility documentation and its
   install count before proposing it. Style it to the chosen look; its default theme is a starting point, not the
   design.

Look up each chosen library's agent skill with `npx skills find <library>` (SKILL.md step 4).

## Per platform

| Platform | Components | Motion |
|---|---|---|
| Windows | WinUI 3 controls; Windows Community Toolkit | WinUI's built-in transitions and connected animation: https://learn.microsoft.com/en-us/windows/apps/design/motion/ |
| Apple | SwiftUI, UIKit, AppKit controls | SwiftUI animations and transitions: https://developer.apple.com/documentation/swiftui/animations; guidance: https://developer.apple.com/design/human-interface-guidelines/motion |
| Android | Compose Material 3 | Compose animation APIs: https://developer.android.com/develop/ui/compose/animation/introduction; guidance: https://m3.material.io/styles/motion/overview |
| GNOME | libadwaita and GTK widgets | libadwaita's animations (`AdwTimedAnimation`, `AdwSpringAnimation`): https://gnome.pages.gitlab.gnome.org/libadwaita/doc/main/class.Animation.html |
| KDE | Kirigami and Qt Quick Controls | Qt Quick animations and Kirigami's animation durations from its theme |
| Flutter | Material and Cupertino widgets, or the platform packages in cross-platform.md | Implicit and explicit animations, Hero: https://docs.flutter.dev/ui/animations |
| Web | See below | See below |

Vector animations made by a designer (an illustration, a loading or empty state) play through Lottie
(https://airbnb.io/lottie/) or Rive (https://rive.app/), on every platform above.

## Web

Components, after the project's own library:

- A style the platform's maker ships for the web: Fluent UI React (https://react.fluentui.dev/) for a Windows or
  Microsoft look.
- Otherwise an accessible library for the framework, styled to the chosen look: shadcn/ui on Radix
  (https://ui.shadcn.com/, https://www.radix-ui.com/) or React Aria (https://react-spectrum.adobe.com/react-aria/) for
  React; the framework's equivalent elsewhere. A page with no framework uses native HTML elements.
- shadcn/ui's default theme (neutral greys, black and white) is itself a common AI look and a monochrome style of
  its own: re-theme every token to the chosen style, the background, card, muted, border and chart colours as well as
  the primary colour, and its radius and type.

Motion, in this order. A page without a framework usually needs no animation library at all: steps 1 and 2 cover
hover and press feedback, reveals, scroll-linked effects and state changes.

1. CSS transitions and animations, and scroll-driven animations where the browser supports them.
2. The View Transitions API for changes between states and pages:
   https://developer.mozilla.org/en-US/docs/Web/API/View_Transition_API. In React, the `vercel-react-view-transitions`
   skill covers it: `npx skills add vercel-labs/agent-skills --skill vercel-react-view-transitions`.
3. Motion (https://motion.dev/) for gestures, springs, layout animation and scroll-linked effects; GSAP
   (https://gsap.com/) for long timelines and complex scroll sequences.

Every web animation sits behind `@media (prefers-reduced-motion: no-preference)` or the library's equivalent
(Motion's `useReducedMotion`, GSAP's `matchMedia`):
https://developer.mozilla.org/en-US/docs/Web/CSS/@media/prefers-reduced-motion

## Illustrations and people

Use the user's own photos and illustrations first. Otherwise take them from a set whose licence allows commercial use
without attribution, download the files into the project (no hotlinking), recolour them to the palette, and record
the source and licence in the repository (for example a `CREDITS.md`). Check the licence page each time; licences
change.

| Source | Licence (checked 2026-12) | Notes |
|---|---|---|
| Open Peeps, https://www.openpeeps.com/ | CC0 1.0 | Hand-drawn, mix-and-match people; meant to be recoloured. The full pack downloads through Gumroad, which a script cannot use; the site's "Grab and go" section links each figure as an SVG. The files are black line art over white fills in a fixed layer order, so recolour the fills and lines in the SVG |
| Humaaans, https://www.humaaans.com/ | CC0 | Flat full-body people |
| Open Doodles, https://www.opendoodles.com/ | CC0 | Sketchy people and scenes; SVG and PNG |
| DiceBear, https://www.dicebear.com/licenses/ | MIT code; each style its own licence | Avatars generated as SVG with the npm library and saved; Notionists, Lorelei and Open Peeps styles are CC0; Personas, Micah, Adventurer and Big Smile are CC BY 4.0 (credit needed) |
| unDraw, https://undraw.co/license | Own licence | Free, no credit, may modify; no hotlinking, no packs or AI training |

Avoid sets that require visible credit on the free tier (Storyset) or whose default look is gradients (IRA Design).


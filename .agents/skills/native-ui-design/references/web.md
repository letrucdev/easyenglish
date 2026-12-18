# Web

The web has no design language of its own. The recommended style for SKILL.md step 3 is the first that applies:

1. The project's design system or component library.
2. The look of the operating system the product targets, when the web app is packaged as a desktop or phone app
   (Electron, Tauri, a PWA installed on one platform): read that platform's reference file and use its web kit
   where one exists (Fluent UI React for Windows).
3. For a standalone site: the structure and visual personality of its category from SKILL.md step 2, built on the
   platform defaults below.

The other options of step 3 (a brand look, the user's own description) stay on offer.

## Platform defaults

- **Font**: `system-ui, sans-serif` for the whole interface, including the short paragraphs of a landing page; it
  renders the operating system's own UI font. Long reading (articles, documentation) gets a chosen text face instead,
  since `system-ui` is not meant for long text and can render Latin text poorly with some CJK system fonts. Avoid
  mixing `system-ui` headings with `sans-serif` paragraphs: on macOS that pairs San Francisco with Helvetica.
  https://developer.mozilla.org/en-US/docs/Web/CSS/font-family
- **Theme**, as chosen in SKILL.md step 3:
  - following the system: `color-scheme: light dark` on the root and `prefers-color-scheme` or `light-dark()` for
    custom colours; native form controls follow too.
  - a default with a switch: store the choice (localStorage), apply it before the first paint so the page does not
    flash (an inline script in the head, or the framework's theme library such as `next-themes`), set `color-scheme`
    to the active theme, and give the switch an accessible name and state.
  - one theme only: `color-scheme: light` (or `dark`) and one set of colours.
  https://developer.mozilla.org/en-US/docs/Web/CSS/color-scheme
- **Controls**: native HTML elements (`button`, `select`, `dialog`, `details`, `input` types) before custom widgets.
- **Icons**: the library the project uses; otherwise a maintained library that fits the style (Lucide, Phosphor,
  Material Symbols, Fluent UI System Icons). SF Symbols are licensed for Apple platforms only and cannot ship on the web.
- **Libraries and motion**: [libraries-and-motion.md](libraries-and-motion.md) › "Web".
- **Inline SVG icons**: the `hidden` property does nothing on an SVG element, and a CSS `display` rule overrides the
  `hidden` attribute. Toggle a wrapping `span` or a class, and keep `[hidden] { display: none !important }` in the
  stylesheet.

## Accessibility: WCAG 2.2 level AA

Read these success criteria at the quick reference (https://www.w3.org/WAI/WCAG22/quickref/), not the whole
specification: 1.1.1 Non-text Content, 1.3.1 Info and Relationships (headings in order), 1.4.3 Contrast (Minimum),
1.4.4 Resize Text, 1.4.10 Reflow, 1.4.11 Non-text Contrast, 2.1.1 Keyboard, 2.2.2 Pause, Stop, Hide, 2.3.3 Animation
from Interactions (AAA, but the basis of reduce-motion), 2.4.3 Focus Order, 2.4.6 Headings and Labels, 2.4.7 Focus
Visible, 2.5.8 Target Size (Minimum).

## Screenshots

Use [../scripts/screenshot.mjs](../scripts/screenshot.mjs) (Node 22+ and Chrome, no packages). It drives headless
Chrome in real time through the DevTools Protocol, so animations and scroll reveals run, and it emulates the colour
scheme, reduced motion and any width, including phone widths below Chrome's window minimum:

```bash
S=<skill folder>/scripts/screenshot.mjs
node $S index.html light.png --scroll                        # full page, light, scroll reveals run
node $S index.html dark.png --dark --scroll
node $S index.html reduced.png --reduced-motion
node $S index.html phone.png --width 390 --height 844 --scroll
node $S index.html demo.png --click '#play-demo' --wait 600   # a frame mid-animation
node $S index.html wrong.png --click '#answer-2' --click '#check' --wait 400   # clicks run in order
node $S http://localhost:3000/app dark.png --storage theme=dark  # a saved theme or state, set before load
```

Without `--scroll`, content revealed on scroll stays hidden below the first screen: use it for every full-page
capture of a page that reveals content. For a frame of a scroll-linked effect midway, capture the first screen with
a shorter `--height` and `--viewport-only`.

`--wait` sets the pause after loading and after a click (default 1500 ms); `--timeout` stops a page that hangs
(default 60000 ms); set `CHROME` when Chrome is not in its usual place. Plain `chrome --headless --screenshot` freezes
CSS animations at their start and hangs on some module imports, so it shows animated content as missing.

## Agent skill candidates

- `web-design-guidelines` from `vercel-labs/agent-skills`: reviews web UI code against Vercel's Web Interface
  Guidelines. `npx skills add vercel-labs/agent-skills --skill web-design-guidelines`
- `pbakaus/impeccable`: anti-pattern vocabulary and the `detect` checker used in SKILL.md step 6.
- `frontend-design` from `anthropics/skills`: only when the user chose a distinctive custom look over the native,
  category or neutral one, since it steers away from system fonts and defaults.

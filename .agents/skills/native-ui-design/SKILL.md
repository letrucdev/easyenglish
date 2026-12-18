---
name: native-ui-design
description: Design or restyle a user interface - a screen, component, page, mockup or prototype for a desktop, mobile or web app - after studying comparable products of the same category and asking the user which style they want, with the platform's own design language as the default (Fluent 2 / WinUI on Windows, Apple HIG on macOS and iOS, Material 3 on Android, GNOME or KDE HIG on Linux); UI and animation libraries chosen platform-first, icons from the project's set or the platform's own, text without emoji, and no generic AI-generated look. Use whenever a task creates or changes UI.
compatibility: Any Agent Skills client. Needs web access to read the platform's official guidelines and study comparable products. Uses grill-me from this repository and find-skills from vercel-labs/skills; npx for the web checker; Node 22+ and Chrome for scripts/screenshot.mjs.
---

# Native UI design

A screen should look like it belongs on its platform and in its product category, unless the user chose another
look. The platform's official guidelines are the yardstick: they rank above any agent skill, tutorial or habit, and a
design skill or tutorial fills only what they leave open.

**Emoji.** Write without emoji everywhere unless the user asks for them: product UI (labels, buttons, titles,
messages, empty states, sample data), icons, code comments, commit messages and documents.

## 1. Find the platform and what the project already has

Read the project before deciding anything:

- **Target platforms**: from the request, the framework and its build targets (`pubspec.yaml`, `*.csproj`,
  `Package.swift` / Xcode targets, `build.gradle`, `package.json` with Electron or Tauri, a web app).
- **An existing design system**: a component library, theme or token files, a style guide, Figma links in the docs.
- **Libraries in use**: the UI component library, the animation library and the icon set (an icon package in the
  dependencies, or icon calls such as `Image(systemName:)`, `SymbolIcon`, `Icons.`, `lucide-react`).

Done when the platforms, the design system and each library are named, or "none".

## 2. Study comparable products

Before proposing a style, look at how the best products of the same category and platform present themselves:

- Name the category in a few words (an AI or developer tool's landing page, a team productivity app, a banking app, a
  photo editor for macOS) and pick 3 to 5 leading, current products in it. For a native app, include apps the
  platform's maker showcases (Apple Design Award winners, apps featured in the Microsoft Store or Google Play).
- Open their sites or app pages and take screenshots when you can: `scripts/screenshot.mjs <url> <out.png>
  --viewport-only --hide-cookie-banners` captures the first screen without the usual consent banners (add
  `--hide '<selector>'` for one it misses, drop `--viewport-only` for the whole page). It stops after `--timeout`; skip
  a site that still hangs.
- Write down what they share in two parts:
  - **Structure**: layout and density, sections, components, the UI library or framework when it shows.
  - **Visual personality**: how much colour and how it is used (a saturated brand colour filling whole sections, or
    neutral pages with one accent), the theme (light, dark, or a switch), imagery (photos of people, illustration,
    product UI in device frames, video), decoration and its density (illustrated characters or people, colour bands,
    flat curved section edges, floating fragments of the product such as speech bubbles and word chips, stickers,
    sparkles), the character of the type (rounded and friendly, geometric, editorial, technical), warmth and energy,
    motion, and the tone of the copy.
  The personality belongs to the category, not to a famous site: a language-learning, kids or fitness app is warm,
  colourful and full of people; a developer tool is often neutral and technical. Never carry one category's look into
  another.
- Keep each product's URL. Take conventions and ideas, then adapt them to the user's product and platform. Never copy
  a product's logo, illustrations, copy or a page as a whole.
- A convention that needs real content (customer logos, press or customer quotes, user counts, awards) is used only
  when the user supplies that content; otherwise leave the section out.

Done when the category's structure and visual personality are written down with 3 to 5 URLs and the screenshot
paths. When another agent builds the design, hand it both parts and the screenshots, not the layout alone.

## 3. Settle the style

- **The project has a design system**: use it; tell the user and ask only whether a new part may differ.
- **The user described a style clearly**: follow it, still informed by step 2.
- **Otherwise ask**, through the `grill-me` skill of this repository (invoke it, or read its `SKILL.md`), before any
  design work, showing what step 2 found:
  - **Style**: the recommended option first. For a native app, it is the platform's design language ("Fluent 2 /
    WinUI 3", "Apple HIG with Liquid Glass", "Material 3", "GNOME HIG / libadwaita") with the category's conventions
    applied inside it; for the web, it follows [references/web.md](references/web.md). Then two or three distinct
    alternatives, each described by its visual personality and named after the products of this category it comes
    from (for example, for a team task app: "light with one bright accent, like Todoist and Trello" next to "dark and
    monochrome, like Linear"), a brand look from the user's colours and type, and a way to describe their own. Name
    only products studied in step 2, never a famous site from another category. No two options may describe the same
    look.
  - **Brand colour**: the user's colour, if any; otherwise you pick one accent that meets contrast, not purple, and
    name it in the report.
  - **Theme**: recommend what the category's products do: follow the system setting, light (or dark) by default with
    a switch that remembers the choice, or one theme only.
  - **Motion level**: purposeful motion only (Recommended: it carries no risk of the AI look and stays light), or
    purposeful plus decorative effects (see step 5 › Motion).

These three go into the first round of `grill-me`, together with any other open decision of the request; its closing
decision list covers them too.

Cross-platform apps need one more question: [references/cross-platform.md](references/cross-platform.md).

Done when the user chose a style, a colour and a motion level, or the design system or the user's own description
already fixed them.

## 4. Read the guidelines and look up skills

Read the platform's reference file, then the official pages it links, opened directly at the source, and
[references/libraries-and-motion.md](references/libraries-and-motion.md):

| Platform | Reference |
|---|---|
| Windows | [references/windows.md](references/windows.md) |
| macOS, iOS, iPadOS, watchOS, tvOS, visionOS | [references/apple.md](references/apple.md) |
| Android | [references/android.md](references/android.md) |
| Linux (GNOME, KDE) | [references/linux.md](references/linux.md) |
| Web, and web apps packaged for a desktop or phone | [references/web.md](references/web.md) |
| Flutter, React Native, .NET MAUI, Compose Multiplatform, Electron, Tauri | [references/cross-platform.md](references/cross-platform.md) |

For a platform not listed, find its maker's design guidelines and treat them the same way. The sources listed at the
end of `ai-slop.md` are background: its rules are stated in full there.

Then look up agent skills for the platform, the UI framework and the chosen libraries: run
`npx skills find <platform, framework or library>` (install `find-skills` first if missing:
`npx skills add https://github.com/vercel-labs/skills --skill find-skills`). Each reference file lists known
candidates; prefer one the platform's or library's maker publishes. When the search misses a candidate the reference
file names, list its source repository (`npx skills add <owner/repo> --list`) and propose it by its exact source. Show the user each candidate (name, source,
installs, what it covers) and ask before installing it. A skill that contradicts the official guidelines loses; note
the conflict in the report.

Done when every guideline page the design relies on has been read and its URL kept, the lookup ran for the platform
and the UI framework, and each skill candidate has the user's decision. A library added later in step 5 gets the same
lookup when it is chosen.

## 5. Design

- **Components**: in the order of `libraries-and-motion.md`: the project's library, then the platform's own
  controls and official kit, then a maintained, accessible library styled to the chosen look. Ask before adding a
  library, and look up its agent skill as step 4 does. Draw a custom control only when none of these has one, styled with the system or design tokens.
- **Visual personality**: match the one step 2 recorded for the category and the style chosen in step 3: as much
  colour, imagery, decoration and warmth as the category's products show. The rules of `ai-slop.md` remove habits;
  they do not ask for less colour, fewer images or a plainer page.
- **Decoration**, in the category's own visual language and at its density from step 2: colour bands, flat curved
  section edges, people (photos, or illustrated people), floating fragments of the product (speech bubbles, word or
  score chips), and sparse static stickers or sparkles that relate to the content. Illustrations and people come from
  a licensed source ([references/libraries-and-motion.md](references/libraries-and-motion.md) › "Illustrations and
  people"), saved into the project and recoloured to the palette; never traced from the studied products, never a
  blurred, glowing or gradient shape (`ai-slop.md` rules 1 and 3).
- **Type, colour and materials**: the system font through the platform's text styles, the system or theme colours
  (accent, dynamic colour), and materials through the platform's API (Liquid Glass, Mica). An imitation in CSS or
  images of a system material is not native.
- **Motion**, with the animation library order of `libraries-and-motion.md`. The platform's own APIs cover most
  motion; a library comes in only for what they cannot do, and an approved CDN or install is permission, not a reason:
  - Purposeful motion is the default: feedback on press, hover and drag; transitions between states, views and pages;
    one focal moment in the hero or a product demo that plays itself; content revealed once as it scrolls into view.
  - Decorative motion (parallax, scroll-linked transforms, an animated illustration of the product, cursor effects)
    only after the user approved it in step 3. Orbs, blobs, glows and gradient washes stay out even when animated
    (`ai-slop.md` rule 3).
  - Every animation honours the system's reduce-motion setting (it stops, or becomes a plain fade) and lets content be
    read without waiting for it. Movement and scale use transform and opacity; colour, background and border may
    transition too; layout properties (width, height, top, margin) are never animated. Anything that moves for more
    than 5 seconds on its own can be paused (WCAG 2.2.2).
- **Icons**, in this order: the set the project already uses; the platform's own (SF Symbols, Segoe Fluent Icons /
  Fluent System Icons, Material Symbols, GNOME symbolic icons, Breeze); a maintained library (Lucide, Phosphor, ...).
  One set per product. Every icon comes from that set, through its package, font or the set's own SVG files copied
  inline with the version noted; never an emoji, a Unicode glyph or an SVG drawn by hand.
- **Accessibility and adaptation**, as the platform's guidelines define them (each reference file links the pages):
  the theme chosen in step 3 (both themes complete and checked when there is a switch or the system decides), contrast, touch and click target sizes, text that scales with the
  user's setting, keyboard and screen reader use, headings in order without skipped levels (a mock or card inside
  the page included), and right-to-left layout when the product is translated. For a deep audit, use an
  accessibility skill.
- **Copy and content**: the product's real content and its own words; buttons name their action ("Save changes").
  User-facing texts go where the project keeps them; a page with no project around it (a single HTML file) keeps them
  in the page.
- **Avoid the AI-generated look**: apply every rule of [references/ai-slop.md](references/ai-slop.md), with the
  exceptions its first section gives.

## 6. Check before handing over

- Go through each rule of `ai-slop.md`, the motion, icon and emoji rules above, and the accessibility pages of the
  platform.
- When the app can run, take screenshots of each changed screen in every theme it offers, and at a phone width when it
  has one, and look at them; fix what breaks the guidelines. For the web, `web.md` › "Screenshots" gives the commands.
- Check motion with reduce-motion on and off, and capture every animated element mid-animation and after it ends (mid
  scroll, after a click), not only at rest: a library can turn a keyframe into an unexpected transform.
- Web: also run `npx impeccable detect <src folder or URL>` ([pbakaus/impeccable](https://github.com/pbakaus/impeccable)),
  after asking the user, since npx downloads it. Fix each finding, or record in the report why it is a false
  positive or does not apply to the chosen style; do not rewrite correct code only to silence it. The detector reads
  the source statically: it misses logical properties such as `padding-block` (a `cramped-padding` finding there is
  usually false), and its `nested-cards` finding fires on every phone or device mock of the product, which
  `ai-slop.md` exempts: note it as exempt and move on. Confirm any other finding on the screenshot before acting.

Done when every rule above was checked against the screens, and what could not be checked (no screenshots, no
detector) is listed.

## 7. Report

State the products studied (URLs), the style, colour and motion level chosen and who chose them, the guideline pages
used (URLs), the libraries and skills used, the icon set, what was checked and how, and anything deliberately
different from the guidelines with its reason.

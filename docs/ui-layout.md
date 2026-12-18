# UI layout rules

Rules for every page and settings card of the app (decision D60). They exist because the same mistakes came back
twice: content shifted right and cut off when the navigation pane closed, a search box centred away from the title,
two empty messages on one page, and a number box drifting away from the right edge of its settings card.

Run `.\tools\check-layout.ps1` before committing UI changes; it checks rules 1, 2, 3 and part of 6. The others are checked by
looking, using the checklist at the end.

## 1. Left edges come from the page, never from MaxWidth

- Page content sits in `controls:ContentColumn` (`MaxContentWidth`, default 1000): it fills the page up to that width
  and always starts at the left edge.
- Do not put `MaxWidth` on a stretched element. WinUI centres it once its slot is wider than `MaxWidth`, and a
  `ScrollViewer` can place it from its desired width and cut it off. To cap a field's width, give it a Grid column
  or a fixed `Width` with an explicit `HorizontalAlignment`.
- Deliberate exceptions (onboarding, the empty-state control) carry `<!-- layout-exception: why -->` within three lines
  above the `MaxWidth`. The comment excuses that `MaxWidth` only: an excepted page still has a narrow layout and
  the shared padding (rules 2 and 3).

## 2. Every page has a narrow layout

- Pages derive from `infra:ResponsivePage` (XAML root and code-behind) and their root Grid, `LayoutRoot`, has `Wide`
  and `Narrow` visual states. `ResponsivePage` picks the state while the page is measured, from the page's own width,
  so opening or closing the navigation pane re-lays the page out and no frame is ever laid out with the wrong state
  (switching in `SizeChanged` did that once and left a wrapping TextBox several lines too tall).
- Narrow starts below 640 px of page width (`Responsive.NarrowBelow`); master and detail pages switch to one pane
  below 760 px (set `NarrowBelow` in the constructor; override `OnLayoutModeChanged` for layout code).
- In narrow layouts, side-by-side groups stack, rows of four buttons become 2 x 2, and the detail of a list replaces
  the list with a back button.

## 3. Margins come from shared resources

- Page padding is `{StaticResource PagePadding}` (40,28,40,28) and `PagePaddingNarrow` (16,20,16,24); pages whose
  body scrolls inside its own panes use the `...NoBottom` variants. Titles therefore start at the same place on every
  page.
- Spacing between blocks: 16 between cards on a page, 4 between settings cards, 8 inside a group of controls,
  24 between panes.

## 4. Controls sit on the column they belong to

- Search boxes and filters sit directly above the list they filter, inside the list pane, with the same width.
  A toolbar never floats in a free row with its own alignment.
- A master and detail page is a list pane (2 parts, 260-360 px) next to a detail card (3 parts); blocks inside the
  card use a light fill, not a second card border; when wide and nothing is selected, the first
  item is selected rather than showing an empty card.

## 5. Settings cards hold one control

- The control area of a `SettingsCard` holds a single control (or a button with its icon). Secondary information,
  such as the amount already spent, goes into the card's `Description`. The card then puts the control on the right
  edge when wide and under the header when narrow; a stack of controls of different widths drifts instead.
- Value controls (ComboBox, NumberBox, Slider) are 200 px wide, so their edges line up from card to card. The
  provider and model pickers and the endpoint box are 320 px, because model ids and addresses are long (D79).
- The fields of a provider row are one control each but compound: the saved key with Change and Remove (D45) and
  the model picker with its reload button (D48). They live in `Controls/` and are the same in onboarding and Settings.

## 6. One empty state at a time

- Use `controls:EmptyState` (icon, title, description, at most one action). It is centred, both ways, in the area
  of the content it replaces: the whole page below the title when the page has nothing to show (outside any
  `ContentColumn`, which would push it left on a wide window), the whole body below the filters when a search
  hides both the list and the detail, the detail card when nothing is selected. Never pin it to the top with a
  margin; a loading ring that stands in for the same content sits in the same place.
- A page shows at most one: an empty notebook hides the list and the detail; a search with no result hides both
  and shows one message with "Clear filters".

## 7. Buttons say what they do

- Buttons that start an action carry a verb, with an icon when the verb alone is ambiguous ("Xuất ra file",
  "Chọn file để nhập"). No trailing "...". Menu items that open a picker keep the Windows ellipsis.

## Checklist before committing a page

1. `.\tools\check-layout.ps1` passes.
2. Screenshots at 1100 px with the pane expanded, with the pane collapsed, and at 480 px (narrow, menu-button pane).
3. Each state the page can be in: loading, empty, filtered to nothing, filled, item selected.
4. Every left edge on the screenshot lines up with the title or with a card edge; nothing is cut off on the right.

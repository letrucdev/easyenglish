# Avoiding the AI-generated look

"AI slop" is the generic look models converge on when nothing steers them: the same palette, fonts, card grids and
phrases on every product. Anthropic traces it to distributional convergence: without direction, a model picks the
most common choice of its training data. Each rule below names a habit to replace with a choice the product's content,
the platform or the user's brief justifies.

## Native defaults and chosen looks are not slop

The lists this file draws on ban system fonts, Inter and Roboto, glass effects and bouncy motion. The platform's
guidelines win over them: the system font (San Francisco, Segoe UI Variable, Roboto, Adwaita Sans, `system-ui`), a
system material (Liquid Glass, Mica, Acrylic), Material 3 motion and the platform's card components stay when the
chosen style is native, provided they come from the platform's API. An imitation (a CSS frosted panel posing as Liquid
Glass, a hand-made Mica) counts as slop. Likewise a look the user chose in SKILL.md step 3, such as the category's
convention (a saturated brand colour filling sections, a dark monochrome page), keeps the traits it is defined by;
the other rules still apply.
A mock of the product's own interface (a board with task cards, an editor, a chat, phone frames with bubbles) shows
real UI and is exempt from the layout rules 8 and 9. Decoration the category itself uses (colour bands, flat curved
edges, illustrated people, floating product fragments, sparse static stickers) is not slop either. Every rule applies
in full to everything else.

## Rules

Colour and surfaces

1. Colours come from the platform, the design system or the user's brand; never a purple, violet or purple-to-blue
   gradient by habit, least of all on white. [1][2][4][5][7]
2. Headings and figures in solid colour, without gradient text. [5][7]
3. Backgrounds without decorative orbs, blurred blobs, radial halos, spotlight glows or coloured glow shadows. Flat,
   solid shapes (a curved section edge, a wave into the footer) are fine. [4][5][7]
4. A hero that shows the product or its content, not a gradient wash or an abstract SVG. [3][4][6]
5. A palette chosen for the product, not by reflex: a cream or beige background with a terracotta accent, or a
   near-black page with one neon accent. A dark theme that follows the system setting is not this. [3][4][5]

Type

6. Fonts chosen on purpose: the platform's system font for a native style; for a custom style, a face that fits the
   brand rather than Inter, Roboto, Space Grotesk or Fraunces by habit. [1][2][5][6]
7. A clear type hierarchy from the platform's type scale or the design system, not one weight and size everywhere.
   The hero heading stays within the scale the studied products use, with letter-spacing no tighter than about
   -0.03em. [5]

Layout and components

8. Content grouped by meaning, not chopped into identical rounded cards: no cards inside cards, sections styled as
   cards, one radius and one shadow on everything. Plans and features read well as columns or a list divided by
   space and rules. [3][4][5][6][7]
9. No feature grid of icon tiles stacked over headings: put a plain icon beside its heading, or none. [5][6]
10. No coloured stripe down one side of cards. [5][7]
11. No tracked all-caps eyebrow or kicker above headings, and no chip above the hero title. [3][5]
12. Headlines without one word picked out in another colour or style. [3]
13. Numbering such as 01 / 02 / 03 only for a real sequence. [3][5]
14. Labels and links without decoration: no "A · B · C" meta strings, no "WORD — fragment" labels, no arrow on every
    link and button. [3]
15. A first screen without a big-number stats strip, metric pills or invented figures. [3][6]
16. Motion with a purpose, as SKILL.md step 5 › Motion defines it: not the same fade-and-slide on every section, a
    hover lift on every card, bounce easing, pulsing dots or marquees by habit. Reveal on scroll only the one or two
    sections whose content gains from it (a demo, a chart), not every section. Decorative motion appears only when
    the user approved it, and every animation honours the reduce-motion setting. [3][5][7]

Icons and copy

17. Icons from one set, the one SKILL.md step 5 picks; never emoji as icons or as decoration. [4][7]
18. Copy in the product's own plain words, without buzzwords ("streamline", "empower", "cutting-edge", "seamless"),
    "X. No Y." aphorisms or a dash in every sentence. [5]
19. Buttons name their action ("Save changes", "Send invoice"), not "Submit" or "Get started" by default. [3]
20. Real content from the product or the user. Invented figures that read as facts (prices, user counts, ratings,
    statistics), testimonials, customer logos and named people are marked on the page as placeholders, or left out;
    drafted product copy, sample data inside a product mock and plan limits ("up to 3 people") need no mark, as long
    as one note covers the pricing block when its prices are invented. [3]
21. As much colour, imagery, decoration and warmth as the category's products show (SKILL.md step 2): a page reduced to grey text,
    white space and one accent when its category is colourful and full of people is a generic look of its own.

## Sources

1. Anthropic, frontend-design skill, December 2025 version:
   https://github.com/anthropics/skills/blob/00756142ab/skills/frontend-design/SKILL.md
2. Anthropic, "Improving frontend design through skills" (2025-11-12):
   https://claude.com/blog/improving-frontend-design-through-skills
3. Anthropic, frontend-design skill, current version ("AI-generated design right now clusters around some traits"):
   https://github.com/anthropics/skills/blob/main/skills/frontend-design/SKILL.md
4. OpenAI, frontend prompting guide: https://developers.openai.com/api/docs/guides/frontend-prompt
5. Impeccable, deterministic anti-pattern rules:
   https://github.com/pbakaus/impeccable/blob/main/crates/live/assets/antipatterns.json
6. OpenAI, "Designing delightful frontends with GPT-5.4":
   https://developers.openai.com/blog/designing-delightful-frontends-with-gpt-5-4
7. The Fountain Institute, "7 tells that a UI is AI-generated":
   https://pages.thefountaininstitute.com/posts/7-tells-that-a-ui-is-ai-generated

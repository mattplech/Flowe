# 0037. Design tokens follow the Figma design

- **Status:** Accepted (2026-11-29)
- **Date:** 2026-11-28
- **Revised:** 2026-11-30 (decision 3, the dark theme kept only in the code: the design file now has a Dark mode and records both themes; ADR 0038 records that decision)
- **Related:** requirements §8.6, §13.1, §13.3, §13.5, §13.8 · architecture: [Frontend](../architecture.md#23-frontend), [Libraries](../architecture.md#24-libraries) · ADR 0022, ADR 0028, ADR 0034

## Context

Flowe's visual design now lives in a Figma file: the home page for desktop and phone, and a sheet of components and color variables. Until now the design tokens were a small set chosen with the skeleton (`accent`, `border`, `text`…), with a light and a dark palette.

The Figma file has three properties that shape the tokens:

- **Its variables have semantic names:** Text/Ink, Surface/Surface Raised, Border/Subtle, Primary/Primary Soft, Accent/Teal/Strong, Icon/Favorite. Components refer to them, never to raw colors. The logo is an image with its own colors, so no variable describes it.
- **It defines only the light theme, and can't hold a second one:** the Figma plan the design is kept on allows one mode per variable. §13.1 requires a dark theme too, following the system with a user override (§13.3), and the first demo shows both (§16.2).
- **It has one accent palette** of seven hues, each a soft fill and a strong text color, used for project tags, project icons and avatars. §8.6 already requires tag colors to be solid per theme and to meet WCAG AA contrast.

## Decision

1. **The tokens take the design's names.** Each Figma variable becomes one token in `shared/tokens/tokens.ts`, in camel case without the group (Surface/Surface Raised → `surfaceRaised` → `--color-surface-raised`). Radii (`chip`, `control`, `card`), font sizes and weights, and layout sizes (page margins, content width, card widths) follow the design too.
2. **Components use only the tokens.** No component has a color of its own, so a theme is nothing but a set of values.
3. **The dark theme is defined in the code.** Every light token has a dark counterpart in `tokens.ts`, chosen to keep the light theme's contrast relationships and checked by the same contrast test. These are the dark theme's values, not placeholders, and `tokens.ts` is their only record: the design file stays light-only. Screens are designed in the light theme; the dark theme follows from the tokens and is reviewed in the running app.
4. **The theme can be overridden by an attribute.** The generated CSS applies the dark values when the system asks for them, unless the root element says `data-theme="light"`, and always when it says `data-theme="dark"`. The Appearance setting (§13.3) will set that attribute.
5. **One accent palette for tags, project icons and avatars.** Each accent sets `--accent-soft` and `--accent-strong` through one class, so a component takes any accent without knowing which.
6. **The contrast test grows with the palette:** 4.5:1 for every text color on every background it appears on, and for each accent's strong color on its soft fill; 3:1 for control borders, the focus ring and icons that carry meaning, in both themes.

## Alternatives considered

- **Keep the old token names and map the design onto them.** Fewer changes, but every later design handoff would need a translation table, and several design variables (surface raised, primary soft, favorite) had no counterpart.
- **Light theme only until the design has a dark one.** Simpler, but it would drop a theme the app already had and that §13.1 and the first demo require.
- **Treat the dark values as provisional until the design defines its own.** The design file can't hold a dark mode, so that would leave the dark theme provisional for good. Reviewed in the running app, the values derived from the light theme work as they are.
- **A second set of dark variables in the design file**, beside the light ones. Possible within one mode per variable, but every component would need a dark copy bound to them, doubling the design work for colors the code already defines.
- **Generate the dark theme by inverting the light one.** Inverted colors rarely keep the hue relationships of the accents and fail contrast in places; hand-picked values that pass the test are as cheap and closer to what a designer would choose.
- **Use transparency for the soft accent fills.** Contrast would then depend on what is behind the chip, which §8.6 rules out.

## Consequences

- The design's variables and the code's tokens correspond one to one, so the next screens (the board, the project page) can be built from the design without new color decisions.
- Changing a theme means editing values in one file; the contrast test checks them.
- The dark theme can't be previewed in the design tool. Dark-mode problems show up only in the running app, so new screens are checked there in both themes, as the Playwright tests already do.
- Renaming tokens touched every stylesheet of the skeleton once.

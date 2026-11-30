# 0038. Dark theme in the Figma design

- **Status:** Accepted (2026-11-30)
- **Date:** 2026-11-30
- **Related:** requirements §8.3, §8.6, §13.1, §13.3 · architecture: [Frontend](../architecture.md#23-frontend) · ADR 0037

## Context

ADR 0037 kept the dark theme only in `tokens.ts`, because the Figma plan the design was kept on allowed one mode per variable. The design is now on a plan that allows several modes, so the design file can hold the dark theme too.

## Decision

1. **The design's color variables have a Light and a Dark mode.** The Dark mode holds the dark values of `tokens.ts`, so both themes can be previewed in the design tool, and a sheet of the dark color tokens sits beside the light one. A variable that aliases another one in Light aliases the same one in Dark. Four dark values in `tokens.ts` had drifted from the variable they alias and now take its value: Border/Focus (Primary/Primary), Accent/Blue/Soft (Primary/Primary Soft), Accent/Blue/Strong (Primary/Links Text) and Accent/Slate/Soft (Surface/Surface Raised).
2. **The design is the record of both themes.** `tokens.ts` copies both modes from the design, as it already copies the light one (ADR 0037, decision 1). A change to a dark color is made in the design first, then in `tokens.ts`.
3. **New colors get dark values in the design.** The priority palette's dark values are chosen in the design, with at least 4.5:1 for every level color on the board's background, on cards and on the tinted handle of a hovered card. The unfilled bars keep the light theme's relationship: clearly lighter than the level colors, at least 3:1 apart from the Low color. The contrast test checks them once the palette is added to `tokens.ts` with the board.

## Alternatives considered

- **Keep the dark theme only in the code** (ADR 0037, decision 3). The reason for it, one mode per variable, no longer applies, and the dark theme of new screens could then only be judged in the running app.
- **Let a light alias have a value of its own in the dark theme.** It would keep four dark colors exactly as they were, but an alias would then mean one thing in the light theme and another in the dark one, and the differences were too small to be intended.

## Consequences

- Both themes can be previewed in the design tool; new screens are still checked in the running app in both themes, as the Playwright tests do.
- A dark color now lives in two places, the design and `tokens.ts`, and they are kept in step by hand, as the light colors already are.
- ADR 0037 stays Accepted; this ADR replaces its decision 3.

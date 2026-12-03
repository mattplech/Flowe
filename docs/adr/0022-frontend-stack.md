# 0022. Frontend stack

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-02 (Markdown: the textarea gets a toolbar whose buttons insert Markdown, §8.3; the decision is unchanged)
- **Related:** requirements §4.1, §4.5, §5.6, §13, §14.1, §14.5 · architecture: [Frontend](../architecture.md#23-frontend), [Libraries](../architecture.md#24-libraries)

## Context

- Fixed: React with strict TypeScript, built with Vite (§4.1).
- Server state lives in a query cache that live updates patch (§4.5, §5.6). The UI uses a feature-based structure and shared components on design tokens for two themes (§5.6).
- It must be fully keyboard-operable and accessible, work on phones with touch, and limit re-renders to what changed (§13, §14.5).
- ESLint and Prettier are required; `any` is not allowed (§14.1).

## Decision

| Concern | Choice | Reason |
|---|---|---|
| Rendering optimisation | React Compiler | Automatic memoization; §14.5 suggests it; avoids blanket manual `memo` |
| Routing | TanStack Router (file-based) | Type-safe routes and search params (filters, task dialog), integrates with TanStack Query |
| Server state | TanStack Query | Cache patched by live events and optimistic mutations; mutation scopes keep moves ordered |
| UI-only state | Zustand | Drag session, animation queue, highlights and popups, kept outside rendering |
| Components | React Aria Components | Strong accessibility, focus management, keyboard and touch behaviour; unstyled |
| Dates | `@internationalized/date` | Time-zone-aware, and the same model React Aria's date picker uses |
| Styling | CSS Modules + design tokens as CSS variables | No runtime cost, works with a strict CSP, explicit tokens for both themes |
| Forms | react-hook-form | Dirty tracking (unsaved edits are never replaced silently) and server field errors |
| Markdown | react-markdown + remark-gfm + rehype-sanitize; textarea with a preview tab | No raw HTML; a plain textarea is accessible and works on phones |
| Package manager | npm | Bundled with Node.js; one fewer tool |

- **Structure:** `app/`, `routes/` (thin), `features/<feature>/` and `shared/` (`api`, `ui`, `tokens`, `lib`). Features import other features only through their public `index.ts`; `eslint-plugin-boundaries` enforces this.
- **Linting:** typescript-eslint `strict-type-checked`, react-hooks (including the compiler rules), jsx-a11y, the TanStack Query plugin and boundaries; Prettier formats. `tsconfig` uses `strict`, `noUncheckedIndexedAccess` and `exactOptionalPropertyTypes`.

## Alternatives considered

- **React Router.** Mature, but search-param typing is weaker, and the filters and dialogs live in the URL.
- **Redux Toolkit / RTK Query.** More structure than needed next to TanStack Query.
- **Tailwind CSS.** Productive, but utility-heavy markup is harder to read, and readable code is a primary goal (§1.1). Tokens would be CSS variables either way.
- **Radix UI / shadcn/ui.** Popular, but React Aria has stronger touch and screen-reader behaviour and active maintenance.
- **MUI or other styled kits.** Heavy and opinionated about the look, which conflicts with a custom design system.
- **Next.js / SSR.** Unnecessary: one .NET process serves a static SPA (§4.2).

## Consequences

- A small, explicit stack in which every library has one job.
- Design components are built in-house on React Aria primitives; this takes longer upfront and keeps the design consistent.
- Toasts and some React Aria components may still be marked beta; if so, the shared UI layer wraps them so swapping is local.

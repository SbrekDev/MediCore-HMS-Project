# MediCore HMS — design system

Status: **current.** Synchronized from `frontend/src/index.css` after the redesign shell landed (Tailwind v4 `@theme`). The values below are the project's real tokens; the earlier Vite scaffold (purple `#aa3bff`, centred 1126 px column) is gone.

## Colour

| Token | Value | Usage |
|---|---|---|
| `--color-ink` | `#2b3d39` | strongest neutral, rarely used |
| `--color-sidebar` / `--color-sidebar-hover` / `--color-sidebar-ink` | `#e9efed` / `#dfe7e5` / `#425c57` | sidebar surface (a light cool gray that separates it from the canvas without going dark), hover, resting text |
| `--color-canvas` | `#f6f9f8` | page background |
| `--color-card` | `#ffffff` | cards, tables, dialogs |
| `--color-line` / `--color-line-strong` | `#e4ecea` / `#d3e0dd` | dividers, input borders |
| `--color-text` / `--color-muted` / `--color-muted-2` | `#24352f` / `#5c6f6c` / `#8d9d9a` | body, secondary, tertiary text |
| `--color-brand` / `--color-brand-ink` / `--color-brand-wash` | `#0d9488` / `#0b7c72` / `#e3f3f1` | primary action, links, selection |
| `--color-ok` / `--color-ok-wash` | `#1a7f43` / `#e7f4ec` | completed, success |
| `--color-warn` / `--color-warn-wash` | `#a15c07` / `#fcf2e2` | sobreturno, warning |
| `--color-danger` / `--color-danger-wash` | `#b42318` / `#fdeceb` | no-show, destructive, errors |
| `--color-neutral` / `--color-neutral-wash` | `#5a6b68` / `#eceff0` | cancelled, muted status |

Status colours exist as a pair (ink on wash) and are always used together for badges and pills. There is no dark-scheme token set: the app is light-only by decision.

## Typography

`--font-sans`: `system-ui, 'Segoe UI', Roboto, sans-serif` — everything.
`--font-mono`: `ui-monospace, Consolas, monospace` — times, document numbers, counters (always with `tabular-nums`).

Scale in use (Tailwind defaults, no custom overrides): page title `text-[17px]`/`text-2xl` depending on screen, card headings `text-sm font-semibold`, body `text-sm`, captions `text-[11px]`. Uppercase micro-labels use `text-[11px] tracking-wide`.

## Radius, shadow, spacing

- `--radius-card` `14px` for cards and panels; `--radius-control` `9px` for buttons and inputs; `999px` for pills.
- `--shadow-card`: `0 1px 2px rgba(9,26,24,.04), 0 6px 18px -14px rgba(9,26,24,.18)` — deliberately soft.
- Spacing: Tailwind default scale, in practice `gap-4`/`gap-5` between sections, `p-4`/`p-6` inside cards.

## Component rules
- Shell: fixed 272px sidebar (`lg:` breakpoint and up, 72px icon rail below), 64px topbar, content on `canvas` with `p-6`. A permanent 72px rail is under design in `design/call-center-scheduling/`; until that lands, 272px is the shipped truth.
- Nav: **light gray sidebar** (`--color-sidebar`, a cool gray with a green cast so it belongs to the palette) with a right border, not a dark block; icons are inline SVG 16–19px, stroke 1.7, `aria-hidden`; the active item uses `aria-current="page"` with a brand wash and brand-ink text.
- Cards: one `border border-line`, `rounded-card`, `bg-card`, `shadow-card`; never nested more than one level.
- Tables: uppercase `text-[11px]` headers on `bg-card`, rows separated by `border-line`, hover `bg-canvas`.
- Forms: label above field, `rounded-control`, `border-line`, focus ring in brand at 45% alpha, errors as `text-danger` plus `role="alert"`.
- Feedback: page-level problems use `role="alert"`; inline field errors sit under the field.
- Focus: `a`, `button` and `input` always show `3px solid rgba(13,148,136,.45)` with `2px` offset (`frontend/src/index.css`). Never remove it without an equivalent replacement.
- Motion: `prefers-reduced-motion: reduce` collapses every transition and animation to `0.01ms`; no state may depend on animation alone.

## Component vocabulary
Screens do not write utility classes for controls, tables, cards or badges: they compose
`frontend/src/components/ui/` — Button, Input/Select/Textarea/Checkbox, Field (label + hint +
error wiring), Card/CardHeader, Table/Th/Td, Badge (brand/ok/warn/danger/neutral), Alert,
EmptyState and PageHeader. Appointment statuses share one vocabulary in
`frontend/src/components/appointmentStatus.ts`. Adding a primitive is preferred over writing a
one-off style; a raw control inside a screen is a defect.

## Known debt
`TodayPage` still carries a private copy of the status-to-tone mapping instead of importing the
shared helper. Its markup was restored from git after a careless edit, and converging it is a
follow-up, not a silent divergence.

# Interactive component specification

Four components: table, form, error summary, health badge. Server-rendered Razor partials; no client state.

## Control trigger and reuse boundary

- New components justified by the two catalog screens; no existing library inspected (none — greenfield).
- Table: semantic purpose — list items with Name, Version, Status. Consumers: Catalog list. Excluded: sorting, selection, pagination.
- Form: labeled fields with hints and inline errors. Consumers: New item form. Excluded: multi-step, autosave, file upload.
- Error summary: failed-submit report with links to fields. Consumers: New item form. Excluded: success or warning toasts.
- Health badge: item status label (e.g. Stable, Preview). Consumers: table cells. Excluded: interactive behavior — static text with icon, never a control.
- Platform: server-rendered HTML; pointer, keyboard, touch via native controls.

## Public interface and anatomy

- Table: inputs — item rows (name, version, status); slots — empty-state copy; events — none (links only). Parts: `table`, caption, header row, body rows; semantic roles native. Hit area: row links ≥ 44px height. Content: names wrap; no truncation of status.
- Form: inputs — field values, errors, hints; defaults — blank; ownership — server owns values across posts. Events: submit, cancel navigation. Parts: `form`, labeled inputs, hint text, inline error slots. Focusable: inputs and buttons only. Hit area: controls ≥ 44px.
- Error summary: inputs — error list with field anchors; events — none. Parts: `role="alert"` region, heading, anchor list. Focusable: container (`tabindex="-1"`) for programmatic focus. Decorative icons: none — error icon is meaningful and paired with text.
- Health badge: inputs — status value; events — none. Parts: text + SVG icon; `span`, no role override. Meaningful icon always paired with visible label (never color- or icon-only).
- Tokens: `surface-raised`, `text-primary`/`text-secondary`, `accent-action`, `status-error`, `target-min`, `motion-short` (see [design system](2026-12-13-19-10-design-system.md)).

## Interaction transition contract

| Current state | Pointer/key/assistive event | Guard | Next state | Emitted event | Focus and announcement |
|---|---|---|---|---|---|
| Table ready | activate row link (Enter/click/tap) | — | navigated (out of scope) | navigation | focus to destination |
| Table empty | activate New item | — | form editing | navigation | first field |
| Form editing | submit (Enter/click/tap) | valid | saving | one save request | pending exposed, focus held |
| Form editing | submit | invalid | invalid | none (zero writes) | summary focused + announced |
| Form invalid | activate summary link / edit field | — | editing | none | field focused; error clears on fix |
| Form saving | second submit | — | saving (unchanged) | suppressed (no duplicate) | unchanged; pending still exposed |
| Form saving | save resolves | — | saved | redirect + confirmation | list heading; success announced once |
| Form saving | save rejects | — | editing (input retained) | error shown | error announced; retry reachable |
| Form editing/invalid | activate Cancel | — | list | none (zero writes) | list heading |
| Badge any | any | — | unchanged (static) | none | never focusable |

Keyboard contract: Tab enters in reading order; Enter submits; Escape has no dialog to close (native page — Escape does nothing, Cancel link is the escape path); focus returns to list heading after cancel/save; a control never becomes disabled except Save while saving, which keeps focus and exposes pending text. Pointer and keyboard reach identical outcomes: submit, cancel, retry, and summary-link navigation.

Reduced motion: transitions under `motion-short` are disabled when `prefers-reduced-motion` is set; pending and error states remain fully available as static text.

## Focused design evidence

- `ui-ux-pro-max`: referenced for intent only; installs nothing.
- No new domain search run: none — control patterns (native table, native form, alert summary, static badge) follow platform defaults plus the approved theme; no novel control concern.
- Adopted: native semantics, programmatic summary focus, suppressed duplicate submit, static badge. Rejected: custom dropdowns, icon-only status (violates no-color-only rule).

## Required diagrams

Components are covered by the experience diagrams hosted in the [UI/UX design](2026-12-13-19-10-ui-ux-design.md). No per-component state or sequence diagram is owned here (none — thin wrappers over native elements; transitions fully described in the contract table above).

## Component acceptance gates

- Commands: unbound — components do not exist yet. Blocks interaction, visual, and accessibility test binding until build.
- Planned coverage: every contract row exercised; duplicate-submit suppression verified by request count; zero focus defects; zero unexplained visual differences at 375/768/1024/1440 dark.
- Diagram gates: inherited from host document (see Diagrams table).

## Negative requirements

- No action from a disabled control: Save-while-saving emits nothing.
- No duplicate submit: second activation suppressed; exactly one request.
- No unlabeled icon control: badge carries visible text; no icon-only buttons exist.
- No layout-shifting feedback: error slots reserve space; pending text replaces button label in place.
- Invalid combinations rejected: badge without label; summary without anchors; errors without text — all fail closed at review.
- Rapid interruption, timeout, cancellation, long labels, removed focused elements: covered in interaction and accessibility cases; verified at build.
- Findings: none yet. Verifier-owned unknowns: request-count harness, visual runner. Review verdict: pending planner review.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-ui-ux-design-flowchart-catalog-tasks.drawio.svg | Flowchart | Flowchart: Catalog tasks | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |
| 2026-12-13-19-10-ui-ux-design-state-catalog-screens.drawio.svg | State | State: Catalog screens | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |

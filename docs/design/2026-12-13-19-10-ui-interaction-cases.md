# UI interaction cases

Catalog search and new-item creation: visible state, focus, and side effects per transition, including interruption and recovery.

## Selection trigger

- Controls: search form, new item form, error summary, retry control. Screens: [Catalog list and New item form](2026-12-13-19-10-screen-spec.md). Components: [table, form, error summary, health badge](2026-12-13-19-10-component-spec.md). Policy: zero writes on invalid submit or cancel; exactly one write per valid submit; input retained across failures.

## State-transition script

| Start and event | Next visible state | Focus and announcement | Side-effect oracle |
|---|---|---|---|
| Catalog ready; submit search "json" | Filtered table with matches | Focus stays in search; match count announced | Zero writes |
| Catalog ready; submit search with no matches | Empty state with clear-search action | Empty message exposed; clear reachable | Zero writes |
| Catalog ready; activate New item | Blank form | First field focused; form name exposed | Zero writes |
| Editing; submit blank Name | Invalid: summary + inline error; input retained | Summary focused; error linked to Name | Zero writes |
| Invalid; activate summary link | Same invalid state | Linked field focused; error still exposed | Zero writes |
| Invalid; correct Name and resubmit once or twice quickly | Saving; duplicate suppressed | Pending exposed without focus loss | Exactly one save request |
| Saving; save resolves | Redirect to list with confirmation | List heading focused; success announced once | Exactly one item saved |
| Saving; save rejects | Editing with retained input; retry available | Error announced; retry reachable | Zero items saved; no false success |
| Editing; activate Cancel | List unchanged | Focus to list heading | Zero writes |
| Saving; navigate away (cancel if supported) | Contract-defined cancelled state | No update announced on detached view | No late duplicate request |

## Required data, fixtures and oracles

- Run-owned catalog: seeded items (e.g. "json-formatter", "yaml-linter"), new name "toml-viewer", blank and over-length names, deterministic delayed success and controlled failure.
- Field limits and cancellation policy: bound at build from approved validation (unbound — none yet).
- Observe persisted items and request count independently of displayed text.
- Tags map to entry-point tests at build; tiers per project test plan (unbound).

## Responsive and inclusive checks

- Run search, create, cancel, and recovery through keyboard, pointer, and touch. Every modality reaches the same persisted state, single-request count, and recoverable error.
- Pressing or tapping outside an action target never submits or discards retained input.
- At 375 and 1440 widths, actions stay reachable, text never covers controls, and keyboard order matches reading order.
- Motion, localization, and AT expectations defer to the [design system](2026-12-13-19-10-design-system.md) and [accessibility cases](2026-12-13-19-10-accessibility-cases.md); include one long translated name and reduced-motion pass.

## Isolation and cleanup

- Start each case from the seeded catalog and a fresh session. Cancel pending saves, close sessions, clear owned browser state, delete owned items. Prove zero pending requests and zero owned records. Restoring a shared real catalog is not an acceptable fixture strategy.

## Required diagrams

Covered by the experience diagrams hosted in the [UI/UX design](2026-12-13-19-10-ui-ux-design.md): flowchart (search/create decisions, success, cancel, recovery) and state diagram (editing, invalid, saving, error transitions with retry and duplicate-submit guard). No separate diagram owned here (none).

## Project-command bindings and binary gates

- UI test owner binds the interaction runner, browser matrix, request observer, persistence verifier, and cleanup commands at build. Commands are **unbound** (no implementation yet).
- Pass requires: every transition's text, focus, announcement, and side-effect assertions hold; zero duplicate or late requests; all viewport cases pass; cleanup counts 0.
- Section 8.4 checks: fresh export/source count 1 per hosted SVG; box check `ok` (see step return).
- Documentation-only authoring has no runtime coverage/mutation gate; adopted UI code keeps applicable tier gates.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-ui-ux-design-flowchart-catalog-tasks.drawio.svg | Flowchart | Flowchart: Catalog tasks | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |
| 2026-12-13-19-10-ui-ux-design-state-catalog-screens.drawio.svg | State | State: Catalog screens | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |

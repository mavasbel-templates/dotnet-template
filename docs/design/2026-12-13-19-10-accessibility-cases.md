# Accessibility cases

Prove catalog search and item creation are perceivable, operable, and recoverable with keyboard, pointer, touch, and assistive technology. Evaluation script, not a conformance claim.

## Selection trigger and evaluation contract

- User-facing controls, content structure, focus, errors, and responsive layout of both catalog screens.
- Binds the [accessibility verification design](2026-12-13-19-10-accessibility.md) (WCAG 2.2 AA proposed, owner to confirm), the [design system](2026-12-13-19-10-design-system.md) tokens, and the supported browser/AT matrix (unbound — owner to confirm).
- Example task: create item "toml-viewer" via keyboard while a screen reader runs; recover from a blank-name submit.

## Task transcript and observations

| Task step | Keyboard-only observation required | Assistive observation required | Failure condition |
|---|---|---|---|
| Reach search and submit "toml" | Traversal reaches search and New item; focus visible | Search field and table named; match count announced | Hidden or unreachable control |
| Open new item form | New item activatable; focus lands on first field | Form and fields named | Focus lost or misplaced |
| Submit blank Name | Correction reachable without restart | Field marked invalid; summary linked to field; summary focused | Color-only error or unlinked message |
| Correct and resubmit valid form | Input retained and editable; single save | Error clears; pending exposed; success announced once | Stale error, trapped focus, or duplicate announcement |
| Trigger save failure | Retry reachable; no keyboard trap | Failure explained without internal details | False success or inaccessible recovery |
| Trigger load failure on list | Retry reachable via keyboard | Failure announced once | Silent failure or trap |

## Criterion-to-interaction evidence

- For each applicable WCAG 2.2 AA criterion: bind identifier, authoritative URL, tested interaction, environment, and pass/fail evidence at build (unbound — no UI yet).
- Name/role/value: search field, form fields, Save, Cancel, Retry. Keyboard/focus: full create task plus retry traversal. Error identification: blank submit and correction.
- A deliberately unlabeled input in an isolated negative fixture must fail the name/role/value evaluation while the approved form passes.
- Any failed criterion gets a remediation owner and a retest interaction; it stays open until the same evidence passes.

## Required data, fixtures and oracles

- Run-owned catalog; valid/invalid names ("toml-viewer", blank, over-length); delayed success and failure; accessible-name snapshots; independently verified item inventory.
- Record keyboard sequence, focus order, spoken output, and task result per environment. Bind exact labels from approved copy (unbound). Platform-specific speech allowed only under a documented equivalence rule.
- Automated checks complement, never replace, manual keyboard and AT evaluation.

## Responsive and inclusive evaluation

- Contrast, target-size, motion, zoom/reflow thresholds: text ≥ 4.5:1, non-text ≥ 3:1, targets ≥ 44px, motion off under `prefers-reduced-motion` (measured values pending rendered CSS — none).
- Test 375 width and 200% zoom, long translated labels, forced-colors/contrast modes, reduced motion. Record measured values, clipping, order changes, and whether status stays available without animation.
- Positive: complete and confirm one item creation. Negative: invalid input and save failure remain operable with zero unintended items.

## Isolation and cleanup

- Fresh browser profile and run-owned item namespace; no real user data. Restore zoom, motion, and contrast settings; cancel pending requests; delete owned items. Cleanup proves zero pending requests, zero owned items, and restored settings. Keep sanitized observations, never personal details.

## Required diagrams

Covered by the experience diagrams hosted in the [UI/UX design](2026-12-13-19-10-ui-ux-design.md): flowchart (keyboard task path, error recovery, escape) and state diagram (focus and announcements across validation and save states). A screenshot is supporting evidence, not a substitute diagram kind. No separate diagram owned here (none).

## Project-command bindings and binary gates

- Accessibility owner binds automated evaluation, task runner, inventory, and cleanup commands plus manual-row reviewers, procedures, evidence paths, and a report verifier at build. Commands and numeric targets are **unbound**.
- Pass requires: all task observations in every supported environment; zero violated requirements; measured values within limits; complete signed manual evidence; exactly one item on positive flow, zero on rejected flows; cleanup counts 0. An automated-only run cannot close manual rows.
- Section 8.4 checks: fresh export/source count 1 per hosted SVG; box check `ok` (see step return). Template documentation has no runtime coverage/mutation run; changed UI retains its code gates.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-ui-ux-design-flowchart-catalog-tasks.drawio.svg | Flowchart | Flowchart: Catalog tasks | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |
| 2026-12-13-19-10-ui-ux-design-state-catalog-screens.drawio.svg | State | State: Catalog screens | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |

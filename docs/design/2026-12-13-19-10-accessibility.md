# Accessibility verification design

Catalog tasks must be operable and understandable with keyboard, pointer, touch, and assistive technology. Target: WCAG 2.2 AA (owner to confirm).

## Accessibility scope and target

- Tasks: search the catalog; open the new item form; submit valid and invalid forms; recover from errors; retry failed loads.
- Screens/components: Catalog list, New item form; table, form, error summary, health badge.
- Platform evidence: none — no rendered UI yet; matrix to be desktop browsers plus keyboard-only and one screen reader (owner to confirm exact combinations).
- Standard: WCAG 2.2 AA proposed; owner-confirmed version and level pending (unresolved verifier: owner).
- Existing audit findings: none (greenfield). Exclusions: none — all catalog paths in scope.
- Conformance is not claimed from automated checks alone; manual keyboard and AT rows are required.

## Outcome-specific guidance

- `ui-ux-pro-max`: referenced for intent only; installs nothing.
- No new domain search run: none — outcomes (error-summary focus, unobscured focus, status identification) are standard form patterns covered by the approved theme constraints (visible focus, 4.5:1 text, 3:1 non-text, reduced motion).
- Adopted: summary `role="alert"` with programmatic focus; inline errors linked via `aria-describedby`; badge status as text; focus-visible ring on all interactive elements.

## Task and criterion mapping

| Task/element | Criterion or platform requirement | Keyboard/input behavior | Name/role/state/announcement | Manual method | Expected result |
|---|---|---|---|---|---|
| Search catalog | Operable controls; visible focus | Tab to search; type; Enter | search field named; results count announced | keyboard-only pass | matching items shown; focus meaningful |
| Submit valid form | Status feedback | Tab through fields; Enter to save | pending exposed; success announced once | keyboard + SR pass | one item saved; confirmation announced |
| Submit blank field | Error identification | Submit; Tab via summary links | field marked invalid; error linked to field | keyboard + SR pass | summary focused; correction reachable |
| Correct and resubmit | Error clearing | Edit; resubmit | error clears; success understandable | keyboard + SR pass | no stale error; no trapped focus |
| Load failure + retry | Failure recovery | Tab to Retry; Enter | failure explained; retry reachable | keyboard-only pass | no false success; list recovers |
| Badge status | Non-color status | n/a (static) | status as text, not color-only | visual + SR pass | status perceivable without color |
| Full task | Focus order = visual; 44px targets | full keyboard traversal | every control named and reachable | keyboard-only pass | zero traps; order matches reading |

Contrast thresholds: text ≥ 4.5:1; non-text (focus ring, icons, inputs) ≥ 3:1 — measured values pending rendered CSS (none). Zoom/reflow, long labels, reduced motion, and pointer/touch alternatives are exercised in the [accessibility cases](2026-12-13-19-10-accessibility-cases.md).

## Remediation and exceptions

- Failed criteria: none recorded (no UI to test yet).
- Requested exceptions: none. Any future failure retains its record with owner, due date, and retest; an approved exception never marks the failure conformant.

## Required diagrams

Keyboard and focus paths are covered by the experience diagrams hosted in the [UI/UX design](2026-12-13-19-10-ui-ux-design.md). No separate flowchart or state diagram is owned here (none).

## Automated and manual gates

- Commands: unbound — no accessibility runner, report validator, or results verifier is bound (no implementation yet). This blocks any conformance claim until build.
- Manual rows: each mapping row binds a reviewer, scripted procedure, evidence path, and a result-record check at build; manual review is never an executable placeholder.
- Pass requires: every row observed in each supported environment; measured contrast within limits; zero unresolved target-level findings; cleanup of test data.
- Diagram gates: inherited from host document (see Diagrams table).

## Negative requirements

- Tested: no pointer (keyboard-only full task); missing/failed load; long/localized text; validation failure; obscured focus; rapid state changes; timeout; cancellation.
- No focus traps; no color-only meaning; no silent errors; no drag-only actions (no drag interactions exist).
- Evidence: none yet. Unknown verifiers: browser/SR matrix, contrast measurements, manual reviewers (owner). Review verdict: pending planner review.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-ui-ux-design-flowchart-catalog-tasks.drawio.svg | Flowchart | Flowchart: Catalog tasks | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |
| 2026-12-13-19-10-ui-ux-design-state-catalog-screens.drawio.svg | State | State: Catalog screens | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |

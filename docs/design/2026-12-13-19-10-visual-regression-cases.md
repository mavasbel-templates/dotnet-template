# Visual regression cases

Detect unintended rendering differences in the catalog screens using controlled captures and explicitly approved baselines.

## Selection trigger

- CSS, typography, component states, and responsive layout of the Catalog list and New item form, bound to the [design system](2026-12-13-19-10-design-system.md) tokens. Baseline approver: owner (unbound).
- A matching image never proves interaction or accessibility correctness; those live in the [UI interaction](2026-12-13-19-10-ui-interaction-cases.md) and [accessibility cases](2026-12-13-19-10-accessibility-cases.md).

## Capture manifest

| Capture state | Fixture and readiness condition | Required visual oracle | Negative regression to detect |
|---|---|---|---|
| List populated, wide (1440) | two fixed items, fonts loaded | table aligned; search and New item placed per spec | shifted columns or missing action |
| List populated, narrow (375) | same data at 375 width | no overlap or clipped status/action | long name covers badge or action |
| List empty | zero items, stable empty copy | approved empty copy and New item visible | blank region without explanation |
| List loading | controlled unresolved request | defined placeholder dimensions | layout jump or missing placeholder |
| List error | controlled rejected request | error text and Retry visible | error text cropped or missing |
| Form invalid, narrow (375) | fixed invalid fixture, fonts loaded | summary + inline errors legible, no overlap | summary covers first field |
| Localized/large text | fixed long translated labels at 200% text scaling | legible, complete content per layout policy | truncated label or control |

## Required data, fixtures and oracles

- Bind at build (unbound): exact viewport dimensions, pixel ratio, browser/OS/rendering versions, dark theme, locale, timezone, font digests, clock; frozen randomness and animation; explicit readiness waits (never arbitrary sleeps).
- Immutable synthetic items; approved baseline images; candidate images; difference artifacts. Comparison algorithm, channel/pixel tolerances, and maximum changed area fixed before seeing candidates. Masks need a justified region and must never hide required totals, errors, or controls.

## Comparison protocol

1. Render the unchanged baseline revision twice under the bound environment; comparisons must satisfy the stability threshold.
2. Capture candidate for every manifest row and compare without automatically updating baselines.
3. Positive control: identical fixture matches within approved tolerance.
4. Negative control: intentionally hide the health badge in an isolated fixture; comparison must reject it.
5. Approver classifies every difference as intended or regression; intentional differences require a separately approved baseline change with retained old digest.

## Isolation and cleanup

- Fresh profiles and run-owned output directories; never overwrite canonical baselines during testing. Stop browsers and pending requests; remove owned candidate scratch images after evidence retention; prove zero active browsers/tasks and zero unapproved baseline modifications. Retain only declared baseline/candidate/diff evidence with its environment manifest.

## Required diagrams

Covered by the experience flowchart hosted in the [UI/UX design](2026-12-13-19-10-ui-ux-design.md) (procedure path: entry, task, validation decision, recovery). A dedicated visual-baseline decision flow with readiness, capture, stability/comparison, and separately approved baseline-update guards: deferred — none, no capture pipeline exists yet; to be drawn when the visual runner is bound. Screenshots remain evidence, not a new diagram kind.

## Project-command bindings and binary gates

- Visual test owner binds capture, comparison, manifest-validation, baseline-integrity, and cleanup commands with selectors, tolerances, and evidence paths at build. These are **unbound**.
- Pass requires: every capture present; stability and unchanged positive control within tolerance; intentional hidden-badge negative rejected; zero unreviewed differences; zero unapproved baseline edits; cleanup counts 0.
- Section 8.4 checks: fresh export/source count 1 per hosted SVG; box check `ok` (see step return). Documentation authoring has no runtime coverage/mutation gate; visual comparison does not replace adopted code's test tiers.

## Diagrams

| File | Kind | Title | Parent | Embed |
|---|---|---|---|---|
| 2026-12-13-19-10-ui-ux-design-flowchart-catalog-tasks.drawio.svg | Flowchart | Flowchart: Catalog tasks | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |
| 2026-12-13-19-10-ui-ux-design-state-catalog-screens.drawio.svg | State | State: Catalog screens | host: 2026-12-13-19-10-ui-ux-design.md | host: 2026-12-13-19-10-ui-ux-design.md |

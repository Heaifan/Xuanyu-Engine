# XYUI Spacing System V1.0

- Status: **Design baseline approved; implementation not yet started**
- Applies to: XYE desktop UI and all XYUI production workspaces
- Branch at authoring: `XYUI`
- Baseline: `98e95beeb4549a2ea0116e8d5f57afa8f6488c3f`
- Unit: DIP (Avalonia device-independent pixels), not physical screen pixels
- Owner: XYUI shared UI system

## 1. Goals and non-goals

This standard defines a single semantic spacing vocabulary for margins, padding, gaps, and layout separation. It prevents each workspace from inventing local values while preserving deliberate compact layouts.

It does not define control dimensions, icon geometry, border thickness, typography, hit targets, viewport coordinates, graph coordinates, or animation distances. Those belong to their respective component/layout contracts.

The scale is a design vocabulary, not permission to mechanically replace every numeric literal.

## 2. Base scale

The system uses a 4-DIP rhythm with a 2-DIP micro-adjustment tier. Values are selected by semantic role, not by visual guesswork.

| Token | Value | Intended meaning |
|---|---:|---|
| None | 0 | No separation; explicitly intentional |
| Micro | 2 | Optical correction or hairline-adjacent micro spacing only |
| Xs | 4 | Icon/text adjacency, compact inline separation |
| Sm | 6 | Dense control-internal separation where 4 is too tight |
| Md | 8 | Default component gap and compact content inset |
| Lg | 12 | Related field/row grouping |
| Xl | 16 | Standard group or panel content inset |
| Xxl | 20 | Separation between related groups in comfortable layouts |
| Xxxl | 24 | Card/section separation |
| Huge | 32 | Major panel subsection separation |
| XHuge | 40 | Large content-region separation |
| XXHuge | 48 | Workspace-level separation |
| XXXHuge | 64 | Rare large composition separation |

Allowed scale values are therefore: **0, 2, 4, 6, 8, 12, 16, 20, 24, 32, 40, 48, 64 DIP**.

Values 2 and 6 are deliberate exceptions to the 4-DIP rhythm. They must not become generic defaults. Values 10, 14, 18, 22, 28, etc. are not spacing tokens; if a real component needs such a value, classify it as a component dimension or propose a reviewed scale change.

## 3. Semantic rules

| Semantic role | Compact | Comfortable |
|---|---:|---:|
| Icon to label | 4 | 8 |
| Adjacent inline controls | 4 | 8 |
| Rows within one field group | 4 | 8 |
| Related field groups | 8 | 16 |
| Card content inset | 8 | 16 |
| Panel content inset | 8 | 16 |
| Independent sections | 16 | 24 |
| Major workspace regions | 24 | 32 |

Additional rules:

1. A semantic role selects a token; callers must not choose an arbitrary number.
2. Compact and Comfortable change spacing only. They must not silently change control heights, icon sizes, font sizes, hit targets, or data semantics.
3. Dense specialist surfaces (property inspectors, asset lists, timelines, node graphs) may use Compact. Comfortable is for forms and surfaces where readability benefits from more breathing room.
4. A component may own a documented local layout contract when its interaction or information density requires it. The contract must name the reason and be shared where reused.
5. Zero spacing is valid only when touching edges are intentional and visually verified.

## 4. Margin, padding, and gap

These properties share the same token scale but have different meanings:

- **Gap / Spacing**: distance between siblings in a layout container.
- **Padding**: inset between a container boundary and its content.
- **Margin**: external separation from neighboring layout elements; prefer parent Gap when the parent owns the relationship.
- **Offsets / coordinates**: positioning, not spacing. Do not migrate them to spacing tokens.

Do not add both parent Gap and child Margin for the same relationship. Avoid compensating negative margins unless a documented rendering constraint requires them.

For asymmetric Insets, each side must independently map to a semantic token. Do not round an entire Thickness to one value if its sides serve different roles.

## 5. Density profiles

The existing `EditorDensity.Compact` and `EditorDensity.Standard` API is the migration point. V1.0 names the user-facing profiles **Compact** and **Comfortable**; implementation may retain the existing enum member `Standard` for source compatibility until a separately reviewed API migration.

| Area | Compact | Comfortable |
|---|---:|---:|
| Inspector row gap | 4 | 8 |
| Inspector group gap | 12 | 16 |
| Inspector horizontal inset | 8 | 12 |
| Inspector label/control gap | 8 | 8 |
| General card inset | 8 | 16 |
| General section gap | 16 | 24 |

The existing inspector label widths (64 / 80 DIP) are component geometry and remain governed by the inspector contract, not this spacing scale.

No user-facing density switch is introduced by this specification. Existing profile selection remains configuration-driven.

## 6. Existing component contracts

The following are dimensions or component-specific contracts, not generic spacing tokens. They remain in force unless their own design review changes them:

- Standard buttons and single-line inputs: 28 DIP high.
- Main toolbar buttons: approved 36 DIP square where specified; toolbar row heights remain independently governed.
- Inspector headers and group headers: 28 DIP.
- Inspector object header: 40 DIP.
- Toggle switch: 32 × 16 DIP; minimum row height 24 DIP.
- Slider track: 4 DIP; handle: 12 DIP.
- Splitter hit width: 6 DIP.
- Scrollbar width: 6 DIP.
- Status bar: 24 DIP.
- Tree indentation and connector-line geometry: governed by the tree contract.
- XYL node card header, input row, formula field, ports, and graph connections: governed by the approved node-card layout contract; use spacing tokens for their separations, not for their dimensions.

These values must not be mechanically changed merely because they are not multiples of four.

## 7. Token API requirements

The shared `EditorSpacing` implementation must expose named constants for every scale value and semantic accessors for profile-dependent values.

Requirements:

- One canonical definition in the XYUI shared UI assembly.
- Production workspaces reference the shared API; no duplicate local spacing classes or repeated magic values for shared roles.
- Keep the current public API source-compatible during migration where practical.
- Do not introduce a second parallel spacing system.
- Use `Thickness` helpers only when they improve reuse and preserve explicit per-side semantics.
- Avoid helpers used once that merely wrap a literal.
- The token API must not hide control dimensions behind spacing names.

Suggested canonical names:

```csharp
None, Micro, Xs, Sm, Md, Lg, Xl, Xxl,
Xxxl, Huge, XHuge, XXHuge, XXXHuge
```

Profile-specific semantic properties should use role names (for example `InspectorRowGap`, `InspectorGroupGap`, `PanelContentInset`) rather than generic `Gap1` / `Gap2` aliases.

## 8. Audit and migration rules

Every numeric match must be classified before modification:

1. **Spacing**: sibling gap, margin, padding, section separation. Migrate to a semantic token.
2. **Component dimension**: width, height, row height, icon slot, border, hit target. Keep in the component contract.
3. **Positioning**: Canvas coordinates, transforms, offsets, graph coordinates, viewport placement. Do not migrate.
4. **Data/business value**: numeric model values, units, timing, domain parameters. Do not migrate.
5. **Rendering correction**: optical alignment, stroke compensation, negative overlap. Keep only with a documented reason and a narrow scope.

Migration sequence:

1. Inventory all XYUI production spacing expressions and their owning layouts.
2. Classify each occurrence using surrounding source context; raw text search is only a candidate generator.
3. Map each true spacing occurrence to a semantic role and density profile.
4. Update the shared token API and consumers in bounded work-domain batches.
5. Remove duplicate local spacing definitions only after all consumers are migrated.
6. Verify visual behavior in XYA, XYS, XYL, XYR, XYV, terrain, simulation, and shared shell surfaces.
7. Run Release, existing tests, 5+100 governance, SRP, XYT CPU, Native Parser, run synchronization, and GUI regression. Record each result separately; no inferred PASS.

Do not perform global regex replacement of numeric literals. Do not alter approved icon geometry, frozen workspace layouts, control dimensions, business behavior, or data protocols as part of spacing migration.

## 9. Acceptance criteria

- Every active production spacing call site is mapped to a token or has a documented component-specific exception.
- No duplicated workspace-level spacing vocabulary remains for shared semantic roles.
- Compact and Comfortable profiles resolve to the values in this document.
- Existing approved component dimensions and interaction behavior remain unchanged.
- Release and automated gates are evidenced independently.
- GUI checks cover representative compact and comfortable surfaces in light and dark themes.
- Source Issue Index records entry points, exceptions, migration state, and evidence.
- This document's status changes from **Design baseline approved** to **Implemented and verified** only after all applicable gates and GUI checks pass.

## 10. Relationship to existing standards

This document supersedes ad-hoc numeric choices for generic spacing roles. It does not silently override existing component-specific dimensions in `docs/XYUI/standards.md`. Where the older document specifies a spacing value (for example, inspector gaps or toolbar icon/text separation), the implementation migration must reconcile it with this semantic scale and update the older rule to reference the corresponding token.

Until that reconciliation and implementation are complete, this document is an approved design baseline, not proof of global runtime adoption.

---
name: vanilla-ui
description: Design or review Project GU interfaces using RimWorld-native visual and interaction conventions.
---
# Vanilla UI — pilot

Read only the affected interface, its functional contract and relevant approved references. The owner wants vanilla or vanilla-adjacent UI, not generic AI dashboards. This is an initial directive awaiting owner-approved screenshots.

- Start with comparable native 1.7 inspection tabs, dialogs, lists, bars or gizmos. Verify actual widget APIs; reuse native components, typography, spacing, tooltips, colors, selection and confirmation conventions where practical.
- Prefer compact readable rows, useful status labels, clear controls and consistent information hierarchy. Avoid unnecessary metric cards, decorative panels, gradients, oversized headings, pills and novelty effects. Cultivation may have purposeful distinctive art; decoration must not displace useful information.
- Preserve every authorized action, validation, disabled reason and existing semantics. Never invent data or hide costs. Avoid new per-frame global scans, repeated allocations and costly visual effects.
- Request or use a small relevant reference set (native screenshots, current GU screenshot, owner-approved/rejected examples). If absent, label recommendations provisional; do not claim vanilla fidelity verified.
- For design tasks, produce a concise proposal or mockup before code. For implementation, test actual game UI at representative resolution/UI scaling, with long labels, empty/full lists, disabled state and scrolling. Compare rendered before/after screenshots and ask owner approval.
- Report native widgets used, deviations and rationale, screenshots/test limitations and measured or inspected performance risks.

Relevant starting point: docs/ALPHA-4A-APERTURE-INTERFACE.md. Do not read unrelated ecology documents.

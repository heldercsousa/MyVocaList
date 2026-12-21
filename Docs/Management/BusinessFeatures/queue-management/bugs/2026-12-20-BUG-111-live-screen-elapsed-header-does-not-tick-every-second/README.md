---
id: BUG-111
title: Live screen Elapsed header does not tick every second
status: ✅ Fixed
severity: Major
target: 2026-12-20
parent: queue-management
goal: ElapsedText only refreshes on state changes (REQ-QUEUE-11); it must update each second while Started.
closed: 2026-12
kind: bug
---

# Live screen Elapsed header does not tick every second

ElapsedText only refreshes on state changes (REQ-QUEUE-11); it must update each second while Started.

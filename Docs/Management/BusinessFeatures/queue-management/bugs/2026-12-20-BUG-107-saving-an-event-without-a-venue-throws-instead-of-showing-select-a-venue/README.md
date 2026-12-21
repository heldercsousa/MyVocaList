---
id: BUG-107
title: Saving an event without a venue throws instead of showing Select a venue
status: 💡 Pending
severity: Major
target: 2026-12-20
parent: queue-management
goal: EventService.ValidateAsync looks up venue id 0 and throws ArgumentOutOfRangeException; per the spec it must return the validation message Select a venue (REQ-QUEUE validation table).
kind: bug
---

# Saving an event without a venue throws instead of showing Select a venue

EventService.ValidateAsync looks up venue id 0 and throws ArgumentOutOfRangeException; per the spec it must return the validation message Select a venue (REQ-QUEUE validation table).


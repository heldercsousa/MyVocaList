---
id: BUG-108
title: "Start event crashes the app: nested transaction in StartIfNoneRunningAsync"
status: ✅ Fixed
severity: Critical
target: 2026-12-20
parent: queue-management
goal: EventRepository.StartIfNoneRunningAsync opens its own transaction inside UnitOfWork.ExecuteAsync; InvalidOperationException kills the process (found on emulator 2026-12-20).
closed: 2026-12
kind: bug
---

# Start event crashes the app: nested transaction in StartIfNoneRunningAsync

EventRepository.StartIfNoneRunningAsync opens its own transaction inside UnitOfWork.ExecuteAsync; InvalidOperationException kills the process (found on emulator 2026-12-20).

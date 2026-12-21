---
id: BUG-106
title: Add event crashes the app (XAML load NullReferenceException in EventFormPage)
status: ✅ Fixed
severity: Major
target: 2026-12-20
parent: queue-management
goal: "Tapping Add event on the Queue list kills the process on Android: NullReferenceException in ApplyPropertiesVisitor.SetPropertyValue during XamlLoader.Load of the event form. Found in the T-060 emulator pass; blocks REQ-QUEUE-02 and every later check."
closed: 2026-12
kind: bug
---

# Add event crashes the app (XAML load NullReferenceException in EventFormPage)

Tapping Add event on the Queue list kills the process on Android: NullReferenceException in ApplyPropertiesVisitor.SetPropertyValue during XamlLoader.Load of the event form. Found in the T-060 emulator pass; blocks REQ-QUEUE-02 and every later check.

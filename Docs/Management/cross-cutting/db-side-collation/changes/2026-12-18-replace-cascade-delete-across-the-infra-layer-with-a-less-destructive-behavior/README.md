---
id: replace-cascade-delete-across-the-infra-layer-with-a-less-destructive-behavior
title: Replace cascade delete across the infra layer with a less destructive behavior
status: 💡 Pending
target: 2026-12-18
parent: db-side-collation
goal: Several relationships delete child rows automatically, such as artist and catalog links, song videos, and venue and event rows. Switch them to a non-destructive behavior so no delete removes related data unexpectedly. Cascade stays only where nothing paramount to app activity is affected.
kind: change
---

# Replace cascade delete across the infra layer with a less destructive behavior

Several relationships delete child rows automatically, such as artist and catalog links, song videos, and venue and event rows. Switch them to a non-destructive behavior so no delete removes related data unexpectedly. Cascade stays only where nothing paramount to app activity is affected.


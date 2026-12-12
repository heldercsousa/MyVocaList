---
id: one-document-per-external-data-source-with-an-index-live-docs-only-refer-to-them
title: One document per external data source, with an index; live docs only refer to them
status: ✅ Done
target: 2026-12-12
parent: music-sourcing-strategy
goal: Provider names live in one place, so replacing a source needs no search across the docs
closed: 2026-12
kind: change
---

# One document per external data source, with an index; live docs only refer to them

Provider names live in one place, so replacing a source needs no search across the docs


## Result (2026-12-12)
Documents are split by need under `Docs/Management/data-sources/`, with `README.md` as the index. Docs only; no build or tests run. Checked: backlog regeneration check, links into the new folder, and a search for the dropped provider names in live docs.

Not changed (code): the artist list item DTO and read model still map "MusicBrainz" to "MB".

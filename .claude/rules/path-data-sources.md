---
paths:
  - "**/Docs/**"
  - "**/.claude/library/**"
  - "**/Services/**"
  - "**/*Provider*.cs"
---

# External data sources — loaded when a doc, guide or service file is used

- Which provider serves each need: `Docs/Management/data-sources/README.md`. Read it before naming or choosing one.
- **Refer, do not repeat.** In a live spec, guide or item, write "the lyrics source" with a relative link to that need's document, not the provider name. An item whose subject is one provider may name it.
- **Files are named by need**, so a link stays valid when the provider changes.
- **Replacing a source:** write the change spec, then update that need's document and the index table.
- **Behaviour stays in the specs.** The documents say which source, on what terms and where to look; the acceptance criteria stay in the linked specs.
- **History keeps its names:** shipped specs, task logs, findings, archives and migrations are not rewritten.

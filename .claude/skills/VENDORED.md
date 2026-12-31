# Vendored skills

Copied verbatim from the `dotnet-skills` plugin v1.7.1 (commit `5ca5db8c`, MIT, © Aaron Stannard; `LICENSE` in each folder) on 2026-11-03, so the plugin can stay disabled — plugin skills ignore `skillOverrides`, and its other 35 skills + 6 agents cost ~4k tokens per agent start.

`modern-csharp-coding-standards` (upstream folder `csharp-coding-standards`) · `dependency-injection-patterns` (`microsoft-extensions-dependency-injection`) · `efcore-patterns` · `database-performance`.

Update: re-copy from a newer plugin version on purpose; never edit in place.

## Design review skills

`design-critique` · `accessibility-review` · `ux-copy`: copied verbatim on 2026-12-30 from Anthropic's `design` plugin v1.2.0 (Apache-2.0, `anthropics/knowledge-work-plugins`; `LICENSE` in each folder). Only these three, because plugin skills cannot be switched off one by one. `/sln-ux-review` runs them and holds our overrides; their links to `CONNECTORS.md` lead nowhere here and can be ignored.

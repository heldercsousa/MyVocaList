# Plan — "Find videos" page

Approved by Helder, 2026-12-08. Behavior: `requirements.md`. Structure: `design.md`. Order: `tasks.md`. All code runs in a worktree on a task branch, one writer per file.

## T1 Spike (stop for Helder afterwards)

1. Does the app see the address change when a result is tapped (`doUpdateVisitedHistory`)?
2. What does oEmbed return for an embed-disabled video, compared with a normal one?
3. Do the consent screen, playback and Back behave acceptably?
4. Is YouTube's own search box easy enough for changing the search? If not, add an app search field that reloads the results.

## T2–T4

As in `design.md`. Register the route in `Navigation/Routes.cs` and `AppShell.xaml.cs`, and the page and view model in `MauiProgram.cs` (sequential-only files).

## T5 Verification

- Build with 0 errors and the full test run.
- Phone: open from an empty form and from a filled one, change the search, add two videos, try one twice, check the warning on an embed-disabled one, Back to the form, Save (Helder taps it), reopen, play both.

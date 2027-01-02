---
id: app-ux-review
title: **UX and UI review of the whole app**
status: 💡 Pending
target: 2027-01-02
section: DevCycleCraft
goal: Every screen is reviewed on a device with the installed UX tools, and Helder gets one ranked list of what to improve.
pointer: DevCycleCraft/app-ux-review/
---

# UX and UI review of the whole app

Helder approved this item and its six tasks on 2027-01-02. So far only the queue screens were reviewed (Q2, `BusinessFeatures/queue-management/changes/2026-12-30-q2-ux-critique-of-the-queue-screens/ux-review.md`).

**Report only.** No code, style or spec of a screen changes here.

## Start when

- The list code split is finished (`split-crudlistviewmodelbase-into-smaller-focused-types`).
- The critical queue bugs are fixed: BUG-116 and the ones registered from Q2.

If one is still open, tell Helder which, and start only with R4, which neither of them touches.

## Tasks

| Task | Screens | Depends on |
|---|---|---|
| **R1** Navigation and consistency | Side menu and one capture of every screen: titles, back, colours, type, spacing, wording | – |
| **R2** Lists | Venues, Singers, Artists, Songs, and the artist catalog where the app shows it | – |
| **R3** Forms | Venue (and map picker), Singer, Artist, Song (and the in-app video search and player), pictures, unsaved-changes sheet | – |
| **R4** Secondary screens | Settings, Backup and restore, About, Feedback, What's New, update sheets | – |
| **R5** Accessibility | All screens: labels, contrast, font size 1.3 and 2.0, TalkBack speech | R1 |
| **R6** Summary | One ranked list over R1 to R5 and Q2 | R1 to R5 |

The queue screens count in R1 and R5 only. Q2 already holds their critique; do not repeat it.

## How

1. Each of R1 to R4 runs `/sln-ux-review`: `design-critique`, `accessibility-review`, `ux-copy`, the MD3 check and the Syncfusion check. The command file holds the procedure, the report table and the severities.
2. Each task writes `ux-review.md` in its own folder. Captures used as evidence go to `captures/` beside it.
3. Look at every capture before judging it. Separate what was seen from what is assumed.
4. R5 needs Helder for the TalkBack part, because speech cannot be read over adb. Prepare a short script for Helder; do the rest without Helder.
5. R6 groups findings by shared cause (a component, a style, a wording rule), ranks them, names the three to do first, and proposes backlog items. Helder picks; only then are they registered. Exception: a Critical or Major **bug** is registered when it is found (`bug-tracking.md`).

**Already known, do not report as new:** `form-fixes-found-in-the-2027-01-02-phone-check`, `list-page-fixes-found-in-the-2027-01-02-phone-check`, `screen-reader-labels-for-input-fields-and-row-checkboxes`, BUG-115. R6 includes them in its ranking.

## Device and data

- Phone first (S23 over USB). Before using it, check that nobody else is: Helder, or another session.
- Back up the app database right before each session and restore it right after. If the phone was used in between, do **not** restore; tell Helder. On 2027-01-01 a late restore lost entries.
- Invented names only in kept captures. Crop the status bar, and never keep a capture that shows a notification.
- Log each session in `Docs/DevEnv/device-debug-log.md`.

## Done when

- [ ] Every screen in the table has a review, or a stated reason why not.
- [ ] `ux-review.md` exists for R1 to R5, and the R6 summary is in this folder as `summary.md`.
- [ ] Helder has chosen what to do, and the chosen findings are in the backlog.

## Out of scope

Fixes, redesign mockups (Stitch is for a redesign that Helder asks for), iOS, and Expressive motion.

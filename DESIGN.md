---
version: alpha
name: MyVocaList
description: Dark Material 3 design system of a karaoke queue app. Generated from the XAML styles.
colors:
  primary: "#ffb1c0"
  on-primary: "#660029"
  primary-container: "#ff4c83"
  on-primary-container: "#5a0023"
  secondary: "#deb7ff"
  on-secondary: "#4a007f"
  secondary-container: "#6a17ad"
  on-secondary-container: "#d4a5ff"
  tertiary: "#e9c400"
  on-tertiary: "#3a3000"
  tertiary-container: "#c8a900"
  on-tertiary-container: "#4b3e00"
  error: "#ffb4ab"
  on-error: "#690005"
  error-container: "#93000a"
  on-error-container: "#ffdad6"
  background: "#131318"
  on-background: "#e4e1e9"
  surface: "#131318"
  on-surface: "#e4e1e9"
  surface-variant: "#35343a"
  on-surface-variant: "#e4bdc3"
  surface-container-lowest: "#0e0e13"
  surface-container-low: "#1b1b20"
  surface-container: "#1f1f25"
  surface-container-high: "#2a292f"
  surface-container-highest: "#35343a"
  surface-dim: "#131318"
  surface-bright: "#39383e"
  outline: "#ab888e"
  outline-variant: "#5b3f44"
  inverse-surface: "#e4e1e9"
  inverse-on-surface: "#303036"
  inverse-primary: "#bc0051"
typography:
  display-large:
    fontFamily: Roboto
    fontSize: 57px
    fontWeight: 400
  headline-large:
    fontFamily: Roboto
    fontSize: 32px
    fontWeight: 400
  headline-medium:
    fontFamily: Roboto
    fontSize: 28px
    fontWeight: 400
  title-medium:
    fontFamily: Roboto
    fontSize: 16px
    fontWeight: 500
  body-medium:
    fontFamily: Roboto
    fontSize: 14px
    fontWeight: 400
  label-large:
    fontFamily: Roboto
    fontSize: 14px
    fontWeight: 500
  title-large:
    fontFamily: Roboto
    fontSize: 22px
    fontWeight: 400
  body-large:
    fontFamily: Roboto
    fontSize: 16px
    fontWeight: 400
  body-small:
    fontFamily: Roboto
    fontSize: 12px
    fontWeight: 400
  label-medium:
    fontFamily: Roboto
    fontSize: 12px
    fontWeight: 500
  label-small:
    fontFamily: Roboto
    fontSize: 11px
    fontWeight: 500
rounded:
  sm: 4px
  md: 12px
  lg: 16px
  full: 999px
spacing:
  xs: 4px
  sm: 8px
  md: 16px
  lg: 24px
omitted:
  - motion
  - components
---

# MyVocaList

Karaoke queue manager. One host runs the queue on a phone at a live event: dim room, loud, one hand free, little time.

## Overview

- Dark theme only. The singer on stage and the next action matter most; statistics come after.
- Material Design 3, built with Syncfusion .NET MAUI controls. Static M3 only: no Expressive animation.
- English text, short labels, sentence case.

## Colors

Use roles, never raw values. One `primary` action per screen. `error` only for destructive actions and errors.

## Layout

- Phone portrait, 360 to 430 dp wide. 16 px side margins, 8 px grid.
- Touch targets are at least 48 px. The main action sits within thumb reach at the bottom.
- Lists: a leading element, a headline, one line of supporting text. The whole row is the tap target.

## Do's and Don'ts

- Do use bottom sheets for dialogs, and a labelled button for each choice.
- Do show an empty state that says what to do next.
- Don't use bottom app bars; Material 3 replaced them with toolbars.
- Don't put two filled `primary` buttons on one screen.
- Don't use real people, venues or songs as sample content.

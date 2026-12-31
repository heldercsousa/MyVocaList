# Theme & Locale Rules

## Theme Setup

Syncfusion is initialised in `MyVocaList/MauiProgram.cs`; `Resources/Styles/SyncfusionTheme.xaml` maps Syncfusion theme keys to our tokens. The app is **dark mode only** (light mode is planned for v2.0).

## Color System

Tokens, tonal palettes and gradients live in `MyVocaList/Resources/Styles/MaterialColors.xaml`; read values there.

- **Palette origin:** "Karaoke Neon" (hot pink, violet, gold), commit `cf2c201c`. It replaced the Indigo export from Material Theme Builder; the file header still says Indigo.
- Full token override in XAML. No `ThemeManager.Theme` seed color is set.
- The tonal palettes are used by the gradient brushes; update them together with the semantic tokens.

## Referencing Colors

Use `{StaticResource <Token>}`. **Never** raw hex, `Color.FromArgb` or `Colors.X` in XAML.

In `MaterialColors.xaml`, write opaque colors as 6-digit `#RRGGBB`, never `#FFRRGGBB` (the older tonal palettes still use 8 digits).

## Typography and Styles

Fonts are registered in `MauiProgram.cs`; type styles (`StyleClass="Body.Medium"` etc.), button, input and container styles are in `MyVocaList/Resources/Styles/MaterialStyles.xaml`. Look there before adding a style.

## Locale

English only; no localization framework and no `.resx` yet.

The app plans 6 languages and date formats differ (`MM/dd/yyyy` English, `dd/MM/yyyy` Brazilian Portuguese, Japanese TBD), so never hard-code one date format (`dialogs-validation.md § Masked inputs — dates`). Locale-aware masks are **future work**, waiting on localization.

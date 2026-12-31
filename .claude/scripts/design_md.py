"""Generate DESIGN.md (Google's design-system format for AI design tools) from the app's XAML styles.

  python .claude/scripts/design_md.py          write DESIGN.md
  python .claude/scripts/design_md.py --check  exit 1 when DESIGN.md is out of date

The XAML is the source of truth; never edit DESIGN.md by hand.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
STYLES = ROOT / "MyVocaList" / "Resources" / "Styles"
TARGET = ROOT / "DESIGN.md"
ROLES = ("Primary Secondary Tertiary Error Background Surface Outline Inverse").split()
WEIGHTS = {"RobotoRegular": 400, "RobotoMedium": 500, "RobotoBold": 700}

PROSE = """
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
"""


def kebab(name):
    return re.sub(r"(?<!^)(?=[A-Z])", "-", name).lower()


def colors():
    xaml = (STYLES / "MaterialColors.xaml").read_text(encoding="utf-8-sig")
    found = re.findall(r'<Color x:Key="([A-Za-z]+)">\s*(#[0-9A-Fa-f]{6})\s*</Color>', xaml)
    return {kebab(k): v.lower() for k, v in found if any(k.startswith((r, "On" + r)) for r in ROLES)}


def typography():
    xaml = (STYLES / "MaterialStyles.xaml").read_text(encoding="utf-8-sig")
    result = {}
    for name, body in re.findall(r'<Style[^>]*Class="([A-Z][a-z]+\.[A-Z][a-z]+)"[^>]*>(.*?)</Style>', xaml, re.S):
        setters = dict(re.findall(r'Property="(\w+)"\s+Value="([^"]+)"', body))
        if "FontSize" in setters:
            result[name.replace(".", "-").lower()] = (setters["FontSize"], WEIGHTS.get(setters.get("FontFamily"), 400))
    return result


def render():
    lines = ["---", "version: alpha", "name: MyVocaList",
             "description: Dark Material 3 design system of a karaoke queue app. Generated from the XAML styles.", "colors:"]
    lines += [f'  {name}: "{value}"' for name, value in colors().items()]
    lines.append("typography:")
    for name, (size, weight) in typography().items():
        lines += [f"  {name}:", "    fontFamily: Roboto", f"    fontSize: {size}px", f"    fontWeight: {weight}"]
    lines += ["rounded:", "  sm: 4px", "  md: 12px", "  lg: 16px", "  full: 999px",
              "spacing:", "  xs: 4px", "  sm: 8px", "  md: 16px", "  lg: 24px",
              "omitted:", "  - motion", "  - components", "---"]
    return "\n".join(lines) + "\n" + PROSE


if __name__ == "__main__":
    text = render()
    if "--check" in sys.argv:
        current = TARGET.read_text(encoding="utf-8") if TARGET.exists() else ""
        if current != text:
            sys.exit("DESIGN.md is out of date. Run: python .claude/scripts/design_md.py")
    else:
        TARGET.write_text(text, encoding="utf-8", newline="\n")

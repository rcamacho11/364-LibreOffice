#!/usr/bin/env python3
"""Builds the small icon fonts in app/Assets/Fonts from Fluent UI System Icons (Microsoft, MIT).

The full fonts are about 3 MB each and hold over 10,000 icons; the app uses a few dozen, so we
keep only those. Run this after adding a name to REGULAR or FILLED, then copy the printed lines
into app/Core/Icons.cs.

    python3 app/tools/subset-icons.py            (needs fonttools: pip install fonttools)

Each name maps to the Segoe Fluent Icons glyph the WPF app (app/364LibreOffice.cs) uses.
"""
import json
import os
import subprocess
import sys
import tempfile
import urllib.request

COMMIT = "e4d15eae757a9b04c9b22186c0b1806f7a7134cc"  # microsoft/fluentui-system-icons, pinned
BASE = f"https://raw.githubusercontent.com/microsoft/fluentui-system-icons/{COMMIT}/fonts/"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Fonts")

# C# name -> Fluent icon name (24 px regular). Comment: the Segoe glyph it replaces.
REGULAR = {
    "Home": "home",                       # E80F
    "Add": "add",                         # E710
    "Folder": "folder",                   # E8B7
    "Document": "document",               # E8A5 (Writer)
    "Table": "table",                     # E80A (Calc)
    "Slideshow": "desktop",               # E7F4 (Impress; a monitor, like Segoe's)
    "Edit": "edit",                       # E70F (Draw)
    "OpenFile": "document_arrow_up",      # E8E5
    "Settings": "settings",               # E713
    "Search": "search",                   # E721
    "Pin": "pin",                         # E718
    "More": "more_horizontal",            # E712
    "Pdf": "document_pdf",                # EA90
    "Theme": "dark_theme",                # E790
    "Language": "local_language",         # E775
    "Save": "save",                       # E74E
    "Sync": "arrow_sync",                 # E895
    "Keyboard": "keyboard",               # E765
    "Delete": "delete",                   # E74D
    "Share": "share",                     # E72D
    "Rename": "rename",                   # E8AC
    "Copy": "copy",                       # E8C8
    "DocumentCopy": "document_copy",      # E8C8 (Make a copy)
    "FolderOpen": "folder_open",          # E838
    "Info": "info",                       # E946
    "Warning": "warning",                 # E7BA
    "Dismiss": "dismiss",                 # E711
    "Puzzle": "puzzle_piece",             # ECAA (Add-ons)
    "Window": "window",                   # E737 (Classic start screen)
    "Checkmark": "checkmark",             # E73E
}
FILLED = {
    "Pinned": "pin",                      # E840
}


def fetch(name, dest):
    urllib.request.urlretrieve(BASE + name, dest)


def subset(style, names):
    tmp = tempfile.mkdtemp()
    ttf, js = os.path.join(tmp, f"{style}.ttf"), os.path.join(tmp, f"{style}.json")
    fetch(f"FluentSystemIcons-{style}.ttf", ttf)
    fetch(f"FluentSystemIcons-{style}.json", js)
    table = json.load(open(js))
    codes = {}
    for cs, fl in names.items():
        key = f"ic_fluent_{fl}_24_{style.lower()}"
        if key not in table:
            sys.exit(f"{key} is not in the {style} font")
        codes[cs] = table[key]
    out = os.path.join(OUT, f"FluentIcons-{style}.ttf")
    subprocess.run([sys.executable, "-m", "fontTools.subset", ttf,
                    "--unicodes=" + ",".join(f"U+{c:X}" for c in codes.values()),
                    "--layout-features=", "--no-hinting", "--desubroutinize",
                    f"--output-file={out}"], check=True)
    # Give the subset a family name of its own so it never clashes with an installed copy.
    # One word: Avalonia drops style words such as "Regular" from family names, which made
    # "... Regular" and "... Filled" the same family.
    from fontTools.ttLib import TTFont
    family = "LOHomeIcons" if style == "Regular" else f"LOHomeIcons{style}"
    f = TTFont(out)
    for rec in f["name"].names:
        if rec.nameID in (1, 4, 6, 16):
            rec.string = family
    f.save(out)
    return codes


def cs_literal(code):
    return f'"\\U{code:08X}"' if code > 0xFFFF else f'"\\u{code:04X}"'


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for style, names in (("Regular", REGULAR), ("Filled", FILLED)):
        for cs, code in subset(style, names).items():
            print(f"    public const string {cs} = {cs_literal(code)};")

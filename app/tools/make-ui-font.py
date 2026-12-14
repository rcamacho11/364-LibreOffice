#!/usr/bin/env python3
"""Builds the UI font in app/Assets/Fonts (LOHomeSans-*.ttf) from Selawik 1.01 (Microsoft, OFL 1.1).

Selawik is Microsoft's open-source stand-in for Segoe UI, with the same letter widths. Two changes:
  * Line spacing: Selawik's hhea/typo metrics give 1.2x the font size, but Segoe UI (and the WPF app)
    uses 1.33x (its Windows metrics). We copy the Windows metrics into hhea and typo, so every line
    of text is as tall as on Windows and sits on the same baseline.
  * Name: "Selawik" is a Reserved Font Name, so the OFL requires a modified copy to be renamed.

    python3 app/tools/make-ui-font.py            (needs fonttools: pip install fonttools)
"""
import io
import os
import urllib.request
import zipfile

from fontTools.ttLib import TTFont

URL = "https://github.com/microsoft/Selawik/releases/download/1.01/Selawik_Release.zip"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Fonts")
FAMILY = "LOHomeSans"  # one word: Avalonia drops style words from family names
FILES = {"selawk.ttf": "Regular", "selawksb.ttf": "Semibold", "selawkb.ttf": "Bold"}

if __name__ == "__main__":
    z = zipfile.ZipFile(io.BytesIO(urllib.request.urlopen(URL).read()))
    for src, style in FILES.items():
        f = TTFont(io.BytesIO(z.read(src)))
        os2, hhea = f["OS/2"], f["hhea"]
        hhea.ascent, hhea.descent, hhea.lineGap = os2.usWinAscent, -os2.usWinDescent, 0
        os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap = os2.usWinAscent, -os2.usWinDescent, 0
        os2.fsSelection |= 1 << 7  # USE_TYPO_METRICS
        name = f["name"]
        for rec in list(name.names):
            s = rec.toUnicode()
            if rec.nameID == 7:  # trademark notice for the Selawik name
                name.removeNames(nameID=7)
            elif "Selawik" in s:
                rec.string = s.replace("Selawik", FAMILY)
        f.save(os.path.join(OUT, f"{FAMILY}-{style}.ttf"))
        print(f"{FAMILY}-{style}.ttf")

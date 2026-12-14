# Opens Writer, Calc, Impress and Draw in a visible, private LibreOffice on the given profile,
# fills each with a little sample content, and reports whether the Tabbed ribbon is showing
# (menu bar and classic toolbars hidden). Between apps it writes <outdir>/ready-<app> and waits for
# <outdir>/done-<app>, so run-tests.ps1 can screenshot just that window.
# Usage: python.exe visual_check.py <soffice.exe> <profile file URL> <outdir>
import os
import subprocess
import sys
import time
import uuid

import uno
from com.sun.star.beans import PropertyValue

SOFFICE, PROFILE, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
PIPE = "lo364_visual_" + uuid.uuid4().hex[:8]
failed = 0


def pv(n, v):
    p = PropertyValue(); p.Name = n; p.Value = v; return p


proc = subprocess.Popen([SOFFICE, "--norestore", "--nologo", "--nodefault",
                         "-env:UserInstallation=" + PROFILE, "--accept=pipe,name=%s;urp;" % PIPE])
local = uno.getComponentContext()
resolver = local.ServiceManager.createInstanceWithContext("com.sun.star.bridge.UnoUrlResolver", local)
ctx = None
for _ in range(120):
    try:
        ctx = resolver.resolve("uno:pipe,name=%s;urp;StarOffice.ComponentContext" % PIPE); break
    except Exception:
        time.sleep(1)
if ctx is None:
    proc.kill(); sys.exit("FAIL  could not start LibreOffice")
desktop = ctx.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", ctx)


def fill(kind, doc):
    if kind == "swriter":
        t = doc.Text; c = t.createTextCursor()
        c.ParaStyleName = "Heading 1"; t.insertString(c, "Quarterly update", False)
        t.insertControlCharacter(c, 0, False); c.ParaStyleName = "Standard"
        t.insertString(c, "This document uses Calibri 11 with Office line spacing and margins. "
                          "Ctrl+B, Ctrl+I and Ctrl+U work as in Word, files save as .docx by default, "
                          "and AutoSave keeps the file saved every minute.", False)
    elif kind == "scalc":
        s = doc.Sheets.getByIndex(0)
        rows = [("Month", "Sales", "Costs"), ("January", 1200, 800), ("February", 1450, 820), ("March", 1610, 870)]
        for r, row in enumerate(rows):
            for col, v in enumerate(row):
                cell = s.getCellByPosition(col, r)
                if isinstance(v, str): cell.String = v
                else: cell.Value = v
        s.getCellByPosition(0, 4).String = "Total"
        s.getCellByPosition(1, 4).Formula = "=SUM(B2:B4)"
        s.getCellByPosition(2, 4).Formula = "=SUM(C2:C4)"
    elif kind == "simpress":
        page = doc.DrawPages.getByIndex(0)
        for i in range(page.Count):
            sh = page.getByIndex(i)
            if sh.ShapeType.endswith("TitleTextShape"): sh.String = "Project kickoff"
            elif sh.ShapeType.endswith("SubtitleShape") or sh.ShapeType.endswith("OutlinerShape"): sh.String = "Goals, timeline and next steps"


try:
    for kind, app in (("swriter", "writer"), ("scalc", "calc"), ("simpress", "impress"), ("sdraw", "draw")):
        doc = desktop.loadComponentFromURL("private:factory/" + kind, "_blank", 0, ())
        frame = doc.CurrentController.Frame
        frame.ContainerWindow.setPosSize(40, 40, 1366, 820, 15)
        try: fill(kind, doc)
        except Exception as e: print("note: sample content for %s skipped (%s)" % (app, e))
        time.sleep(4)
        lm = frame.LayoutManager
        menubar = lm.isElementVisible("private:resource/menubar/menubar")
        # Every toolbar that is showing. With the ribbon, only the drawing tools of Draw and Impress belong there.
        allowed = {"private:resource/toolbar/toolbar"} if kind in ("sdraw", "simpress") else set()
        bars = sorted(e.ResourceURL for e in lm.getElements()
                      if e.ResourceURL.startswith("private:resource/toolbar/") and lm.isElementVisible(e.ResourceURL)
                      and e.ResourceURL not in allowed)
        ok = (not menubar) and not bars
        failed += 0 if ok else 1
        print("%s  %-8s Tabbed ribbon only (menu bar hidden: %s, classic toolbars showing: %s)"
              % ("PASS" if ok else "FAIL", app, not menubar, ", ".join(b.split("/")[-1] for b in bars) or "none"))
        # The font a new file starts with, like Office: Calibri 11 (Writer, Calc), Calibri in Impress and Draw.
        fam = doc.StyleFamilies
        if kind == "swriter": st, size = fam.getByName("ParagraphStyles").getByName("Standard"), 11.0
        elif kind == "scalc": st, size = fam.getByName("CellStyles").getByName("Default"), 11.0
        else:
            gs = fam.getByName("graphics"); size = None
            st = gs.getByName("standard") if gs.hasByName("standard") else gs.getByName("Default Drawing Style")
        ok = st.CharFontName == "Calibri" and (size is None or st.CharHeight == size)
        failed += 0 if ok else 1
        print("%s  %-8s new file font (%s %s pt)" % ("PASS" if ok else "FAIL", app, st.CharFontName, st.CharHeight))
        sys.stdout.flush()
        open(os.path.join(OUT, "ready-" + app), "w").close()
        for _ in range(300):
            if os.path.exists(os.path.join(OUT, "done-" + app)): break
            time.sleep(0.1)
        doc.setModified(False)
        doc.close(True)
        time.sleep(float(os.environ.get("VISUAL_PAUSE", "0")))   # seconds between apps; 0 = as fast as possible
finally:
    try: desktop.terminate()
    except Exception: pass
    try: proc.wait(60)
    except Exception: proc.kill()
sys.exit(1 if failed else 0)

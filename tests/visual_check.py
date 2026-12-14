# Opens Writer, Calc, Impress and Draw in a visible, private LibreOffice on the given profile,
# fills each with a little sample content, and reports whether the Tabbed ribbon is showing
# (menu bar and classic toolbars hidden). Between apps it writes <outdir>/ready-<app> and waits for
# <outdir>/done-<app>, so run-tests.ps1 can screenshot just that window.
# Usage: python.exe visual_check.py <soffice.exe> <profile file URL> <outdir>
# On macOS run-tests.sh runs it inside LibreOffice through run_in_office instead.
import os
import subprocess
import sys
import time
import uuid

import uno
from com.sun.star.beans import PropertyValue

failed = 0
OUT = ""


def pv(n, v):
    p = PropertyValue(); p.Name = n; p.Value = v; return p


def start(soffice, profile):
    """Starts a private, visible LibreOffice on the profile and connects to it."""
    pipe = "lo364_visual_" + uuid.uuid4().hex[:8]
    proc = subprocess.Popen([soffice, "--norestore", "--nologo", "--nodefault",
                             "-env:UserInstallation=" + profile, "--accept=pipe,name=%s;urp;" % pipe])
    local = uno.getComponentContext()
    resolver = local.ServiceManager.createInstanceWithContext("com.sun.star.bridge.UnoUrlResolver", local)
    for _ in range(120):
        try:
            return proc, resolver.resolve("uno:pipe,name=%s;urp;StarOffice.ComponentContext" % pipe)
        except Exception:
            time.sleep(1)
    proc.kill(); sys.exit("FAIL  could not start LibreOffice")


# Office's font. Computers without Calibri (macOS and Linux usually) show Carlito, its metric-compatible
# stand-in, which VCL.xcu lists right after it.
OFFICE_FONTS = ("Calibri",) if sys.platform == "win32" else ("Calibri", "Carlito")


IN_OFFICE = None   # the toolkit, when running inside LibreOffice as a macro


def pause(secs):
    """Waits. Inside LibreOffice the checks run on its main thread, so its events (such as the Office Files
    macro on OnNew) are processed while waiting; otherwise they would only run after the checks."""
    end = time.time() + secs
    while True:
        if IN_OFFICE is not None:
            IN_OFFICE.processEventsToIdle()
        if time.time() >= end:
            return
        time.sleep(0.05)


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


def run(ctx):
    global failed
    desktop = ctx.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", ctx)
    for kind, app in (("swriter", "writer"), ("scalc", "calc"), ("simpress", "impress"), ("sdraw", "draw")):
        doc = desktop.loadComponentFromURL("private:factory/" + kind, "_blank", 0, ())
        frame = doc.CurrentController.Frame
        frame.ContainerWindow.setPosSize(40, 40, 1366, 820, 15)
        try: fill(kind, doc)
        except Exception as e: print("note: sample content for %s skipped (%s)" % (app, e))
        pause(4)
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
        ok = st.CharFontName in OFFICE_FONTS and (size is None or st.CharHeight == size)
        failed += 0 if ok else 1
        print("%s  %-8s new file font (%s %s pt)" % ("PASS" if ok else "FAIL", app, st.CharFontName, st.CharHeight))
        sys.stdout.flush()
        open(os.path.join(OUT, "ready-" + app), "w").close()
        for _ in range(300):
            if os.path.exists(os.path.join(OUT, "done-" + app)): break
            pause(0.1)
        doc.setModified(False)
        doc.close(True)
        pause(float(os.environ.get("VISUAL_PAUSE", "0")))   # seconds between apps; 0 = as fast as possible


def run_in_office(*args):
    """Macro entry for macOS, where LibreOffice's Python only runs inside LibreOffice: run-tests.sh copies
    this file into the test profile and starts LibreOffice with it. LO364_OUT is the output folder;
    the report goes to <LO364_OUT>/log.txt."""
    global OUT, failed, IN_OFFICE
    import traceback
    OUT = os.environ["LO364_OUT"]
    ctx = XSCRIPTCONTEXT.getComponentContext()
    IN_OFFICE = ctx.ServiceManager.createInstanceWithContext("com.sun.star.awt.Toolkit", ctx)
    log = os.path.join(OUT, "log.txt")
    saved = sys.stdout
    with open(log + ".part", "w", encoding="utf-8") as f:
        sys.stdout = f
        try:
            run(ctx)
        except Exception:
            failed += 1; print("FAIL  visual check stopped: " + traceback.format_exc().replace("\n", " | "))
        finally:
            sys.stdout = saved
    os.replace(log + ".part", log)
    try: XSCRIPTCONTEXT.getDesktop().terminate()
    except Exception: pass


g_exportedScripts = (run_in_office,)

if __name__ == "__main__":
    OUT = sys.argv[3]
    proc, ctx = start(sys.argv[1], sys.argv[2])
    try:
        run(ctx)
    finally:
        try: ctx.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", ctx).terminate()
        except Exception: pass
        try: proc.wait(60)
        except Exception: proc.kill()
    sys.exit(1 if failed else 0)

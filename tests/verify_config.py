# Checks that an installed 364 LibreOffice profile really behaves as intended.
# Run with LibreOffice's own Python:  python.exe verify_config.py <soffice.exe> <profile file URL>
# (Linux: python3 with python3-uno). On macOS run-tests.sh runs it inside LibreOffice through run_in_office.
# Starts a private, hidden LibreOffice on that profile, so it never touches a LibreOffice you have open.
# Prints one PASS/FAIL line per check and exits 1 if anything failed.
import os
import subprocess
import sys
import time
import uuid

import uno
from com.sun.star.awt import Key, KeyEvent
from com.sun.star.awt.KeyModifier import MOD1, MOD2, SHIFT
from com.sun.star.beans import PropertyValue

results = []


def pv(n, v):
    p = PropertyValue(); p.Name = n; p.Value = v; return p


def check(name, actual, expected):
    ok = actual == expected
    results.append(ok)
    print("%s  %-52s %s" % ("PASS" if ok else "FAIL", name, actual if ok else "got %r, expected %r" % (actual, expected)))


# Office's font. Computers without Calibri (macOS and Linux usually) show Carlito, its metric-compatible
# stand-in, which VCL.xcu lists right after it.
OFFICE_FONTS = ("Calibri",) if sys.platform == "win32" else ("Calibri", "Carlito")


def start(soffice, profile):
    """Starts a private, hidden LibreOffice on the profile and connects to it."""
    pipe = "lo364_verify_" + uuid.uuid4().hex[:8]
    proc = subprocess.Popen([soffice, "--headless", "--invisible", "--norestore", "--nologo",
                             "-env:UserInstallation=" + profile, "--accept=pipe,name=%s;urp;" % pipe])
    local = uno.getComponentContext()
    resolver = local.ServiceManager.createInstanceWithContext("com.sun.star.bridge.UnoUrlResolver", local)
    for _ in range(120):
        try:
            return proc, resolver.resolve("uno:pipe,name=%s;urp;StarOffice.ComponentContext" % pipe)
        except Exception:
            time.sleep(1)
    proc.kill(); sys.exit("FAIL  could not start LibreOffice")


def run(ctx):
    smgr = ctx.ServiceManager
    desktop = smgr.createInstanceWithContext("com.sun.star.frame.Desktop", ctx)

    # --- the extension is installed --------------------------------------------------------
    em = ctx.getValueByName("/singletons/com.sun.star.deployment.ExtensionManager")
    ids = [e.getIdentifier().Value for e in em.getDeployedExtensions("user", None, None)]
    check("extension installed", "local.msoffice.look.and.keys" in ids, True)

    cp = smgr.createInstanceWithContext("com.sun.star.configuration.ConfigurationProvider", ctx)

    def cfg(path, prop, locale=None):
        args = [pv("nodepath", path)]
        if locale: args.append(pv("Locale", locale))
        return cp.createInstanceWithArguments("com.sun.star.configuration.ConfigurationAccess", tuple(args)).getPropertyValue(prop)

    # --- look and feel ---------------------------------------------------------------------
    for app in ("Writer", "Calc", "Impress", "Draw"):
        check("Tabbed ribbon: " + app, cfg("/org.openoffice.Office.UI.ToolbarMode/Applications/" + app, "Active"), "notebookbar.ui")
    check("icon theme Colibre (Office-style)", cfg("/org.openoffice.Office.Common/Misc", "SymbolStyle"), "colibre")
    check("tip of the day off", cfg("/org.openoffice.Office.Common/Misc", "ShowTipOfTheDay"), False)
    check("no 'keep current format' warning", cfg("/org.openoffice.Office.Common/Save/Document", "WarnAlienFormat"), False)
    check("Writer ruler hidden", cfg("/org.openoffice.Office.Writer/Layout/Window", "HorizontalRuler"), False)
    check("Writer text boundaries hidden", cfg("/org.openoffice.Office.Writer/Content/Display", "TextBoundaries"), False)
    check("Impress ruler hidden", cfg("/org.openoffice.Office.Impress/Layout/Display", "Ruler"), False)
    check("Impress template picker off", cfg("/org.openoffice.Office.Impress/Misc/NewDoc", "AutoPilot"), False)
    check("Calc Excel formula syntax", cfg("/org.openoffice.Office.Calc/Formula/Syntax", "Grammar"), 1)
    # Every filter that would stop on an options dialog when a file is opened (Text Import for .csv, character set
    # for .txt and .dbf, ...) has it turned off. Found from LibreOffice itself, so a new one in a later version fails here.
    filters = cp.createInstanceWithArguments("com.sun.star.configuration.ConfigurationAccess",
                                             (pv("nodepath", "/org.openoffice.TypeDetection.Filter/Filters"),))
    dialogs = cp.createInstanceWithArguments("com.sun.star.configuration.ConfigurationAccess",
                                             (pv("nodepath", "/org.openoffice.Office.UI/FilePicker/ShowFilterDialog"),))
    shown = []
    for f in filters.getElementNames():  # looked up by name: some names have a "/", which a path cannot hold
        node = filters.getByName(f)
        if node.getPropertyValue("UIComponent") and "IMPORT" in node.getPropertyValue("Flags"):
            if not dialogs.hasByName(f) or dialogs.getByName(f).getPropertyValue("show"): shown.append(f)
    check("no options dialog when opening any file type", shown, [])

    # --- saving -----------------------------------------------------------------------------
    F = "/org.openoffice.Setup/Office/Factories/"
    check("Writer saves .docx", cfg(F + "com.sun.star.text.TextDocument", "ooSetupFactoryDefaultFilter"), "MS Word 2007 XML")
    check("Calc saves .xlsx", cfg(F + "com.sun.star.sheet.SpreadsheetDocument", "ooSetupFactoryDefaultFilter"), "Calc MS Excel 2007 XML")
    check("Impress saves .pptx", cfg(F + "com.sun.star.presentation.PresentationDocument", "ooSetupFactoryDefaultFilter"), "Impress MS PowerPoint 2007 XML")
    check("AutoSave on", cfg("/org.openoffice.Office.Recovery/AutoSave", "Enabled"), True)
    check("AutoSave saves the document itself", cfg("/org.openoffice.Office.Recovery/AutoSave", "UserAutoSaveEnabled"), True)
    check("AutoSave every minute", cfg("/org.openoffice.Office.Recovery/AutoSave", "TimeIntervall"), 1)
    # Windows: the scheduled task updates LibreOffice. macOS and Linux have no updater, so LibreOffice's own check stays on.
    if sys.platform == "win32":
        check("built-in update check off (scheduled task does it)", cfg("/org.openoffice.Office.Jobs/Jobs/UpdateCheck/Arguments", "AutoCheckEnabled"), False)
    else:
        # Linux distribution builds leave the update check out entirely; the package manager updates them.
        try: auto = cfg("/org.openoffice.Office.Jobs/Jobs/UpdateCheck/Arguments", "AutoCheckEnabled")
        except Exception: auto = "not in this build"
        check("built-in update check not turned off", auto in (True, "not in this build"), True)

    # Asked for in English explicitly: the names shown follow LibreOffice's language.
    def ui(name): return cfg("/org.openoffice.TypeDetection.Filter/Filters/" + name, "UIName", "en-US")
    check("Save-as type name: Word", ui("MS Word 2007 XML"), "Word Document (.docx)")
    check("Save-as type name: Excel", ui("Calc MS Excel 2007 XML"), "Excel Workbook (.xlsx)")
    check("Save-as type name: PowerPoint", ui("Impress MS PowerPoint 2007 XML"), "PowerPoint Presentation (.pptx)")
    check("Save-as type name in Spanish", cfg("/org.openoffice.TypeDetection.Filter/Filters/MS Word 2007 XML", "UIName", "es"), "Documento de Word (.docx)")

    # --- keyboard shortcuts -------------------------------------------------------------------
    sup = smgr.createInstanceWithContext("com.sun.star.ui.ModuleUIConfigurationManagerSupplier", ctx)
    def key(module, code, mods):
        k = KeyEvent(); k.KeyCode = code; k.Modifiers = mods
        try: return sup.getUIConfigurationManager(module).getShortCutManager().getCommandByKeyEvent(k)
        except Exception as e: return "none (%s)" % type(e).__name__
    W, C, I = "com.sun.star.text.TextDocument", "com.sun.star.sheet.SpreadsheetDocument", "com.sun.star.presentation.PresentationDocument"
    check("Writer Ctrl+D = Font dialog", key(W, Key.D, MOD1), ".uno:FontDialog")
    check("Writer Ctrl+Shift+> = bigger font", key(W, Key.POINT, MOD1 | SHIFT), ".uno:Grow")
    check("Writer Ctrl+M = indent", key(W, Key.M, MOD1), ".uno:IncrementIndent")
    check("Writer F12 = Save As", key(W, Key.F12, 0), ".uno:SaveAs")
    check("Calc Ctrl+R = fill right", key(C, Key.R, MOD1), ".uno:FillRight")
    check("Calc Alt+= = AutoSum", key(C, Key.EQUAL, MOD2), ".uno:AutoSum")
    check("Calc Shift+F11 = new sheet", key(C, Key.F11, SHIFT), ".uno:Insert")
    check("Impress Ctrl+D = duplicate slide", key(I, Key.D, MOD1), ".uno:DuplicatePage")
    check("Impress Ctrl+G = group", key(I, Key.G, MOD1), ".uno:FormatGroup")
    g = smgr.createInstanceWithContext("com.sun.star.ui.GlobalAcceleratorConfiguration", ctx)
    k = KeyEvent(); k.KeyCode = Key.Q; k.Modifiers = MOD2
    check("Alt+Q = search commands (Tell me)", g.getCommandByKeyEvent(k), ".uno:CommandPopup")

    # --- Office Files folder macro -------------------------------------------------------------
    ev = smgr.createInstanceWithContext("com.sun.star.frame.GlobalEventBroadcaster", ctx).getEvents()
    for name in ("OnNew", "OnLoad"):
        d = {p.Name: p.Value for p in ev.getByName(name)}
        check("event %s runs the Office Files macro" % name, "OfficeFolders.py$set_folder" in str(d.get("Script", "")), True)
    d = {p.Name: p.Value for p in ev.getByName("OnFocus")}
    check("no macro on OnFocus (crashes with the ribbon)", "OfficeFolders" in str(d.get("Script", "")), False)
    sub = smgr.createInstanceWithContext("com.sun.star.util.PathSubstitution", ctx)
    user_dir = uno.fileUrlToSystemPath(sub.substituteVariables("$(user)", True))
    check("macro file in the profile", os.path.isfile(os.path.join(user_dir, "Scripts", "python", "OfficeFolders.py")), True)

    # --- new documents use the Office-style templates -------------------------------------------
    for svc, ext in ((W, "Word.ott"), (I, "PowerPoint.otp")):
        raw = cfg(F + svc, "ooSetupFactoryTemplateFile")
        path = uno.fileUrlToSystemPath(sub.substituteVariables(raw, True))
        check("template file exists: " + ext, os.path.isfile(path), True)

    def new(kind):
        return desktop.loadComponentFromURL("private:factory/" + kind, "_blank", 0, (pv("Hidden", True),))
    doc = new("swriter")
    st = doc.StyleFamilies.getByName("ParagraphStyles").getByName("Standard")
    check("new Word document font", st.CharFontName, "Calibri")
    check("new Word document size", st.CharHeight, 11.0)
    check("new Word document 8 pt after paragraphs", st.ParaBottomMargin, 282)
    doc.close(True)
    doc = new("scalc")
    st = doc.StyleFamilies.getByName("CellStyles").getByName("Default")
    check("new Excel workbook font", st.CharFontName in OFFICE_FONTS, True)
    # The 11 pt comes from the OnNew macro, which LibreOffice does not run for hidden documents:
    # visual_check.py checks it on screen.
    check("new Excel workbook not marked as changed", doc.isModified(), False)
    check("new Excel workbook first sheet named like Excel", doc.Sheets.getByIndex(0).Name in ("Sheet1", "Hoja1"), True)
    check("Calc has no default template (crashes with the ribbon)", bool(cfg(F + C, "ooSetupFactoryTemplateFile")), False)
    doc.close(True)
    doc = new("sdraw")
    gs = doc.StyleFamilies.getByName("graphics")
    st = gs.getByName("standard") if gs.hasByName("standard") else gs.getByName("Default Drawing Style")
    check("new drawing font", st.CharFontName in OFFICE_FONTS, True)
    doc.close(True)


def summary():
    failed = results.count(False)
    print("\n%d checks, %d failed" % (len(results), failed))
    return failed


def run_in_office(*args):
    """Macro entry for macOS, where LibreOffice's Python only runs inside LibreOffice: run-tests.sh copies
    this file into the test profile and starts LibreOffice with it. Results go to the file in LO364_RESULT.
    Runs on LibreOffice's main thread: pyuno cannot build UNO structs (KeyEvent) on a thread of its own."""
    import traceback
    out = os.environ["LO364_RESULT"]
    saved = sys.stdout
    with open(out + ".part", "w", encoding="utf-8") as f:
        sys.stdout = f
        try:
            run(XSCRIPTCONTEXT.getComponentContext())
            summary()
        except Exception:
            results.append(False); print("FAIL  checks stopped: " + traceback.format_exc().replace("\n", " | "))
        finally:
            sys.stdout = saved
    os.replace(out + ".part", out)
    try: XSCRIPTCONTEXT.getDesktop().terminate()
    except Exception: pass


g_exportedScripts = (run_in_office,)

if __name__ == "__main__":
    proc, ctx = start(sys.argv[1], sys.argv[2])
    try:
        run(ctx)
    finally:
        try: ctx.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", ctx).terminate()
        except Exception: pass
        try: proc.wait(60)
        except Exception: proc.kill()
    sys.exit(1 if summary() else 0)

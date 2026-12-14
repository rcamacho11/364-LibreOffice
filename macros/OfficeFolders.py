# Office Files linking: points LibreOffice's default Save/Open folder at the
# matching folder in Documents\Office Files whenever a document is created
# or opened.  Bound to OnNew / OnLoad by the
# 364 LibreOffice extension.
# It also gives new spreadsheets Excel's Calibri 11. Calc has no template for
# that because a default Calc template crashed LibreOffice together with the ribbon.
import os
import sys
import uno

def _documents():
    """The real Documents folder, even when Windows has moved it (for example to OneDrive)
    or Linux names it in another language (XDG_DOCUMENTS_DIR)."""
    home = os.path.expanduser("~")
    if sys.platform == "win32":
        try:
            import ctypes
            buf = ctypes.create_unicode_buffer(1024)
            if ctypes.windll.shell32.SHGetFolderPathW(None, 5, None, 0, buf) == 0 and buf.value:  # CSIDL_PERSONAL
                return buf.value
        except Exception:
            pass
    elif sys.platform != "darwin":
        try:
            conf = os.environ.get("XDG_CONFIG_HOME") or os.path.join(home, ".config")
            with open(os.path.join(conf, "user-dirs.dirs"), encoding="utf-8") as f:
                for line in f:
                    if line.startswith("XDG_DOCUMENTS_DIR="):
                        d = os.path.expandvars(line.split("=", 1)[1].strip().strip('"'))
                        if d and os.path.normpath(d) != os.path.normpath(home):
                            return d
        except Exception:
            pass
    return os.path.join(home, "Documents")


BASE = os.path.join(_documents(), "Office Files")
FOLDERS = (
    ("com.sun.star.presentation.PresentationDocument", "Presentations"),
    ("com.sun.star.text.TextDocument", "Documents"),
    ("com.sun.star.sheet.SpreadsheetDocument", "Workbooks"),
    ("com.sun.star.drawing.DrawingDocument", "Drawings"),
)


def _app_dir():
    """Where 364 LibreOffice keeps its own files: the same folder the installer uses."""
    if sys.platform == "win32":
        return os.path.join(os.environ.get("LOCALAPPDATA", BASE), "364 LibreOffice")
    if sys.platform == "darwin":
        return os.path.join(os.path.expanduser("~/Library/Application Support"), "364 LibreOffice")
    return os.path.join(os.environ.get("XDG_DATA_HOME") or os.path.expanduser("~/.local/share"), "364 LibreOffice")


LOG = os.path.join(_app_dir(), "officefolders.log")


def _log(msg):
    try:
        os.makedirs(os.path.dirname(LOG), exist_ok=True)
        with open(LOG, "a", encoding="utf-8") as f:
            f.write(msg + "\n")
    except Exception:
        pass


def set_folder(*args):
    try:
        _set_folder(*args)
    except Exception:
        import traceback
        _log(traceback.format_exc())


def _set_folder(*args):
    doc = None
    event = ""
    if args:
        a = args[0]
        if hasattr(a, "supportsService"):
            doc = a
        elif hasattr(a, "Source") and hasattr(a.Source, "supportsService"):
            doc = a.Source
            event = getattr(a, "EventName", "")
    if doc is None:
        doc = XSCRIPTCONTEXT.getDocument()
    if doc is None or not hasattr(doc, "supportsService"):
        return
    if event == "OnNew" and not doc.URL and doc.supportsService("com.sun.star.sheet.SpreadsheetDocument"):
        _excel_font(doc)
    for service, name in FOLDERS:
        if doc.supportsService(service):
            path = os.path.join(BASE, name)
            os.makedirs(path, exist_ok=True)
            ctx = XSCRIPTCONTEXT.getComponentContext()
            ps = ctx.ServiceManager.createInstanceWithContext("com.sun.star.util.PathSettings", ctx)
            url = uno.systemPathToFileUrl(path)
            if ps.Work != url:
                ps.Work = url
            return


def _excel_font(doc):
    """Calibri 11, like Excel, unless the new spreadsheet came from a template with its own font size."""
    style = doc.StyleFamilies.getByName("CellStyles").getByName("Default")
    if abs(style.CharHeight - 10.0) > 0.01:
        return
    style.CharFontName = "Calibri"
    style.CharHeight = 11.0
    doc.setModified(False)  # a new, untouched spreadsheet should close without "Save changes?"


def quit_if_last(*args):
    """macOS keeps LibreOffice running in the Dock after its last window closes, and clicking it
    there shows LibreOffice's own Start Center. 364 LibreOffice is the start screen, so quit instead.
    Bound to OnUnload. The check runs on LibreOffice's main thread."""
    if sys.platform != "darwin":
        return  # Windows and Linux already quit when the last window closes
    try:
        import unohelper
        from com.sun.star.awt import XCallback

        class _Check(unohelper.Base, XCallback):
            def notify(self, data):
                try:
                    _quit_if_no_documents()
                except Exception:
                    import traceback
                    _log(traceback.format_exc())

        # Wait a second: LibreOffice refuses to quit while the file is still closing, and a file
        # opened right after (from 364 LibreOffice) keeps it running.
        import threading
        ctx = XSCRIPTCONTEXT.getComponentContext()
        cb = ctx.ServiceManager.createInstanceWithContext("com.sun.star.awt.AsyncCallback", ctx)
        threading.Timer(1.0, lambda: cb.addCallback(_Check(), None)).start()
    except Exception:
        import traceback
        _log(traceback.format_exc())


def _quit_if_no_documents():
    desktop = XSCRIPTCONTEXT.getDesktop()
    frames = desktop.getFrames()
    for i in range(frames.getCount()):
        ctrl = frames.getByIndex(i).getController()
        model = ctrl.getModel() if ctrl else None
        if model is not None and hasattr(model, "supportsService") and model.supportsService("com.sun.star.document.OfficeDocument"):
            return  # a file is still open
    # On macOS the Quickstarter (LibreOffice's Dock icon) vetoes quitting; Quit from the menu
    # turns that off first, and so does this.
    ctx = XSCRIPTCONTEXT.getComponentContext()
    try:
        ctx.ServiceManager.createInstanceWithContext("com.sun.star.office.Quickstart", ctx).setFastPropertyValue(0, False)
    except Exception:
        pass
    desktop.terminate()


g_exportedScripts = (set_folder, quit_if_last)


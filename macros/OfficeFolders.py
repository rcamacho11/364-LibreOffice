# Office Files linking: points LibreOffice's default Save/Open folder at the
# matching folder in Documents\Office Files whenever a document is created
# or opened.  Bound to OnNew / OnLoad by the
# 364 LibreOffice extension.
# It also gives new spreadsheets Excel's Calibri 11. Calc has no template for
# that because a default Calc template crashed LibreOffice together with the ribbon.
import os
import uno

def _documents():
    """The real Documents folder, even when Windows has moved it (for example to OneDrive)."""
    try:
        import ctypes
        buf = ctypes.create_unicode_buffer(1024)
        if ctypes.windll.shell32.SHGetFolderPathW(None, 5, None, 0, buf) == 0 and buf.value:  # CSIDL_PERSONAL
            return buf.value
    except Exception:
        pass
    return os.path.join(os.path.expanduser("~"), "Documents")


BASE = os.path.join(_documents(), "Office Files")
FOLDERS = (
    ("com.sun.star.presentation.PresentationDocument", "Presentations"),
    ("com.sun.star.text.TextDocument", "Documents"),
    ("com.sun.star.sheet.SpreadsheetDocument", "Workbooks"),
    ("com.sun.star.drawing.DrawingDocument", "Drawings"),
)


LOG = os.path.join(os.environ.get("LOCALAPPDATA", BASE), "364 LibreOffice", "officefolders.log")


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


g_exportedScripts = (set_folder,)


# Builds MS-Office-like default templates (Writer .ott, Impress .otp). Calc uses extension/VCL.xcu instead.
# Run with LibreOffice's bundled python. Arg1 = output folder.
import sys, os, time, subprocess, uno
from com.sun.star.beans import PropertyValue

OUT = sys.argv[1]
SOFFICE = r"C:\Program Files\LibreOffice\program\soffice.exe"
PROFILE = uno.systemPathToFileUrl(os.path.join(OUT, "_tmpprofile"))
PIPE = "lo364_build"

def pv(n, v):
    p = PropertyValue(); p.Name = n; p.Value = v; return p

proc = subprocess.Popen([SOFFICE, "--headless", "--invisible", "--norestore", "--nologo",
                         "-env:UserInstallation=" + PROFILE,
                         "--accept=pipe,name=%s;urp;" % PIPE])
local = uno.getComponentContext()
resolver = local.ServiceManager.createInstanceWithContext("com.sun.star.bridge.UnoUrlResolver", local)
ctx = None
for _ in range(120):
    try:
        ctx = resolver.resolve("uno:pipe,name=%s;urp;StarOffice.ComponentContext" % PIPE); break
    except Exception:
        time.sleep(1)
if ctx is None:
    proc.kill(); sys.exit("could not connect to soffice")
desktop = ctx.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", ctx)

def new(kind):
    return desktop.loadComponentFromURL("private:factory/" + kind, "_blank", 0, (pv("Hidden", True),))

def save(doc, name, flt):
    url = uno.systemPathToFileUrl(os.path.join(OUT, name))
    doc.storeToURL(url, (pv("FilterName", flt), pv("Overwrite", True)))
    doc.close(True)
    print("saved", name)

def setp(obj, **kw):
    for k, v in kw.items():
        try:
            obj.setPropertyValue(k, v)
        except Exception as e:
            print("  warn: could not set", k, e)

PT = 35.28  # 1pt in 1/100 mm
BLUE1 = 0x2F5496; BLUE3 = 0x1F3763

# ---------------- Writer: Word 2016-2021 "Normal.dotm" look ----------------
d = new("swriter")
fam = d.StyleFamilies
para = fam.getByName("ParagraphStyles")
pages = fam.getByName("PageStyles")
from com.sun.star.style import LineSpacing
ls = LineSpacing(); ls.Mode = 0; ls.Height = 108          # 1.08 proportional

std = para.getByName("Standard")
setp(std, CharFontName="Calibri", CharHeight=11.0,
     ParaTopMargin=0, ParaBottomMargin=int(8 * PT), ParaLineSpacing=ls)
for nm in ("Text body", "Body Text"):
    if para.hasByName(nm):
        setp(para.getByName(nm), ParaTopMargin=0, ParaBottomMargin=int(8 * PT), ParaLineSpacing=ls)
        break
heading = para.getByName("Heading")
setp(heading, CharFontName="Calibri Light", CharWeight=100.0, ParaTopMargin=int(12 * PT), ParaBottomMargin=0)
for lvl, size, color, top in ((1, 16, BLUE1, 12), (2, 13, BLUE1, 2), (3, 12, BLUE3, 2),
                              (4, 11, BLUE1, 2), (5, 11, BLUE1, 2), (6, 11, BLUE3, 2)):
    h = para.getByName("Heading %d" % lvl)
    setp(h, CharFontName="Calibri Light", CharHeight=float(size), CharColor=color,
         CharWeight=100.0, CharPosture=uno.Enum("com.sun.star.awt.FontSlant", "ITALIC" if lvl == 4 else "NONE"),
         ParaTopMargin=int(top * PT), ParaBottomMargin=0, ParaKeepTogether=True)
if para.hasByName("Title"):
    setp(para.getByName("Title"), CharFontName="Calibri Light", CharHeight=28.0, CharWeight=100.0,
         CharColor=0x000000, ParaAdjust=0, ParaTopMargin=0, ParaBottomMargin=0, CharKerning=-10)
if para.hasByName("Subtitle"):
    setp(para.getByName("Subtitle"), CharFontName="Calibri", CharHeight=11.0, CharColor=0x5A5A5A,
         ParaAdjust=0, ParaTopMargin=0, ParaBottomMargin=int(8 * PT), CharKerning=15)
pg = pages.getByName("Standard")
setp(pg, LeftMargin=2540, RightMargin=2540, TopMargin=2540, BottomMargin=2540)
save(d, "364 LibreOffice - Word.ott", "writer8_template")

# Calc has no template on purpose: see extension/VCL.xcu.

# ---------------- Impress: PowerPoint "Office Theme" fonts ----------------
d = new("simpress")
master = d.MasterPages.getByIndex(0)
mname = master.Name
sf = d.StyleFamilies
if sf.hasByName(mname):
    ps = sf.getByName(mname)
    def ps_set(name, **kw):
        if ps.hasByName(name): setp(ps.getByName(name), **kw)
    ps_set("title", CharFontName="Calibri Light", CharHeight=44.0)
    ps_set("subtitle", CharFontName="Calibri", CharHeight=24.0)
    sizes = {1: 28.0, 2: 24.0, 3: 20.0, 4: 18.0, 5: 18.0}
    for i in range(1, 10):
        ps_set("outline%d" % i, CharFontName="Calibri", CharHeight=sizes.get(i, 18.0))
    ps_set("notes", CharFontName="Calibri", CharHeight=12.0)
gs = sf.getByName("graphics")
for nm in ("standard", "Default Drawing Style"):
    if gs.hasByName(nm):
        setp(gs.getByName(nm), CharFontName="Calibri", CharHeight=18.0); break
save(d, "364 LibreOffice - PowerPoint.otp", "impress8_template")

try:
    desktop.terminate()
except Exception:
    pass
proc.wait(60)
print("done")

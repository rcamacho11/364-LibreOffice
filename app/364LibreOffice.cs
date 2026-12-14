// 364 LibreOffice 1.5 - a Microsoft-365-app-style start screen for LibreOffice.
// Follows LibreOffice's language (which follows Windows by default) and Windows light/dark mode.
// C# 5 (compiles with the csc.exe that ships in .NET Framework 4.x).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace LOHome
{
    class Doc
    {
        public string Path; public DateTime Modified, Opened; public bool Pinned;
        public string Name { get { return System.IO.Path.GetFileName(Path); } }
        public string Folder { get { return System.IO.Path.GetDirectoryName(Path); } }
        public string Ext { get { return System.IO.Path.GetExtension(Path).ToLowerInvariant(); } }
    }

    class App
    {
        [STAThread]
        static void Main()
        {
            var app = new Application();
            app.Run(new HomeWindow());
        }
    }

    // ---------------- translations ----------------
    static class Lang
    {
        public static string Code = "en";
        public static CultureInfo Culture = CultureInfo.CurrentCulture;
        public static string LoDir { get { return System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(HomeWindow.SofficePath)); } }

        static readonly Dictionary<string, string> Es = new Dictionary<string, string>
        {
            {"Delete this file?","¿Eliminar este archivo?"},{"\"{0}\" will be moved to the Recycle Bin. You can restore it from there later.","\"{0}\" se moverá a la Papelera de reciclaje. Puedes restaurarlo desde allí más tarde."},
            {"Replace the existing PDF?","¿Reemplazar el PDF existente?"},{"Replace","Reemplazar"},{"OK","Aceptar"},
            {"More options","Más opciones"},{"Share","Compartir"},{"Rename","Cambiar nombre"},{"Make a copy","Crear una copia"},
            {"Save a copy as PDF","Guardar una copia como PDF"},{"Delete","Eliminar"},{"Path copied.","Ruta copiada."},{"Properties","Propiedades"},
            {"Sharing isn't available for this file.","No se puede compartir este archivo."},
            {"This file is open in LibreOffice. Close it first, then try again.","Este archivo está abierto en LibreOffice. Ciérralo primero y vuelve a intentarlo."},
            {"New name:","Nombre nuevo:"},{"A file name can't be empty or contain any of these characters:","El nombre de archivo no puede estar vacío ni contener estos caracteres:"},
            {"There's already a file with that name in this folder.","Ya hay un archivo con ese nombre en esta carpeta."},
            {"Renamed to","Se cambió el nombre a"},{"Couldn't rename the file:","No se pudo cambiar el nombre del archivo:"},
            {" - Copy"," - copia"},{"Copy created:","Copia creada:"},{"Couldn't copy the file:","No se pudo copiar el archivo:"},
            {"Move \"{0}\" to the Recycle Bin?\n\nYou can restore it from the Recycle Bin later.","¿Mover \"{0}\" a la Papelera de reciclaje?\n\nPuedes restaurarlo desde la Papelera más tarde."},
            {"Moved to the Recycle Bin:","Se movió a la Papelera de reciclaje:"},{"Couldn't delete the file:","No se pudo eliminar el archivo:"},
            {"\"{0}\" already exists. Replace it?","\"{0}\" ya existe. ¿Quieres reemplazarlo?"},{"Saving a PDF copy...","Guardando una copia en PDF..."},
            {"PDF saved:","PDF guardado:"},{"Couldn't create the PDF.","No se pudo crear el PDF."},{"Cancel","Cancelar"},
            {"Home","Inicio"},{"Create","Crear"},{"My files","Mis archivos"},{"Open","Abrir"},{"Settings","Configuración"},
            {"Search your files  (Alt+Q)","Buscar en tus archivos  (Alt+Q)"},
            {"Good morning","Buenos días"},{"Good afternoon","Buenas tardes"},{"Good evening","Buenas noches"},
            {"Create new","Crear nuevo"},
            {"Document","Documento"},{"Blank document","En blanco"},
            {"Workbook","Libro"},{"Blank workbook","En blanco"},
            {"Presentation","Presentación"},{"Blank presentation","En blanco"},
            {"Drawing","Dibujo"},{"Blank drawing","En blanco"},{"Browse this PC","Explorar archivos"},
            {"Recent","Recientes"},{"Pinned","Anclados"},
            {"Name","Nombre"},{"Location","Ubicación"},{"Modified","Modificado"},
            {"No files match your search.","Ningún archivo coincide con tu búsqueda."},
            {"Pin files you use often: right-click a file, or click its pin.","Ancla los archivos que más usas: haz clic derecho en un archivo o en su chincheta."},
            {"Files you open in LibreOffice will show up here.","Los archivos que abras en LibreOffice aparecerán aquí."},
            {"Today, ","Hoy, "},{"Yesterday, ","Ayer, "},
            {"Unpin","Desanclar"},{"Pin","Anclar"},{"Pin to list","Anclar a la lista"},
            {"Open file location","Abrir ubicación del archivo"},{"Copy path","Copiar ruta"},
            {"Could not start LibreOffice:","No se pudo iniciar LibreOffice:"},
            {"This file has been moved or deleted:","Este archivo se movió o se eliminó:"},
            {"All documents","Todos los documentos"},{"Text documents","Documentos de texto"},{"Spreadsheets","Hojas de cálculo"},
            {"Presentations","Presentaciones"},{"Drawings","Dibujos"},{"All files","Todos los archivos"},
            {"Documents","Documentos"},{"Workbooks","Libros"},
            {"New document","Documento nuevo"},{"New workbook","Libro nuevo"},{"New presentation","Presentación nueva"},{"New drawing","Dibujo nuevo"},
            {"Nothing here yet. Click + to create your first one.","Todavía no hay nada aquí. Haz clic en + para crear el primero."},
            {"Appearance","Apariencia"},{"Choose how this home screen looks.","Elige cómo se ve esta pantalla de inicio."},
            {"Follow Windows","Igual que Windows"},{"Light","Claro"},{"Dark","Oscuro"},
            {"Language","Idioma"},
            {"This screen always uses the same language as LibreOffice.","Esta pantalla siempre usa el mismo idioma que LibreOffice."},
            {"Current language: ","Idioma actual: "},{" (follows Windows)"," (igual que Windows)"},{" (chosen in LibreOffice)"," (elegido en LibreOffice)"},
            {"Installed languages: ","Idiomas instalados: "},
            {"Windows language settings","Configuración de idioma de Windows"},{"Choose in LibreOffice","Elegir en LibreOffice"},
            {"To change it, change the Windows display language, or pick a language in LibreOffice settings under Language Settings › Languages.","Para cambiarlo, cambia el idioma de Windows o elige un idioma en la configuración de LibreOffice, en Configuración de idioma › Idiomas."},
            {"Change spelling, your name and everything else inside LibreOffice.","Cambia la ortografía, tu nombre y todo lo demás de LibreOffice."},
            {"Open LibreOffice settings","Abrir la configuración de LibreOffice"},{"Add-ons (extensions)","Complementos (extensiones)"},{"Classic start screen","Pantalla de inicio clásica"},
            {"AutoSave","Guardado automático"},
            {"AutoSave is on. Your open files are saved automatically {0}, in all LibreOffice apps.","El guardado automático está activado. Tus archivos abiertos se guardan automáticamente {0}, en todas las aplicaciones de LibreOffice."},{"every minute","cada minuto"},{"every {0} minutes","cada {0} minutos"},
            {"AutoSave is off. Turn it on in LibreOffice settings › Load/Save › General.","El guardado automático está desactivado. Actívalo en la configuración de LibreOffice › Cargar/Guardar › General."},
            {"A new file is saved automatically after you save it once and give it a name.","Un archivo nuevo se guarda automáticamente después de guardarlo una vez y ponerle nombre."},
            {"Where your files are saved","Dónde se guardan tus archivos"},
            {"New files are saved here automatically:  Documents » Office Files","Los archivos nuevos se guardan aquí automáticamente:  Documentos » Office Files"},
            {"Open Office Files","Abrir Office Files"},
            {"Updates","Actualizaciones"},{"LibreOffice version ","Versión de LibreOffice "},
            {"Automatic updates are on. Windows checks every day and shortly after you start the computer, and installs new versions by itself while LibreOffice is closed. You don't need to do anything.","Las actualizaciones automáticas están activadas. Windows busca actualizaciones todos los días y poco después de encender el equipo, e instala las nuevas versiones por sí solo mientras LibreOffice está cerrado. No necesitas hacer nada."},
            {"Last check: ","Última comprobación: "},{"not yet run.","todavía no se ha realizado."},
            {"Check for updates now","Buscar actualizaciones ahora"},
            {"LibreOffice is up to date.","LibreOffice está actualizado."},
            {"LibreOffice was updated successfully.","LibreOffice se actualizó correctamente."},
            {"LibreOffice is open, so the update check was skipped. It will try again later.","LibreOffice estaba abierto, así que se omitió la comprobación. Se volverá a intentar más tarde."},
            {"Please close all LibreOffice windows first, then click \"Check for updates now\" again.","Primero cierra todas las ventanas de LibreOffice y luego vuelve a hacer clic en \"Buscar actualizaciones ahora\"."},
            {"Checking for updates... (if an update is found, Windows may ask for permission - click Yes)","Buscando actualizaciones... (si hay una, Windows puede pedir permiso: haz clic en Sí)"},
            {"You have the latest version of LibreOffice.","Tienes la versión más reciente de LibreOffice."},
            {"The update could not be completed right now. It will be tried again automatically.","No se pudo completar la actualización en este momento. Se volverá a intentar automáticamente."},
            {"Could not check for updates right now. It will be tried again automatically.","No se pudieron buscar actualizaciones en este momento. Se volverá a intentar automáticamente."},
            {"Keyboard shortcuts (same as Microsoft Office)","Métodos abreviados de teclado (iguales a Microsoft Office)"},
            {"Search for any command","Buscar cualquier comando"},{"New / Open / Save","Nuevo / Abrir / Guardar"},{"Save As","Guardar como"},
            {"Font settings (Writer)  ·  Duplicate slide (Impress)","Fuente (Writer)  ·  Duplicar diapositiva (Impress)"},
            {"Bigger / smaller text","Texto más grande / más pequeño"},{"Heading 1, 2, 3 (Writer)","Título 1, 2, 3 (Writer)"},
            {"Clear formatting (Writer)","Borrar formato (Writer)"},{"Center text","Centrar texto"},{"Bold / Italic / Underline","Negrita / Cursiva / Subrayado"},{"Find","Buscar"},{"Add a comment","Agregar un comentario"},
            {"Track changes (Writer)","Control de cambios (Writer)"},{"AutoSum (Calc)","Autosuma (Calc)"},
            {"Fill right / down (Calc)","Rellenar a la derecha / hacia abajo (Calc)"},{"Make reference absolute (Calc)","Referencia absoluta (Calc)"},
            {"New slide (Impress)","Nueva diapositiva (Impress)"},{"Start slideshow / from current slide","Iniciar presentación / desde la diapositiva actual"},
        };

        public static string T(string en)
        {
            string s;
            if (Code == "es" && Es.TryGetValue(en, out s)) return s;
            return en;
        }

        static string LoUserSetting(string path, string prop)
        {
            try
            {
                string reg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"LibreOffice\4\user\registrymodifications.xcu");
                if (!File.Exists(reg)) return null;
                var m = Regex.Match(File.ReadAllText(reg), "oor:path=\"" + Regex.Escape(path) + "\"><prop oor:name=\"" + Regex.Escape(prop) + "\"[^>]*><value>([^<]*)</value>");
                return m.Success ? m.Groups[1].Value : null;
            }
            catch { return null; }
        }

        public static string LoUiLocale() { return LoUserSetting("/org.openoffice.Office.Linguistic/General", "UILocale") ?? ""; }

        public static bool AutoSaveOn(out int minutes)
        {
            minutes = 1; int m;
            var iv = LoUserSetting("/org.openoffice.Office.Recovery/AutoSave", "TimeIntervall");
            if (iv != null && int.TryParse(iv, out m)) minutes = m;
            var on = LoUserSetting("/org.openoffice.Office.Recovery/AutoSave", "UserAutoSaveEnabled");
            return on == null || on == "true";
        }

        public static string[] InstalledLangs()
        {
            try
            {
                return Directory.GetFiles(System.IO.Path.Combine(LoDir, @"share\registry"), "Langpack-*.xcd")
                    .Select(f => System.IO.Path.GetFileNameWithoutExtension(f).Substring(9)).ToArray();
            }
            catch { return new[] { "en-US" }; }
        }

        // Language LibreOffice is actually showing: its own setting, else Windows' display language,
        // as long as that language is installed in LibreOffice; otherwise English.
        public static string Detect(out bool followsWindows)
        {
            string ui = LoUiLocale();
            followsWindows = ui.Length == 0;
            string want = followsWindows ? CultureInfo.CurrentUICulture.Name : ui;
            string primary = want.Split('-')[0].ToLowerInvariant();
            bool installed = InstalledLangs().Any(l => l.Equals(want, StringComparison.OrdinalIgnoreCase) || l.Split('-')[0].Equals(primary, StringComparison.OrdinalIgnoreCase));
            return installed && primary == "es" ? "es" : "en";
        }

        public static void Init()
        {
            bool fw; Code = Detect(out fw);
            var forced = Environment.GetEnvironmentVariable("LOHOME_TEST_LANG");   // preview/testing only
            if (forced == "es" || forced == "en") Code = forced;
            Culture = CultureInfo.CurrentCulture;
            if (Code == "es" && !Culture.Name.StartsWith("es")) Culture = new CultureInfo("es-MX");
            if (forced == "en") Culture = new CultureInfo("en-US");
            if (Code == "en" && !Culture.Name.StartsWith("en")) Culture = new CultureInfo("en-US");
        }
    }

    class HomeWindow : Window
    {
        public const string AppName = "364 LibreOffice", AppVersion = "1.5";
        static readonly string Soffice = FindSoffice();
        public static string SofficePath { get { return Soffice; } }
        // Finds LibreOffice wherever it is installed: App Paths, then the UNO install path, then the default folder.
        static string FindSoffice()
        {
            foreach (var view in new[] { Microsoft.Win32.RegistryView.Registry64, Microsoft.Win32.RegistryView.Registry32 })
            {
                try
                {
                    using (var hk = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, view))
                    {
                        using (var k = hk.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\soffice.exe"))
                        { var p = k == null ? null : k.GetValue("") as string; if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p; }
                        using (var k = hk.OpenSubKey(@"SOFTWARE\LibreOffice\UNO\InstallPath"))
                        { var p = k == null ? null : k.GetValue("") as string; if (!string.IsNullOrEmpty(p) && File.Exists(System.IO.Path.Combine(p, "soffice.exe"))) return System.IO.Path.Combine(p, "soffice.exe"); }
                    }
                }
                catch { }
            }
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"LibreOffice\program\soffice.exe");
        }
        static readonly string DataDir = MigrateDataDir(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "364 LibreOffice"));
        // Keeps pins and settings from versions that were called "LibreOffice Home".
        static string MigrateDataDir(string dir)
        {
            try
            {
                string old = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LibreOfficeHome");
                if (!Directory.Exists(dir) && Directory.Exists(old))
                {
                    Directory.CreateDirectory(dir);
                    foreach (var f in new[] { "pinned.txt", "settings.txt", "filecache.tsv" })
                        if (File.Exists(System.IO.Path.Combine(old, f))) File.Copy(System.IO.Path.Combine(old, f), System.IO.Path.Combine(dir, f));
                }
            }
            catch { }
            return dir;
        }
        static readonly string PinFile = System.IO.Path.Combine(DataDir, "pinned.txt");
        static readonly string[] DocExts = { ".docx", ".doc", ".odt", ".rtf", ".txt", ".xlsx", ".xls", ".xlsm", ".ods", ".csv", ".pptx", ".ppt", ".odp", ".odg", ".pdf" };

        static readonly Color WordBlue = Color.FromRgb(0x18, 0x5A, 0xBD);
        static readonly Color SheetGreen = Color.FromRgb(0x10, 0x7C, 0x41);
        static readonly Color SlideOrange = Color.FromRgb(0xC4, 0x3E, 0x1C);
        static readonly Color DrawPurple = Color.FromRgb(0x77, 0x19, 0xAA);
        static readonly Color PdfRed = Color.FromRgb(0xB3, 0x0B, 0x00);

        class Cat { public string Key, Title, Glyph, Arg, NewLabel; public Color Color; public string[] Exts; }
        static readonly Cat[] Cats = {
            new Cat { Key = "writer",  Title = "Documents",     Glyph = "\uE8A5", Arg = "--writer",  NewLabel = "New document",     Color = WordBlue,    Exts = new[] { ".docx", ".doc", ".odt", ".rtf", ".txt" } },
            new Cat { Key = "calc",    Title = "Workbooks",     Glyph = "\uE80A", Arg = "--calc",    NewLabel = "New workbook",     Color = SheetGreen,  Exts = new[] { ".xlsx", ".xls", ".xlsm", ".ods", ".csv" } },
            new Cat { Key = "impress", Title = "Presentations", Glyph = "\uE7F4", Arg = "--impress", NewLabel = "New presentation", Color = SlideOrange, Exts = new[] { ".pptx", ".ppt", ".odp" } },
            new Cat { Key = "draw",    Title = "Drawings",      Glyph = "\uE70F", Arg = "--draw",    NewLabel = "New drawing",      Color = DrawPurple,  Exts = new[] { ".odg" } },
        };

        bool dark;
        Brush Bg, Panel, Card, CardHover, Fg, Fg2, Line, Accent;
        FontFamily Ui = new FontFamily("Segoe UI Variable Text, Segoe UI");
        FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        List<Doc> recent = new List<Doc>();
        List<Doc> mine = new List<Doc>();
        HashSet<string> pins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        StackPanel listHost; TextBox search; string view = "recent";
        List<Button> tabs = new List<Button>();
        Dictionary<Border, string> railKeys = new Dictionary<Border, string>();
        ScrollViewer mainScroll; StackPanel homeContent;
        StackPanel catContent, catList; TextBlock catTitle; Border fab; Cat currentCat;
        string themePref, langAtStart;
        static bool openedFromArgs;

        static string T(string s) { return Lang.T(s); }

        public HomeWindow()
        {
            Lang.Init(); langAtStart = Lang.Code;
            themePref = ReadSetting("theme", "system");
            if (themePref == "dark") dark = true;
            else if (themePref == "light") dark = false;
            else
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                dark = v is int && (int)v == 0;
            }
            Bg = B(dark ? "#1F1F1F" : "#F5F5F5"); Panel = B(dark ? "#181818" : "#EBEBEB");
            Card = B(dark ? "#2B2B2B" : "#FFFFFF"); CardHover = B(dark ? "#353535" : "#F0F0F0");
            Fg = B(dark ? "#FFFFFF" : "#1A1A1A"); Fg2 = B(dark ? "#ADADAD" : "#616161");
            Line = B(dark ? "#3A3A3A" : "#E0E0E0"); Accent = B(dark ? "#4CA0E0" : "#0F6CBD");

            Title = AppName; Width = 1320; Height = 860; MinWidth = 900; MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Bg; FontFamily = Ui;
            Language = System.Windows.Markup.XmlLanguage.GetLanguage(Lang.Culture.IetfLanguageTag);
            try { Icon = Imaging.CreateBitmapSourceFromHIcon(System.Drawing.Icon.ExtractAssociatedIcon(Soffice).Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions()); } catch { }
            SourceInitialized += delegate { DarkTitleBar(); };

            LoadPins();
            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            root.ColumnDefinitions.Add(new ColumnDefinition());
            var rail = BuildRail(); Grid.SetColumn(rail, 0); root.Children.Add(rail);

            mainScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            homeContent = BuildMain();
            catContent = BuildCategoryPage();
            mainScroll.Content = homeContent;
            Grid.SetColumn(mainScroll, 1); root.Children.Add(mainScroll);
            fab = BuildFab(); Grid.SetColumn(fab, 1); root.Children.Add(fab);
            Content = root;

            Loaded += delegate
            {
                LoadCache(); if (mainScroll.Content == homeContent) SetView(view); StartWatchers(); RequestRefresh();
                if (!openedFromArgs)
                {
                    openedFromArgs = true;
                    var args = Environment.GetCommandLineArgs();
                    var show = args.Where(a => a.StartsWith("--show=", StringComparison.OrdinalIgnoreCase)).Select(a => a.Substring(7).ToLowerInvariant()).FirstOrDefault();
                    if (args.Any(a => a.Equals("--settings", StringComparison.OrdinalIgnoreCase)) || show == "settings") ShowSettings();
                    else if (show != null && Cats.Any(c => c.Key == show)) ShowCategory(show);
                    else if (show == "mine" || show == "pinned") SetView(show);
                    var testDlg = Environment.GetEnvironmentVariable("LOHOME_TEST_DIALOG");   // testing only: shows a dialog, changes nothing
                    if (testDlg == "delete") Dispatcher.BeginInvoke(new Action(() => Confirm(T("Delete this file?"), string.Format(T("\"{0}\" will be moved to the Recycle Bin. You can restore it from there later."), "Untitled 1.docx"), T("Delete"), true)), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    else if (testDlg == "alert") Dispatcher.BeginInvoke(new Action(() => Alert(T("This file is open in LibreOffice. Close it first, then try again."))), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    if (Environment.GetEnvironmentVariable("LOHOME_TEST_MENU") == "1")   // testing only: open the first file's menu
                    {
                        var host = mainScroll.Content == catContent ? catList : listHost;
                        var first = host.Children.OfType<Border>().FirstOrDefault();
                        if (first != null) Dispatcher.BeginInvoke(new Action(() => { var g = (Grid)first.Child; var mb = g.Children.OfType<Border>().Last(); var cm = first.ContextMenu; cm.PlacementTarget = mb; cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; mb.Opacity = 1; first.Background = CardHover; cm.IsOpen = true; }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    }
                }
            };
            Closed += delegate { foreach (var w in watchers) { try { w.EnableRaisingEvents = false; w.Dispose(); } catch { } } };
            Activated += delegate
            {
                if (!IsLoaded) return;
                bool fw; if (Environment.GetEnvironmentVariable("LOHOME_TEST_LANG") == null && Lang.Detect(out fw) != langAtStart) { Reopen(mainScroll.Content == homeContent || mainScroll.Content == catContent ? null : "settings"); return; }
                Reload();   // background, non-blocking
            };
            PreviewKeyDown += (s, e) =>
            {
                if ((e.Key == Key.Q || e.SystemKey == Key.Q) && Keyboard.Modifiers == ModifierKeys.Alt || (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control))
                { SetView("recent"); search.Focus(); search.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control) { Launch(currentCat != null && mainScroll.Content == catContent ? currentCat.Arg : "--writer"); e.Handled = true; }
                else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control) { OpenDialog(); e.Handled = true; }
            };
        }

        void Reopen(string page)
        {
            var w = new HomeWindow { Left = Left, Top = Top, Width = Width, Height = Height, WindowStartupLocation = WindowStartupLocation.Manual };
            if (WindowState == WindowState.Maximized) w.WindowState = WindowState.Maximized;
            w.Show(); if (page == "settings") w.ShowSettings(); Close();
        }

        static SolidColorBrush B(string hex) { var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex); b.Freeze(); return b; }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        void DarkTitleBar()
        {
            try
            {
                var h = new WindowInteropHelper(this).Handle; int on = dark ? 1 : 0;
                DwmSetWindowAttribute(h, 20, ref on, 4);
                int cap = dark ? 0x001F1F1F : 0x00F5F5F5; DwmSetWindowAttribute(h, 35, ref cap, 4);
            }
            catch { }
        }

        // ---------------- left rail ----------------
        UIElement BuildRail()
        {
            var b = new Border { Background = Panel, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 1, 0) };
            var dock = new DockPanel { LastChildFill = false };
            var top = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            top.Children.Add(RailItem("recent", "\uE80F", T("Home"), null, delegate { SetView("recent"); }));
            top.Children.Add(RailItem("create", "\uE710", T("Create"), null, delegate { SetView("recent"); mainScroll.ScrollToTop(); }));
            top.Children.Add(RailItem("mine", "\uE8B7", T("My files"), null, delegate { SetView("mine"); }));
            top.Children.Add(new Border { Height = 1, Background = Line, Margin = new Thickness(16, 10, 16, 10) });
            top.Children.Add(RailItem("writer", "\uE8A5", "Writer", WordBlue, delegate { ShowCategory("writer"); }));
            top.Children.Add(RailItem("calc", "\uE80A", "Calc", SheetGreen, delegate { ShowCategory("calc"); }));
            top.Children.Add(RailItem("impress", "\uE7F4", "Impress", SlideOrange, delegate { ShowCategory("impress"); }));
            top.Children.Add(RailItem("draw", "\uE70F", "Draw", DrawPurple, delegate { ShowCategory("draw"); }));
            DockPanel.SetDock(top, Dock.Top); dock.Children.Add(top);
            var bottom = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            bottom.Children.Add(RailItem("open", "\uE8E5", T("Open"), null, delegate { OpenDialog(); }));
            bottom.Children.Add(RailItem("settings", "\uE713", T("Settings"), null, delegate { ShowSettings(); }));
            DockPanel.SetDock(bottom, Dock.Bottom); dock.Children.Add(bottom);
            b.Child = dock; return b;
        }

        Border RailItem(string key, string glyph, string label, Color? tint, Action click)
        {
            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            UIElement icon;
            if (tint.HasValue)
            {
                icon = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(7), Background = new SolidColorBrush(tint.Value), HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 17, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            }
            else icon = new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 21, Foreground = Fg, HorizontalAlignment = HorizontalAlignment.Center, Height = 32, Padding = new Thickness(0, 5, 0, 0) };
            sp.Children.Add(icon);
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Fg2, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            var bd = new Border { Child = sp, Margin = new Thickness(6, 2, 6, 2), Padding = new Thickness(0, 7, 0, 7), CornerRadius = new CornerRadius(6), Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = label };
            bd.MouseEnter += delegate { if ((bd.Tag as string) != "sel") bd.Background = CardHover; };
            bd.MouseLeave += delegate { bd.Background = (bd.Tag as string) == "sel" ? Card : Brushes.Transparent; };
            bd.MouseLeftButtonUp += delegate { click(); };
            railKeys[bd] = key;
            return bd;
        }

        void SelectRail(string key)
        {
            foreach (var kv in railKeys)
            {
                bool on = kv.Value == key;
                kv.Key.Tag = on ? "sel" : null; kv.Key.Background = on ? Card : Brushes.Transparent;
            }
        }

        // ---------------- home page ----------------
        StackPanel BuildMain()
        {
            var main = new StackPanel { Margin = new Thickness(56, 22, 56, 40), MaxWidth = 1240 };

            var sb = new Border { Background = Card, CornerRadius = new CornerRadius(6), BorderBrush = Line, BorderThickness = new Thickness(1), Height = 38, MaxWidth = 620, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 30) };
            var sg = new Grid(); sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) }); sg.ColumnDefinitions.Add(new ColumnDefinition());
            sg.Children.Add(new TextBlock { Text = "\uE721", FontFamily = Icons, FontSize = 15, Foreground = Fg2, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
            search = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Fg, CaretBrush = Fg, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center };
            var hint = new TextBlock { Text = T("Search your files  (Alt+Q)"), Foreground = Fg2, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Margin = new Thickness(3, 0, 0, 0) };
            search.TextChanged += delegate { hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; Render(); };
            search.KeyDown += (s, e) => { if (e.Key == Key.Escape) search.Text = ""; if (e.Key == Key.Enter) { var f = Filtered().FirstOrDefault(); if (f != null) OpenDoc(f.Path); } };
            Grid.SetColumn(search, 1); Grid.SetColumn(hint, 1); sg.Children.Add(search); sg.Children.Add(hint);
            sb.Child = sg; main.Children.Add(sb);

            int hr = DateTime.Now.Hour;
            main.Children.Add(new TextBlock { Text = T(hr < 12 ? "Good morning" : hr < 18 ? "Good afternoon" : "Good evening"), FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Fg, Margin = new Thickness(0, 0, 0, 22) });

            main.Children.Add(Header(T("Create new")));
            var create = new WrapPanel { Margin = new Thickness(0, 4, 0, 30) };
            create.Children.Add(CreateCard("\uE8A5", T("Document"), T("Blank document"), WordBlue, "--writer"));
            create.Children.Add(CreateCard("\uE80A", T("Workbook"), T("Blank workbook"), SheetGreen, "--calc"));
            create.Children.Add(CreateCard("\uE7F4", T("Presentation"), T("Blank presentation"), SlideOrange, "--impress"));
            create.Children.Add(CreateCard("\uE70F", T("Drawing"), T("Blank drawing"), DrawPurple, "--draw"));
            create.Children.Add(CreateCard("\uE8E5", T("Open"), T("Browse this PC"), Color.FromRgb(0x5C, 0x5C, 0x5C), null));
            main.Children.Add(create);

            var tabsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            tabsPanel.Children.Add(Tab(T("Recent"), "recent")); tabsPanel.Children.Add(Tab(T("Pinned"), "pinned")); tabsPanel.Children.Add(Tab(T("My files"), "mine"));
            main.Children.Add(tabsPanel);
            main.Children.Add(ListHeader());
            listHost = new StackPanel(); main.Children.Add(listHost);
            return main;
        }

        UIElement ListHeader()
        {
            var wrap = new StackPanel();
            var hdr = RowGrid(); hdr.Margin = new Thickness(0, 6, 0, 4);
            AddCell(hdr, 1, new TextBlock { Text = T("Name"), Foreground = Fg2, FontSize = 12 });
            AddCell(hdr, 2, new TextBlock { Text = T("Location"), Foreground = Fg2, FontSize = 12 });
            AddCell(hdr, 3, new TextBlock { Text = T("Modified"), Foreground = Fg2, FontSize = 12 });
            wrap.Children.Add(hdr);
            wrap.Children.Add(new Border { Height = 1, Background = Line });
            return wrap;
        }

        TextBlock Header(string t) { return new TextBlock { Text = t, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Fg, Margin = new Thickness(0, 0, 0, 10) }; }

        Border CreateCard(string glyph, string title, string sub, Color c, string arg)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(c),
                Child = new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 22, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
            var tx = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            tx.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Fg, TextTrimming = TextTrimming.CharacterEllipsis });
            tx.Children.Add(new TextBlock { Text = sub, FontSize = 12, Foreground = Fg2, TextTrimming = TextTrimming.CharacterEllipsis });
            sp.Children.Add(tx);
            var bd = new Border { Child = sp, Width = 196, Padding = new Thickness(14), Margin = new Thickness(0, 0, 12, 12), CornerRadius = new CornerRadius(8), Background = Card, BorderBrush = Line, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
            bd.MouseEnter += delegate { bd.Background = CardHover; }; bd.MouseLeave += delegate { bd.Background = Card; };
            bd.MouseLeftButtonUp += delegate { if (arg == null) OpenDialog(); else Launch(arg); };
            return bd;
        }

        Button Tab(string label, string key)
        {
            var btn = new Button { Content = label, Tag = key, Background = Brushes.Transparent, BorderThickness = new Thickness(0, 0, 0, 2), Foreground = Fg, FontSize = 14, Padding = new Thickness(2, 6, 2, 6), Margin = new Thickness(0, 0, 22, 0), Cursor = Cursors.Hand, FocusVisualStyle = null };
            btn.Template = PlainTemplate(0);
            btn.Click += delegate { SetView(key); };
            tabs.Add(btn); return btn;
        }

        static ControlTemplate PlainTemplate(double radius)
        {
            var t = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter)); cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            bd.AppendChild(cp); t.VisualTree = bd; return t;
        }

        void SetView(string v)
        {
            view = v;
            mainScroll.Content = homeContent; fab.Visibility = Visibility.Collapsed;
            foreach (var t in tabs)
            {
                bool on = (string)t.Tag == v;
                t.BorderBrush = on ? Accent : Brushes.Transparent; t.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            }
            SelectRail(v == "mine" ? "mine" : "recent");
            Render();
        }

        // ---------------- app (category) pages ----------------
        StackPanel BuildCategoryPage()
        {
            var p = new StackPanel { Margin = new Thickness(56, 30, 56, 110), MaxWidth = 1240 };
            catTitle = new TextBlock { FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Fg, Margin = new Thickness(0, 0, 0, 18) };
            p.Children.Add(catTitle);
            p.Children.Add(ListHeader());
            catList = new StackPanel(); p.Children.Add(catList);
            return p;
        }

        Border BuildFab()
        {
            var plus = new TextBlock { Text = "\uE710", FontFamily = Icons, FontSize = 24, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var b = new Border { Width = 60, Height = 60, CornerRadius = new CornerRadius(30), Child = plus, Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 36, 32), Visibility = Visibility.Collapsed,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Opacity = 0.45 } };
            b.MouseEnter += delegate { b.Opacity = 0.88; }; b.MouseLeave += delegate { b.Opacity = 1; };
            b.MouseLeftButtonUp += delegate { if (currentCat != null) Launch(currentCat.Arg); };
            return b;
        }

        void ShowCategory(string key)
        {
            currentCat = Cats.First(c => c.Key == key);
            catTitle.Text = T(currentCat.Title);
            fab.Background = new SolidColorBrush(currentCat.Color);
            fab.ToolTip = T(currentCat.NewLabel);
            fab.Visibility = Visibility.Visible;
            mainScroll.Content = catContent; mainScroll.ScrollToTop();
            SelectRail(key);
            RenderCategory();
        }

        void RenderCategory()
        {
            if (currentCat == null) return;
            catList.Children.Clear();
            var items = AllDocs().Where(d => currentCat.Exts.Contains(d.Ext)).OrderByDescending(d => d.Modified).Take(300).ToList();
            if (items.Count == 0) { catList.Children.Add(new TextBlock { Text = T("Nothing here yet. Click + to create your first one."), Foreground = Fg2, FontSize = 13, Margin = new Thickness(4, 18, 0, 0) }); return; }
            foreach (var d in items) catList.Children.Add(Row(d));
        }

        // ---------------- settings page ----------------
        static readonly string SettingsFile = System.IO.Path.Combine(DataDir, "settings.txt");
        static readonly string OfficeFiles = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Office Files");
        const string UpdateLog = @"C:\ProgramData\LibreOfficeAutoUpdate\update.log";
        TextBlock updateStatus; Button checkBtn;

        static string ReadSetting(string key, string def)
        {
            try { if (File.Exists(SettingsFile)) foreach (var l in File.ReadAllLines(SettingsFile)) { var i = l.IndexOf('='); if (i > 0 && l.Substring(0, i).Trim() == key) return l.Substring(i + 1).Trim(); } } catch { }
            return def;
        }
        static void WriteSetting(string key, string val)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var lines = File.Exists(SettingsFile) ? File.ReadAllLines(SettingsFile).Where(l => !l.StartsWith(key + "=")).ToList() : new List<string>();
                lines.Add(key + "=" + val); File.WriteAllLines(SettingsFile, lines.ToArray());
            }
            catch { }
        }

        void ShowSettings()
        {
            SelectRail("settings"); fab.Visibility = Visibility.Collapsed;
            mainScroll.Content = BuildSettings(); mainScroll.ScrollToTop();
        }

        Border Section(string title, string glyph, params UIElement[] rows)
        {
            var sp = new StackPanel();
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            head.Children.Add(new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 18, Foreground = Fg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            head.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Fg });
            sp.Children.Add(head);
            foreach (var r in rows) sp.Children.Add(r);
            return new Border { Child = sp, Background = Card, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(20, 16, 20, 16), Margin = new Thickness(0, 0, 0, 14) };
        }

        Button Btn(string text, Action a, bool primary)
        {
            var b = new Button { Content = text, Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 8), FontSize = 13, Cursor = Cursors.Hand,
                Foreground = primary ? Brushes.White : Fg, Background = primary ? (Brush)new SolidColorBrush(WordBlue) : CardHover, BorderBrush = Line, BorderThickness = new Thickness(1) };
            b.Template = PlainTemplate(5);
            b.Click += delegate { a(); };
            return b;
        }
        // Themed replacement for MessageBox: same colors, corners and buttons as the rest of the app.
        bool ShowDialog(string glyph, Brush glyphBrush, string title, string message, string okText, string cancelText, bool danger)
        {
            var w = new Window { Owner = IsLoaded ? this : null, WindowStyle = WindowStyle.SingleBorderWindow, Background = Card, Icon = Icon,
                ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.WidthAndHeight, ShowInTaskbar = false, FontFamily = Ui, Title = AppName,
                WindowStartupLocation = IsLoaded ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen };
            var card = new Border { Background = Card, Padding = new Thickness(24, 20, 24, 16), Width = 460 };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var icon = new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 22, Foreground = glyphBrush, Margin = new Thickness(0, 1, 14, 0), VerticalAlignment = VerticalAlignment.Top };
            Grid.SetRowSpan(icon, 2); g.Children.Add(icon);
            var tt = new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Fg, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
            Grid.SetColumn(tt, 1); g.Children.Add(tt);
            var mt = new TextBlock { Text = message, FontSize = 13, Foreground = Fg2, TextWrapping = TextWrapping.Wrap, LineHeight = 19 };
            Grid.SetColumn(mt, 1); Grid.SetRow(mt, 1); g.Children.Add(mt);
            bool result = false;
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
            var ok = Btn(okText, delegate { result = true; w.Close(); }, true); ok.IsDefault = true; ok.MinWidth = 96;
            if (danger) { ok.Background = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C)); ok.BorderBrush = ok.Background; }
            row.Children.Add(ok);
            if (cancelText != null) { var c = Btn(cancelText, delegate { w.Close(); }, false); c.IsCancel = true; if (danger) { ok.IsDefault = false; c.IsDefault = true; } c.MinWidth = 96; c.Margin = new Thickness(0, 0, 0, 8); row.Children.Add(c); }
            else { ok.IsCancel = true; ok.Margin = new Thickness(0, 0, 0, 8); }
            Grid.SetColumnSpan(row, 2); Grid.SetRow(row, 2); g.Children.Add(row);
            card.Child = g; w.Content = card;
            w.SourceInitialized += delegate { try { var hw = new WindowInteropHelper(w).Handle; int on = dark ? 1 : 0; DwmSetWindowAttribute(hw, 20, ref on, 4); } catch { } };
            w.Loaded += delegate { (cancelText != null && danger ? (UIElement)row.Children[1] : ok).Focus(); };
            w.ShowDialog();
            return result;
        }
        bool Confirm(string title, string message, string okText, bool danger)
        {
            return ShowDialog(danger ? "" : "", danger ? (Brush)new SolidColorBrush(Color.FromRgb(0xE8, 0x4B, 0x3C)) : new SolidColorBrush(WordBlue), title, message, okText, T("Cancel"), danger);
        }
        void Alert(string message)
        {
            ShowDialog("", new SolidColorBrush(Color.FromRgb(0xF2, 0xA6, 0x00)), AppName, message, T("OK"), null, false);
        }

        WrapPanel Buttons(params Button[] bs) { var w = new WrapPanel(); foreach (var b in bs) w.Children.Add(b); return w; }
        TextBlock Note(string t) { return new TextBlock { Text = t, Foreground = Fg2, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) }; }
        TextBlock Strong(string t) { return new TextBlock { Text = t, Foreground = Fg, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) }; }

        static string LangName(string code)
        {
            try { var c = new CultureInfo(code); var n = c.NativeName; return char.ToUpper(n[0]) + n.Substring(1); } catch { return code; }
        }

        UIElement BuildSettings()
        {
            var main = new StackPanel { Margin = new Thickness(56, 30, 56, 40), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
            main.Children.Add(new TextBlock { Text = T("Settings"), FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Fg, Margin = new Thickness(0, 0, 0, 20) });

            // Appearance
            var themeRow = new WrapPanel();
            foreach (var opt in new[] { new[] { "system", "Follow Windows" }, new[] { "light", "Light" }, new[] { "dark", "Dark" } })
            {
                string key = opt[0];
                var rb = new RadioButton { Content = T(opt[1]), GroupName = "theme", IsChecked = themePref == key, Foreground = Fg, FontSize = 13, Margin = new Thickness(0, 0, 22, 6) };
                rb.Checked += delegate { if (themePref != key) { WriteSetting("theme", key); Reopen("settings"); } };
                themeRow.Children.Add(rb);
            }
            main.Children.Add(Section(T("Appearance"), "\uE790", Note(T("Choose how this home screen looks.")), themeRow));

            // Language
            bool fw; Lang.Detect(out fw);
            string shown = Lang.Code == "es" ? (Lang.Culture.Name.StartsWith("es") ? Lang.Culture.Name : "es-MX") : "en-US";
            var installed = string.Join(", ", Lang.InstalledLangs().Select(l => LangName(l)).Distinct().ToArray());
            main.Children.Add(Section(T("Language"), "\uE775",
                Note(T("This screen always uses the same language as LibreOffice.")),
                Strong(T("Current language: ") + LangName(shown) + T(fw ? " (follows Windows)" : " (chosen in LibreOffice)")),
                Note(T("Installed languages: ") + installed),
                Note(T("To change it, change the Windows display language, or pick a language in LibreOffice settings under Language Settings › Languages.")),
                Buttons(Btn(T("Windows language settings"), delegate { try { Process.Start(new ProcessStartInfo("ms-settings:regionlanguage") { UseShellExecute = true }); } catch { } }, true),
                        Btn(T("Choose in LibreOffice"), delegate { Launch(".uno:OptionsTreeDialog"); }, false))));

            // AutoSave
            int mins; bool asOn = Lang.AutoSaveOn(out mins);
            main.Children.Add(Section(T("AutoSave"), "\uE74E",
                Strong(asOn ? string.Format(T("AutoSave is on. Your open files are saved automatically {0}, in all LibreOffice apps."), mins == 1 ? T("every minute") : string.Format(T("every {0} minutes"), mins))
                            : T("AutoSave is off. Turn it on in LibreOffice settings › Load/Save › General.")),
                Note(T("A new file is saved automatically after you save it once and give it a name."))));

            // LibreOffice
            main.Children.Add(Section("LibreOffice", "\uE8A5",
                Note(T("Change spelling, your name and everything else inside LibreOffice.")),
                Buttons(Btn(T("Open LibreOffice settings"), delegate { Launch(".uno:OptionsTreeDialog"); }, true),
                        Btn(T("Add-ons (extensions)"), delegate { Launch(".uno:ExtensionManager"); }, false),
                        Btn(T("Classic start screen"), delegate { Launch(""); }, false))));

            // Folders
            main.Children.Add(Section(T("Where your files are saved"), "\uE8B7",
                Note(T("New files are saved here automatically:  Documents » Office Files")),
                Buttons(Btn(T("Documents"), delegate { OpenFolder("Documents"); }, false), Btn(T("Workbooks"), delegate { OpenFolder("Workbooks"); }, false),
                        Btn(T("Presentations"), delegate { OpenFolder("Presentations"); }, false), Btn(T("Drawings"), delegate { OpenFolder("Drawings"); }, false),
                        Btn(T("Open Office Files"), delegate { OpenFolder(""); }, true))));

            // Updates
            string ver = "?";
            try { ver = FileVersionInfo.GetVersionInfo(System.IO.Path.Combine(Lang.LoDir, @"program\soffice.bin")).ProductVersion; } catch { }
            updateStatus = new TextBlock { Foreground = Fg, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
            RefreshUpdateStatus();
            checkBtn = Btn(T("Check for updates now"), delegate { CheckNow(); }, true);
            main.Children.Add(Section(T("Updates"), "\uE895",
                Strong(T("LibreOffice version ") + ver),
                Note(T("Automatic updates are on. Windows checks every day and shortly after you start the computer, and installs new versions by itself while LibreOffice is closed. You don't need to do anything.")),
                updateStatus, Buttons(checkBtn)));

            // Shortcuts
            var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) }); grid.ColumnDefinitions.Add(new ColumnDefinition());
            bool es = Lang.Code == "es";
            var keys = new List<string[]> {
                new[] { "Alt+Q", "Search for any command" },
                new[] { es ? "Ctrl+U / Ctrl+A / Ctrl+G" : "Ctrl+N / Ctrl+O / Ctrl+S", "New / Open / Save" }, new[] { "F12", "Save As" },
                new[] { es ? "Ctrl+N / Ctrl+K / Ctrl+S" : "Ctrl+B / Ctrl+I / Ctrl+U", "Bold / Italic / Underline" },
                new[] { es ? "Ctrl+B" : "Ctrl+F", "Find" },
                new[] { "Ctrl+D", "Font settings (Writer)  ·  Duplicate slide (Impress)" }, new[] { "Ctrl+Shift+> / <", "Bigger / smaller text" },
                new[] { "Ctrl+Alt+1, 2, 3", "Heading 1, 2, 3 (Writer)" }, new[] { "Ctrl+Space", "Clear formatting (Writer)" },
                new[] { es ? "Ctrl+T" : "Ctrl+E", "Center text" },
                new[] { "Ctrl+Alt+M", "Add a comment" }, new[] { "Ctrl+Shift+E", "Track changes (Writer)" },
                new[] { "Alt+=", "AutoSum (Calc)" }, new[] { "Ctrl+R / Ctrl+D", "Fill right / down (Calc)" }, new[] { "F4", "Make reference absolute (Calc)" },
                new[] { "Ctrl+M", "New slide (Impress)" }, new[] { "F5 / Shift+F5", "Start slideshow / from current slide" } };
            for (int i = 0; i < keys.Count; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var k = new TextBlock { Text = keys[i][0], Foreground = Fg, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 3) };
                var d = new TextBlock { Text = T(keys[i][1]), Foreground = Fg2, FontSize = 13, Margin = new Thickness(0, 3, 0, 3) };
                Grid.SetRow(k, i); Grid.SetRow(d, i); Grid.SetColumn(d, 1); grid.Children.Add(k); grid.Children.Add(d);
            }
            main.Children.Add(Section(T("Keyboard shortcuts (same as Microsoft Office)"), "\uE765", grid));

            main.Children.Add(new TextBlock { Text = AppName + " " + AppVersion, Foreground = Fg2, FontSize = 12, Margin = new Thickness(2, 6, 0, 0) });
            return main;
        }

        void OpenFolder(string sub)
        {
            var p = sub.Length == 0 ? OfficeFiles : System.IO.Path.Combine(OfficeFiles, sub);
            try { Directory.CreateDirectory(p); Process.Start("explorer.exe", "\"" + p + "\""); } catch { }
        }

        void RefreshUpdateStatus()
        {
            string last = null;
            try { if (File.Exists(UpdateLog)) last = File.ReadAllLines(UpdateLog).LastOrDefault(l => l.Trim().Length > 0); } catch { }
            if (last == null) { updateStatus.Text = T("Last check: ") + T("not yet run."); return; }
            string when = last.Length > 16 ? last.Substring(0, 16) : last, msg = last.Length > 18 ? last.Substring(18).Trim() : "";
            DateTime dt;
            if (DateTime.TryParseExact(when, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) when = Friendly(dt);
            updateStatus.Text = T("Last check: ") + when + "  ·  " + T(msg);
        }

        void CheckNow()
        {
            if (Process.GetProcessesByName("soffice.bin").Length > 0)
            { updateStatus.Text = T("Please close all LibreOffice windows first, then click \"Check for updates now\" again."); return; }
            string winget = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
            checkBtn.IsEnabled = false; updateStatus.Text = T("Checking for updates... (if an update is found, Windows may ask for permission - click Yes)");
            var th = new System.Threading.Thread(() =>
            {
                string msg;
                try
                {
                    var psi = new ProcessStartInfo(winget, "upgrade --id TheDocumentFoundation.LibreOffice --exact --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity")
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                    var p = Process.Start(psi); string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd(); p.WaitForExit();
                    if (o.Contains("No available upgrade") || o.Contains("No newer package") || o.Contains("No applicable upgrade")) msg = T("You have the latest version of LibreOffice.");
                    else if (o.Contains("Successfully installed")) msg = T("LibreOffice was updated successfully.");
                    else msg = T("The update could not be completed right now. It will be tried again automatically.");
                }
                catch { msg = T("Could not check for updates right now. It will be tried again automatically."); }
                Dispatcher.Invoke(new Action(() => { updateStatus.Text = msg; checkBtn.IsEnabled = true; }));
            });
            th.IsBackground = true; th.Start();
        }

        // ---------------- data: instant from cache, refreshed in the background, live via folder watchers ----------------
        // Demo mode (README screenshots and tests): LOHOME_DEMO_ROOT=<folder> shows only the files in that folder.
        static readonly string DemoRoot = Environment.GetEnvironmentVariable("LOHOME_DEMO_ROOT");
        static readonly string CacheFile = string.IsNullOrEmpty(DemoRoot) ? System.IO.Path.Combine(DataDir, "filecache.tsv") : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "lohome-demo-cache.tsv");
        readonly object refreshLock = new object();
        bool refreshRunning, refreshPending;
        System.Windows.Threading.DispatcherTimer debounce;
        readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
        string lastSignature = "";
        public static long LastRefreshMs = -1;   // for diagnostics/tests

        static string[] ScanRoots()
        {
            if (!string.IsNullOrEmpty(DemoRoot)) return new[] { DemoRoot };
            string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), System.IO.Path.Combine(up, "Desktop"),
                           System.IO.Path.Combine(up, "Downloads"), System.IO.Path.Combine(up, "OneDrive") }
                   .Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        void Reload()
        {
            RequestRefresh();
            if (updateStatus != null && mainScroll.Content != homeContent && mainScroll.Content != catContent) RefreshUpdateStatus();
        }

        public static void TestLog(string what)
        {
            var log = Environment.GetEnvironmentVariable("LOHOME_TEST_TIMING"); if (string.IsNullOrEmpty(log)) return;
            try { File.AppendAllText(log, string.Format("{0}\t{1}\r\n", (long)(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds, what)); } catch { }
        }

        void ApplyLists(List<Doc> r, List<Doc> m)
        {
            recent = r; mine = m;
            TestLog("shown recent=" + r.Count + " mine=" + m.Count + (r.Concat(m).Any(x => x.Path.EndsWith("ZZ-speedtest.docx")) ? " +NEWFILE" : ""));
            foreach (var d in recent.Concat(mine)) d.Pinned = pins.Contains(d.Path);
            if (mainScroll.Content == homeContent) Render();
            else if (mainScroll.Content == catContent) RenderCategory();
        }

        static string Signature(List<Doc> r, List<Doc> m)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var d in r) sb.Append(d.Path).Append('|').Append(d.Modified.Ticks).Append('|').Append(d.Opened.Ticks).Append('\n');
            sb.Append("--\n");
            foreach (var d in m) sb.Append(d.Path).Append('|').Append(d.Modified.Ticks).Append('\n');
            return sb.ToString();
        }

        // Shows the last known list immediately at startup.
        void LoadCache()
        {
            var r = new List<Doc>(); var m = new List<Doc>();
            try
            {
                if (File.Exists(CacheFile))
                    foreach (var line in File.ReadAllLines(CacheFile))
                    {
                        var p = line.Split('\t'); if (p.Length < 4) continue;
                        var d = new Doc { Path = p[1], Modified = new DateTime(long.Parse(p[2])), Opened = new DateTime(long.Parse(p[3])) };
                        if (p[0] == "R") r.Add(d); else if (p[0] == "M") m.Add(d);
                    }
            }
            catch { r.Clear(); m.Clear(); }
            lastSignature = Signature(r, m);
            ApplyLists(r, m);
        }

        static void SaveCache(List<Doc> r, List<Doc> m)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var lines = r.Select(d => "R\t" + d.Path + "\t" + d.Modified.Ticks + "\t" + d.Opened.Ticks)
                     .Concat(m.Select(d => "M\t" + d.Path + "\t" + d.Modified.Ticks + "\t" + d.Opened.Ticks));
                File.WriteAllLines(CacheFile + ".tmp", lines.ToArray());
                if (File.Exists(CacheFile)) File.Delete(CacheFile);
                File.Move(CacheFile + ".tmp", CacheFile);
            }
            catch { }
        }

        void RequestRefresh()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(RequestRefresh)); return; }
            if (debounce == null)
            {
                debounce = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                debounce.Tick += delegate { debounce.Stop(); StartRefresh(); };
            }
            debounce.Stop(); debounce.Start();
        }

        void StartRefresh()
        {
            lock (refreshLock) { if (refreshRunning) { refreshPending = true; return; } refreshRunning = true; }
            var pinList = pins.ToArray();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                List<Doc> r = null, m = null;
                var sw = Stopwatch.StartNew();
                try { r = LoadRecent(pinList); m = ScanMyFiles(); } catch { }
                LastRefreshMs = sw.ElapsedMilliseconds; TestLog("scan done in " + LastRefreshMs + " ms");
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (r != null && m != null)
                    {
                        var sig = Signature(r, m);
                        if (sig != lastSignature) { lastSignature = sig; ApplyLists(r, m); SaveCache(r, m); }
                    }
                    bool again; lock (refreshLock) { refreshRunning = false; again = refreshPending; refreshPending = false; }
                    if (again) RequestRefresh();
                }));
            });
        }

        void StartWatchers()
        {
            foreach (var root in ScanRoots()) Watch(root, "*", true);
            Watch(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "*.lnk", false);
            Watch(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"LibreOffice\4\user"), "registrymodifications.xcu", false);
        }

        void Watch(string dir, string filter, bool sub)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                var w = new FileSystemWatcher(dir, filter) { IncludeSubdirectories = sub, InternalBufferSize = 65536,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite };
                FileSystemEventHandler h = (s, e) => { if (Relevant(e.FullPath)) RequestRefresh(); };
                w.Created += h; w.Changed += h; w.Deleted += h;
                w.Renamed += (s, e) => { if (Relevant(e.FullPath) || Relevant(e.OldFullPath)) RequestRefresh(); };
                w.Error += (s, e) => RequestRefresh();
                w.EnableRaisingEvents = true;
                watchers.Add(w);
            }
            catch { }
        }

        static bool Relevant(string path)
        {
            var n = System.IO.Path.GetFileName(path) ?? "";
            if (n.StartsWith(".~lock") || n.StartsWith("~$")) return false;
            var e = System.IO.Path.GetExtension(n).ToLowerInvariant();
            return e.Length == 0 || e == ".lnk" || e == ".xcu" || DocExts.Contains(e);
        }

        IEnumerable<Doc> AllDocs()
        {
            return recent.Concat(mine).GroupBy(d => d.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        }

        public static List<Doc> LoadRecent(string[] pinList)
        {
            if (!string.IsNullOrEmpty(DemoRoot)) return ScanMyFiles().Take(8).ToList();
            var seen = new Dictionary<string, Doc>(StringComparer.OrdinalIgnoreCase);
            // 1) Windows "Recent items": every file opened or saved in any app, newest first.
            try
            {
                string rec = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
                foreach (var lnk in new DirectoryInfo(rec).EnumerateFiles("*.lnk").OrderByDescending(f => f.LastWriteTimeUtc).Take(500))
                {
                    string target = LnkTarget(lnk.FullName);
                    Add(seen, target, lnk.LastWriteTime);
                }
            }
            catch { }
            // 2) LibreOffice's own recent-documents list.
            try
            {
                string reg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"LibreOffice\4\user\registrymodifications.xcu");
                if (File.Exists(reg))
                {
                    string txt;
                    using (var fs = new FileStream(reg, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs)) txt = sr.ReadToEnd();
                    foreach (Match m in Regex.Matches(txt, @"HistoryInfo\['PickList'\]/ItemList""><node oor:name=""([^""]+)"""))
                    {
                        try { var p = new Uri(System.Net.WebUtility.HtmlDecode(m.Groups[1].Value)).LocalPath; Add(seen, p, DateTime.MinValue); } catch { }
                    }
                }
            }
            catch { }
            foreach (var p in pinList) Add(seen, p, DateTime.MinValue);
            return seen.Values.OrderByDescending(d => d.Opened).ThenByDescending(d => d.Modified).Take(300).ToList();
        }

        static void Add(Dictionary<string, Doc> seen, string p, DateTime opened)
        {
            if (string.IsNullOrEmpty(p)) return;
            Doc existing;
            if (seen.TryGetValue(p, out existing)) { if (opened > existing.Opened) existing.Opened = opened; return; }
            if (!DocExts.Contains(System.IO.Path.GetExtension(p).ToLowerInvariant())) return;
            try
            {
                var fi = new FileInfo(p);
                if (!fi.Exists) return;
                var mod = fi.LastWriteTime;
                seen[p] = new Doc { Path = fi.FullName, Modified = mod, Opened = opened > mod ? opened : mod };
            }
            catch { }
        }

        // Reads the target path straight out of a Windows .lnk file (MS-SHLLINK format).
        // Far faster than asking Windows Script Host for each shortcut.
        public static string LnkTarget(string file)
        {
            try
            {
                byte[] b = File.ReadAllBytes(file);
                if (b.Length < 0x4C || BitConverter.ToInt32(b, 0) != 0x4C) return null;
                uint flags = BitConverter.ToUInt32(b, 0x14);
                int pos = 0x4C;
                if ((flags & 0x1) != 0) pos += 2 + BitConverter.ToUInt16(b, pos);          // HasLinkTargetIDList
                if ((flags & 0x2) == 0 || pos + 0x1C > b.Length) return null;               // HasLinkInfo
                int li = pos;
                int headerSize = BitConverter.ToInt32(b, li + 4);
                int liFlags = BitConverter.ToInt32(b, li + 8);
                if ((liFlags & 0x1) == 0) return null;                                       // VolumeIDAndLocalBasePath
                string basePath, suffix = "";
                if (headerSize >= 0x24)
                {
                    int uBase = BitConverter.ToInt32(b, li + 0x1C), uSuf = BitConverter.ToInt32(b, li + 0x20);
                    basePath = ReadZ(b, li + uBase, true); if (uSuf > 0) suffix = ReadZ(b, li + uSuf, true);
                }
                else
                {
                    int aBase = BitConverter.ToInt32(b, li + 0x10), aSuf = BitConverter.ToInt32(b, li + 0x18);
                    basePath = ReadZ(b, li + aBase, false); if (aSuf > 0) suffix = ReadZ(b, li + aSuf, false);
                }
                return string.IsNullOrEmpty(basePath) ? null : basePath + suffix;
            }
            catch { return null; }
        }

        static string ReadZ(byte[] b, int at, bool unicode)
        {
            if (at <= 0 || at >= b.Length) return "";
            int end = at;
            if (unicode) { while (end + 1 < b.Length && (b[end] != 0 || b[end + 1] != 0)) end += 2; return System.Text.Encoding.Unicode.GetString(b, at, end - at); }
            while (end < b.Length && b[end] != 0) end++;
            return System.Text.Encoding.Default.GetString(b, at, end - at);
        }

        public static List<Doc> ScanMyFiles()
        {
            var res = new List<Doc>();
            foreach (var dir in ScanRoots()) Walk(new DirectoryInfo(dir), 0, res);
            return res.GroupBy(d => d.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).OrderByDescending(d => d.Modified).Take(1000).ToList();
        }

        static void Walk(DirectoryInfo dir, int depth, List<Doc> res)
        {
            if (depth > 4 || res.Count > 5000) return;
            try
            {
                foreach (var fsi in dir.EnumerateFileSystemInfos())
                {
                    var n = fsi.Name;
                    var di = fsi as DirectoryInfo;
                    if (di != null)
                    {
                        if (n.StartsWith(".") || n.Equals("node_modules", StringComparison.OrdinalIgnoreCase)) continue;
                        if ((di.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue;
                        Walk(di, depth + 1, res);
                    }
                    else
                    {
                        if (n.StartsWith("~$") || n.StartsWith(".~lock")) continue;
                        var e = fsi.Extension.ToLowerInvariant();
                        if (e != ".txt" && DocExts.Contains(e)) res.Add(new Doc { Path = fsi.FullName, Modified = fsi.LastWriteTime, Opened = fsi.LastWriteTime });
                    }
                }
            }
            catch { }
        }

        IEnumerable<Doc> Filtered()
        {
            string q = search == null ? "" : search.Text.Trim();
            IEnumerable<Doc> src;
            if (q.Length > 0) src = AllDocs().Where(d => d.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).OrderByDescending(d => d.Modified);
            else if (view == "pinned") src = recent.Where(d => d.Pinned);
            else if (view == "mine") src = mine;
            else src = recent;
            return src.Take(200);
        }

        // ---------------- list rendering ----------------
        Grid RowGrid()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            return g;
        }
        void AddCell(Grid g, int col, UIElement e) { Grid.SetColumn(e, col); g.Children.Add(e); }

        void Render()
        {
            if (listHost == null) return;
            listHost.Children.Clear();
            var items = Filtered().ToList();
            if (items.Count == 0)
            {
                string msg = search.Text.Trim().Length > 0 ? T("No files match your search.") :
                             view == "pinned" ? T("Pin files you use often: right-click a file, or click its pin.") :
                             T("Files you open in LibreOffice will show up here.");
                listHost.Children.Add(new TextBlock { Text = msg, Foreground = Fg2, FontSize = 13, Margin = new Thickness(4, 18, 0, 0) });
                return;
            }
            foreach (var d in items) listHost.Children.Add(Row(d));
        }

        Color TypeColor(string ext)
        {
            foreach (var c in Cats) if (c.Exts.Contains(ext)) return c.Color;
            return ext == ".pdf" ? PdfRed : DrawPurple;
        }
        string TypeGlyph(string ext)
        {
            foreach (var c in Cats) if (c.Exts.Contains(ext)) return c.Glyph;
            return ext == ".pdf" ? "\uEA90" : "\uE70F";
        }

        static string Friendly(DateTime t)
        {
            var n = DateTime.Now; var ci = Lang.Culture;
            if (t.Date == n.Date) return T("Today, ") + t.ToString("t", ci);
            if (t.Date == n.Date.AddDays(-1)) return T("Yesterday, ") + t.ToString("t", ci);
            if ((n - t).TotalDays < 7) { var s = t.ToString("dddd", ci); return char.ToUpper(s[0]) + s.Substring(1); }
            return t.ToString(t.Year == n.Year ? "M" : "d", ci);
        }

        string ShortFolder(string f)
        {
            string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (f.StartsWith(up, StringComparison.OrdinalIgnoreCase)) { var rest = f.Substring(up.Length).TrimStart('\\'); return rest.Length == 0 ? "~" : rest.Replace("\\", " » "); }
            return f;
        }

        UIElement Row(Doc d)
        {
            var g = RowGrid(); g.Height = 46;
            var ic = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(TypeColor(d.Ext)), HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = TypeGlyph(d.Ext), FontFamily = Icons, FontSize = 14, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            ic.Margin = new Thickness(6, 0, 0, 0); ic.VerticalAlignment = VerticalAlignment.Center;
            AddCell(g, 0, ic);
            AddCell(g, 1, new TextBlock { Text = d.Name, Foreground = Fg, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 12, 0) });
            AddCell(g, 2, new TextBlock { Text = ShortFolder(d.Folder), Foreground = Fg2, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 12, 0) });
            AddCell(g, 3, new TextBlock { Text = Friendly(d.Modified), Foreground = Fg2, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            var pin = new TextBlock { Text = d.Pinned ? "\uE840" : "\uE718", FontFamily = Icons, FontSize = 15, Foreground = d.Pinned ? Accent : Fg2, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Cursor = Cursors.Hand, ToolTip = T(d.Pinned ? "Unpin" : "Pin"), Opacity = d.Pinned ? 1 : 0 };
            pin.MouseLeftButtonUp += (s, e) => { TogglePin(d); e.Handled = true; };
            AddCell(g, 4, pin);
            var more = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(5), Background = Brushes.Transparent, Cursor = Cursors.Hand, Opacity = 0,
                ToolTip = T("More options"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock { Text = "", FontFamily = Icons, FontSize = 16, Foreground = Fg, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            more.MouseEnter += delegate { more.Background = Line; }; more.MouseLeave += delegate { more.Background = Brushes.Transparent; };
            AddCell(g, 5, more);
            var bd = new Border { Child = g, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = d.Path };
            bd.MouseEnter += delegate { bd.Background = CardHover; pin.Opacity = 1; more.Opacity = 1; };
            bd.MouseLeave += delegate { bd.Background = Brushes.Transparent; pin.Opacity = d.Pinned ? 1 : 0; more.Opacity = 0; };
            bd.MouseLeftButtonUp += delegate { OpenDoc(d.Path); };
            bd.ContextMenu = FileMenu(d);
            more.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                var cm = FileMenu(d); cm.PlacementTarget = more; cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; cm.IsOpen = true;
            };
            return bd;
        }

        ContextMenu FileMenu(Doc d)
        {
            var cm = new ContextMenu { Template = MenuTemplate(), HasDropShadow = true };
            cm.Items.Add(Mi("", T("Open"), delegate { OpenDoc(d.Path); }));
            cm.Items.Add(Mi("", T("Share"), delegate { ShareFile(d.Path); }));
            cm.Items.Add(Sep());
            cm.Items.Add(Mi("", T("Rename"), delegate { RenameFile(d); }));
            cm.Items.Add(Mi("", T("Make a copy"), delegate { CopyFile(d); }));
            if (!d.Ext.Equals(".pdf")) cm.Items.Add(Mi("", T("Save a copy as PDF"), delegate { ExportPdf(d); }));
            cm.Items.Add(Mi("", T("Delete"), delegate { DeleteFile(d); }));
            cm.Items.Add(Sep());
            cm.Items.Add(Mi(d.Pinned ? "" : "", T(d.Pinned ? "Unpin" : "Pin to list"), delegate { TogglePin(d); }));
            cm.Items.Add(Mi("", T("Open file location"), delegate { Process.Start("explorer.exe", "/select,\"" + d.Path + "\""); }));
            cm.Items.Add(Mi("", T("Copy path"), delegate { Clipboard.SetText(d.Path); Toast(T("Path copied.")); }));
            cm.Items.Add(Mi("", T("Properties"), delegate { ShellVerb(d.Path, new[] { "properties" }, null); }));
            return cm;
        }

        // Microsoft-365-style menu: rounded, themed, no light icon gutter.
        ControlTemplate MenuTemplate()
        {
            var t = new ControlTemplate(typeof(ContextMenu));
            var bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, Card); bd.SetValue(Border.BorderBrushProperty, Line);
            bd.SetValue(Border.BorderThicknessProperty, new Thickness(1)); bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bd.SetValue(Border.PaddingProperty, new Thickness(4)); bd.SetValue(FrameworkElement.MinWidthProperty, 230.0);
            bd.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
            t.VisualTree = bd; return t;
        }

        ControlTemplate MenuItemTemplate()
        {
            var t = new ControlTemplate(typeof(MenuItem));
            var bd = new FrameworkElementFactory(typeof(Border)); bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, Brushes.Transparent); bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            bd.SetValue(Border.PaddingProperty, new Thickness(10, 7, 16, 7));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter)); cp.SetValue(ContentPresenter.ContentSourceProperty, "Header");
            bd.AppendChild(cp); t.VisualTree = bd;
            var tr = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
            tr.Setters.Add(new Setter(Border.BackgroundProperty, CardHover, "bd")); t.Triggers.Add(tr);
            return t;
        }

        Separator Sep()
        {
            var t = new ControlTemplate(typeof(Separator));
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.HeightProperty, 1.0); b.SetValue(Border.BackgroundProperty, Line); b.SetValue(Border.MarginProperty, new Thickness(8, 4, 8, 4));
            t.VisualTree = b; return new Separator { Template = t };
        }

        MenuItem Mi(string glyph, string h, Action a)
        {
            var hp = new StackPanel { Orientation = Orientation.Horizontal };
            hp.Children.Add(new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 15, Foreground = Fg, Width = 28, VerticalAlignment = VerticalAlignment.Center });
            hp.Children.Add(new TextBlock { Text = h, FontSize = 13, Foreground = Fg, VerticalAlignment = VerticalAlignment.Center });
            var m = new MenuItem { Header = hp, Template = MenuItemTemplate(), Cursor = Cursors.Hand };
            m.Click += delegate { a(); };
            return m;
        }

        // ---------------- file actions ----------------
        static bool IsOpenInLibreOffice(string p)
        {
            return File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(p), ".~lock." + System.IO.Path.GetFileName(p) + "#"));
        }

        void AfterFileChange()
        {
            RequestRefresh();
        }

        // Runs an Explorer verb on the file (Share, Properties) - the same window File Explorer shows.
        bool ShellVerb(string path, string[] canonical, string[] names)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("Shell.Application"); object sh = Activator.CreateInstance(t);
                object folder = t.InvokeMember("Namespace", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { System.IO.Path.GetDirectoryName(path) });
                object item = folder.GetType().InvokeMember("ParseName", System.Reflection.BindingFlags.InvokeMethod, null, folder, new object[] { System.IO.Path.GetFileName(path) });
                if (names != null)
                {
                    object verbs = item.GetType().InvokeMember("Verbs", System.Reflection.BindingFlags.InvokeMethod, null, item, null);
                    int n = (int)verbs.GetType().InvokeMember("Count", System.Reflection.BindingFlags.GetProperty, null, verbs, null);
                    for (int i = 0; i < n; i++)
                    {
                        object v = verbs.GetType().InvokeMember("Item", System.Reflection.BindingFlags.InvokeMethod, null, verbs, new object[] { i });
                        string nm = ((string)v.GetType().InvokeMember("Name", System.Reflection.BindingFlags.GetProperty, null, v, null) ?? "").Replace("&", "").Trim();
                        if (names.Any(x => x.Equals(nm, StringComparison.OrdinalIgnoreCase)))
                        { v.GetType().InvokeMember("DoIt", System.Reflection.BindingFlags.InvokeMethod, null, v, null); return true; }
                    }
                }
                foreach (var c in canonical)
                { item.GetType().InvokeMember("InvokeVerb", System.Reflection.BindingFlags.InvokeMethod, null, item, new object[] { c }); return true; }
            }
            catch { }
            return false;
        }

        void ShareFile(string path)
        {
            if (!File.Exists(path)) { Toast(T("This file has been moved or deleted:") + " " + System.IO.Path.GetFileName(path)); return; }
            if (!ShellVerb(path, new[] { "Windows.ModernShare" }, new[] { "Share", "Compartir" }))
                Toast(T("Sharing isn't available for this file."));
        }

        void RenameFile(Doc d)
        {
            if (IsOpenInLibreOffice(d.Path)) { Alert(T("This file is open in LibreOffice. Close it first, then try again.")); return; }
            string ext = System.IO.Path.GetExtension(d.Path);
            string newName = Prompt(T("Rename"), T("New name:"), System.IO.Path.GetFileNameWithoutExtension(d.Path));
            if (newName == null) return;
            newName = newName.Trim();
            if (newName.Length == 0 || newName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            { Alert(T("A file name can't be empty or contain any of these characters:") + "  \\ / : * ? \" < > |"); return; }
            if (!newName.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) newName += ext;
            string target = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(d.Path), newName);
            if (target.Equals(d.Path, StringComparison.Ordinal)) return;
            if (File.Exists(target) && !target.Equals(d.Path, StringComparison.OrdinalIgnoreCase))
            { Alert(T("There's already a file with that name in this folder.")); return; }
            try
            {
                File.Move(d.Path, target);
                if (pins.Remove(d.Path)) { pins.Add(target); try { File.WriteAllLines(PinFile, pins.ToArray()); } catch { } }
                Toast(T("Renamed to") + " " + newName);
                AfterFileChange();
            }
            catch (Exception ex) { Alert(T("Couldn't rename the file:") + "\n" + ex.Message); }
        }

        void CopyFile(Doc d)
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(d.Path), b = System.IO.Path.GetFileNameWithoutExtension(d.Path), ext = System.IO.Path.GetExtension(d.Path);
                string target = System.IO.Path.Combine(dir, b + T(" - Copy") + ext);
                for (int i = 2; File.Exists(target); i++) target = System.IO.Path.Combine(dir, b + T(" - Copy") + " (" + i + ")" + ext);
                File.Copy(d.Path, target);
                Toast(T("Copy created:") + " " + System.IO.Path.GetFileName(target));
                AfterFileChange();
            }
            catch (Exception ex) { Alert(T("Couldn't copy the file:") + "\n" + ex.Message); }
        }

        void DeleteFile(Doc d)
        {
            if (IsOpenInLibreOffice(d.Path)) { Alert(T("This file is open in LibreOffice. Close it first, then try again.")); return; }
            if (!Confirm(T("Delete this file?"), string.Format(T("\"{0}\" will be moved to the Recycle Bin. You can restore it from there later."), d.Name), T("Delete"), true)) return;
            try
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(d.Path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                if (pins.Remove(d.Path)) { try { File.WriteAllLines(PinFile, pins.ToArray()); } catch { } }
                Toast(T("Moved to the Recycle Bin:") + " " + d.Name);
                AfterFileChange();
            }
            catch (Exception ex) { Alert(T("Couldn't delete the file:") + "\n" + ex.Message); }
        }

        void ExportPdf(Doc d)
        {
            string src = d.Path, dir = System.IO.Path.GetDirectoryName(src);
            string pdf = System.IO.Path.Combine(dir, System.IO.Path.GetFileNameWithoutExtension(src) + ".pdf");
            if (File.Exists(pdf) && !Confirm(T("Replace the existing PDF?"), string.Format(T("\"{0}\" already exists. Replace it?"), System.IO.Path.GetFileName(pdf)), T("Replace"), false)) return;
            Toast(T("Saving a PDF copy..."));
            // A separate, private LibreOffice profile lets this work even while LibreOffice is open.
            string prof = new Uri(System.IO.Path.Combine(DataDir, "pdf-profile")).AbsoluteUri;
            var th = new System.Threading.Thread(() =>
            {
                bool ok = false;
                try
                {
                    var before = File.Exists(pdf) ? File.GetLastWriteTimeUtc(pdf) : DateTime.MinValue;
                    var psi = new ProcessStartInfo(Soffice, "--headless --norestore -env:UserInstallation=" + prof + " --convert-to pdf --outdir \"" + dir + "\" \"" + src + "\"") { UseShellExecute = false, CreateNoWindow = true };
                    var p = Process.Start(psi); p.WaitForExit(180000);
                    ok = File.Exists(pdf) && File.GetLastWriteTimeUtc(pdf) > before;
                }
                catch { }
                Dispatcher.Invoke(new Action(() =>
                {
                    if (ok) { Toast(T("PDF saved:") + " " + System.IO.Path.GetFileName(pdf)); AfterFileChange(); }
                    else Alert(T("Couldn't create the PDF."));
                }));
            });
            th.IsBackground = true; th.Start();
        }

        string Prompt(string title, string label, string value)
        {
            var w = new Window { Title = title, Owner = this, Width = 440, Icon = Icon, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Bg, FontFamily = Ui, ShowInTaskbar = false };
            var sp = new StackPanel { Margin = new Thickness(20) };
            sp.Children.Add(new TextBlock { Text = label, Foreground = Fg, FontSize = 13, Margin = new Thickness(0, 0, 0, 8) });
            var tb = new TextBox { Text = value, FontSize = 14, Padding = new Thickness(6, 4, 6, 4), Background = Card, Foreground = Fg, CaretBrush = Fg, BorderBrush = Line };
            sp.Children.Add(tb);
            string result = null;
            var ok = Btn(T("Rename"), delegate { result = tb.Text; w.Close(); }, true); ok.IsDefault = true;
            var cancel = Btn(T("Cancel"), delegate { w.Close(); }, false); cancel.IsCancel = true;
            var row = Buttons(ok, cancel); row.HorizontalAlignment = HorizontalAlignment.Right; row.Margin = new Thickness(0, 16, 0, 0);
            sp.Children.Add(row);
            w.Content = sp;
            w.SourceInitialized += delegate { try { var h = new WindowInteropHelper(w).Handle; int on = dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref on, 4); } catch { } };
            w.Loaded += delegate { tb.Focus(); tb.SelectAll(); };
            w.ShowDialog();
            return result;
        }

        Border toast; System.Windows.Threading.DispatcherTimer toastTimer;
        void Toast(string msg)
        {
            if (toast == null)
            {
                toast = new Border { Background = Card, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(16, 10, 16, 10),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 28),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = 0.4 }, IsHitTestVisible = false,
                    Child = new TextBlock { Foreground = Fg, FontSize = 13 } };
                Grid.SetColumn(toast, 1); ((Grid)Content).Children.Add(toast);
                toastTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                toastTimer.Tick += delegate { toast.Visibility = Visibility.Collapsed; toastTimer.Stop(); };
            }
            ((TextBlock)toast.Child).Text = msg; toast.Visibility = Visibility.Visible;
            toastTimer.Stop(); toastTimer.Start();
        }

        // ---------------- actions ----------------
        void LoadPins() { try { if (File.Exists(PinFile)) foreach (var l in File.ReadAllLines(PinFile)) if (l.Trim().Length > 0) pins.Add(l.Trim()); } catch { } }
        void TogglePin(Doc d)
        {
            if (pins.Contains(d.Path)) pins.Remove(d.Path); else pins.Add(d.Path);
            try { Directory.CreateDirectory(DataDir); File.WriteAllLines(PinFile, pins.ToArray()); } catch { }
            foreach (var x in recent.Concat(mine)) x.Pinned = pins.Contains(x.Path);
            if (d.Pinned && !recent.Any(r => r.Path.Equals(d.Path, StringComparison.OrdinalIgnoreCase))) recent.Add(d);
            if (mainScroll.Content == catContent) RenderCategory(); else Render();
        }
        void Launch(string arg)
        {
            try { Process.Start(new ProcessStartInfo(Soffice, arg) { UseShellExecute = false }); }
            catch (Exception ex) { Alert(T("Could not start LibreOffice:") + "\n" + ex.Message); }
        }
        void OpenDoc(string p)
        {
            if (!File.Exists(p)) { Alert(T("This file has been moved or deleted:") + "\n" + p); return; }
            if (p.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); return; }
            Launch("\"" + p + "\"");
        }
        void OpenDialog()
        {
            var dlg = new OpenFileDialog
            {
                Title = T("Open"), Multiselect = true,
                Filter = T("All documents") + "|*.docx;*.doc;*.odt;*.rtf;*.txt;*.xlsx;*.xls;*.xlsm;*.ods;*.csv;*.pptx;*.ppt;*.odp;*.odg|" +
                         T("Text documents") + "|*.docx;*.doc;*.odt;*.rtf|" + T("Spreadsheets") + "|*.xlsx;*.xls;*.xlsm;*.ods;*.csv|" +
                         T("Presentations") + "|*.pptx;*.ppt;*.odp|" + T("Drawings") + "|*.odg|" + T("All files") + "|*.*"
            };
            if (dlg.ShowDialog(this) == true) foreach (var f in dlg.FileNames) OpenDoc(f);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LOHome.Core;

/// <summary>
/// Translations: English and Spanish, following the language LibreOffice shows (moved from the WPF app's Lang).
/// The Spanish table is copied as-is from app/364LibreOffice.cs; keep the two in step until that app is retired.
/// </summary>
public static class Lang
{
    /// <summary>"en" or "es".</summary>
    public static string Code { get; private set; } = "en";

    /// <summary>Culture for dates and times ("Today, 9:41 AM", weekday names).</summary>
    public static CultureInfo Culture { get; private set; } = CultureInfo.CurrentCulture;

    /// <summary>Every Spanish string, keyed by its English text (for tests and tools).</summary>
    public static IReadOnlyDictionary<string, string> Spanish => Es;

    static readonly Dictionary<string, string> Es = new()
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

    /// <summary>
    /// Strings the WPF app never needed: the macOS and Linux wording (Trash, Finder, "Follow macOS")
    /// and the new app's own messages. Kept apart so <see cref="Spanish"/> stays the WPF table entry for entry.
    /// </summary>
    public static IReadOnlyDictionary<string, string> SpanishExtra => EsExtra;

    static readonly Dictionary<string, string> EsExtra = new()
    {
        {"\"{0}\" will be moved to the Trash. You can restore it from there later.","\"{0}\" se moverá a la Papelera. Puedes restaurarlo desde allí más tarde."},
        {"Moved to the Trash:","Se movió a la Papelera:"},
        {"Browse your files","Explorar archivos"},
        {"Show in Finder","Mostrar en Finder"},{"Get Info","Obtener información"},
        {"Follow macOS","Igual que macOS"},{"Follow the system","Igual que el sistema"},
        {" (follows macOS)"," (igual que macOS)"},{" (follows the system)"," (igual que el sistema)"},
        {"macOS language settings","Configuración de idioma de macOS"},
        {"To change it, change the macOS language, or pick a language in LibreOffice settings under Language Settings › Languages.",
         "Para cambiarlo, cambia el idioma de macOS o elige un idioma en la configuración de LibreOffice, en Configuración de idioma › Idiomas."},
        {"To change it, change your system's language, or pick a language in LibreOffice settings under Language Settings › Languages.",
         "Para cambiarlo, cambia el idioma del sistema o elige un idioma en la configuración de LibreOffice, en Configuración de idioma › Idiomas."},
        {"LibreOffice checks for updates by itself and tells you when a new version is ready.",
         "LibreOffice busca actualizaciones por sí mismo y te avisa cuando hay una versión nueva."},
        {"LibreOffice is updated with the rest of your system, through your system's software updates.",
         "LibreOffice se actualiza con el resto del sistema, desde las actualizaciones de software del sistema."},
        {"Couldn't open this:","No se pudo abrir:"},
        // Updates of 364 LibreOffice itself (Core/AppUpdate.cs)
        {"364 LibreOffice {0} is available.","Ya está disponible 364 LibreOffice {0}."},
        {"The last try to install it didn't work.","El último intento de instalarlo no funcionó."},
        {"It will be installed when you close 364 LibreOffice.","Se instalará cuando cierres 364 LibreOffice."},
        {"Update now","Actualizar ahora"},{"What's new","Novedades"},{"Later","Más tarde"},
        {"Close all LibreOffice windows first, then click Update now again.","Primero cierra todas las ventanas de LibreOffice y luego vuelve a hacer clic en Actualizar ahora."},
        {"Downloading the update...","Descargando la actualización..."},
        {"The update couldn't be downloaded. Check your internet connection and try again.","No se pudo descargar la actualización. Revisa tu conexión a internet y vuelve a intentarlo."},
        {"Installing the update. 364 LibreOffice will open again in a moment.","Instalando la actualización. 364 LibreOffice se abrirá de nuevo en un momento."},
        {"364 LibreOffice was updated to {0}.","364 LibreOffice se actualizó a la versión {0}."},
        {"The 364 LibreOffice update couldn't be installed. You can try again from Settings.","No se pudo instalar la actualización de 364 LibreOffice. Puedes volver a intentarlo desde Configuración."},
        {"364 LibreOffice checks GitHub for a new version once a day.","364 LibreOffice busca una versión nueva en GitHub una vez al día."},
        {"Install new versions by themselves when I close 364 LibreOffice","Instalar las versiones nuevas automáticamente al cerrar 364 LibreOffice"},
        {"Checking for updates...","Buscando actualizaciones..."},
        {"Version {0} is available, but the last try to install it didn't work.","La versión {0} está disponible, pero el último intento de instalarla no funcionó."},
        {"Version {0} is available.","La versión {0} está disponible."},
        {"Couldn't reach GitHub. It will be tried again later.","No se pudo conectar con GitHub. Se volverá a intentar más tarde."},
        {"You have the latest version.","Tienes la versión más reciente."},
        {"Check for 364 LibreOffice updates","Buscar actualizaciones de 364 LibreOffice"},
    };

    public static string T(string en) =>
        Code == "es" && (Es.TryGetValue(en, out var s) || EsExtra.TryGetValue(en, out s)) ? s : en;

    /// <summary>
    /// The language LibreOffice actually shows: its own UI setting, else the system's display language,
    /// as long as that language is installed in LibreOffice; otherwise English. Only Spanish is translated.
    /// </summary>
    /// <param name="loUiLocale">LibreOffice's UILocale setting; empty means "follow the system".</param>
    /// <param name="systemUiCulture">The system's display language, such as "es-MX".</param>
    /// <param name="installed">LibreOffice's installed languages, such as "en-US" and "es".</param>
    public static string Detect(string loUiLocale, string systemUiCulture, IEnumerable<string> installed)
    {
        var want = string.IsNullOrEmpty(loUiLocale) ? systemUiCulture : loUiLocale;
        var primary = want.Split('-')[0].ToLowerInvariant();
        bool isInstalled = installed.Any(l => l.Equals(want, StringComparison.OrdinalIgnoreCase)
                                            || l.Split('-')[0].Equals(primary, StringComparison.OrdinalIgnoreCase));
        return isInstalled && primary == "es" ? "es" : "en";
    }

    /// <summary>Detects the language on this computer. LOHOME_TEST_LANG=en|es (testing only) overrides it.</summary>
    public static void Init(LoProfile profile, string? soffice) =>
        Set(Detect(profile.UiLocale(), CultureInfo.CurrentUICulture.Name, LibreOffice.InstalledLangs(soffice)),
            Environment.GetEnvironmentVariable("LOHOME_TEST_LANG"));

    /// <summary>Sets the language, and a culture for dates that matches it.</summary>
    public static void Set(string code, string? forced = null)
    {
        Code = code;
        if (forced is "es" or "en") Code = forced;
        var culture = CultureInfo.CurrentCulture;
        if (Code == "es" && !culture.Name.StartsWith("es")) culture = new CultureInfo("es-MX");
        if (forced == "en") culture = new CultureInfo("en-US");
        if (Code == "en" && !culture.Name.StartsWith("en")) culture = new CultureInfo("en-US");
        Culture = culture;
    }

    /// <summary>A language's own name, capitalized ("Español", "English (United States)").</summary>
    public static string Name(string code)
    {
        try { var n = new CultureInfo(code).NativeName; return char.ToUpper(n[0]) + n[1..]; }
        catch (CultureNotFoundException) { return code; }
    }
}

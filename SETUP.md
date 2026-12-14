# Setting up 364 LibreOffice on a computer

This guide is for the person doing the setup. The person who uses the computer afterwards doesn't need to read anything: they open **364 LibreOffice** from the desktop and work as they would in Microsoft 365.

Setup takes about two minutes. Run it once for each Windows account that will use LibreOffice.

## What you need

| | |
|---|---|
| **Windows** | Windows 10 or 11 |
| **LibreOffice** | 7.6 or newer. If it isn't installed, setup offers to install it for you (free, through Windows Package Manager). |
| **Administrator rights** | Only for automatic updates. Windows asks once. Everything else is installed for the current user. |
| **Internet** | Only to install LibreOffice or to update it. |

Nothing else is needed: the 364 LibreOffice app is built on the computer from its source code, using the .NET Framework that comes with Windows.

## Install

1. **Get the files.** Download the project as a ZIP from GitHub (**Code → Download ZIP**).
   Before you open it, right-click the ZIP, choose **Properties**, tick **Unblock** and press **OK**. Windows marks downloaded files, and unblocking stops it from asking about every script.
2. **Unzip it** anywhere, for example to the Desktop. You can delete the folder after setup.
3. **Double-click `Install.cmd`.**
   If Windows shows *"Windows protected your PC"*, choose **More info → Run anyway**. The window that opens shows each step as it happens.
4. **Close LibreOffice if setup asks you to.** It waits until every LibreOffice window is closed, because LibreOffice saves its settings when it closes and would undo the changes.
5. **Choose Yes** when Windows asks for permission. This turns on automatic updates. If you choose No, everything else still works; run `Install.cmd` again later to turn updates on.
6. When the window says **Done**, press Enter. Open **364 LibreOffice** from the desktop.

Running `Install.cmd` again is safe. Use it to repair a setup, or after copying a newer version of these files.

### Options

Run them from a Command Prompt in the project folder:

| Command | What it does |
|---|---|
| `Install.cmd -NoAutoUpdate` | Skips automatic updates, so no administrator prompt |
| `Install.cmd -NoShortcuts` | Doesn't add the desktop and Start menu shortcuts |
| `Uninstall.cmd` | Removes 364 LibreOffice (see below) |
| `Uninstall.cmd -RemoveAutoUpdate` | Also turns automatic updates off |

## What setup changes

| Where | What |
|---|---|
| LibreOffice, for this user | Installs the **364 LibreOffice** extension: the Tabbed ribbon in Writer, Calc, Impress and Draw, Office keyboard shortcuts, Office icon style, `.docx` / `.xlsx` / `.pptx` as the default file types with their Office names in Save As, AutoSave every minute, Excel formula syntax, and fewer first-run prompts |
| LibreOffice, for this user | Adds two templates so new documents and presentations start like Office (Calibri 11, Office spacing and margins), and makes Calibri 11 the font of new workbooks and Calibri the font of new drawings |
| LibreOffice, for this user | Adds a small macro that opens **Save As** in the right folder of `Documents\Office Files` for each app |
| LibreOffice settings file | Removes any older values this user saved for the settings above, so the new ones apply. A backup is kept next to it: `registrymodifications.xcu.bak-364libreoffice-<date>` |
| `Documents\Office Files` | Creates `Documents`, `Workbooks`, `Presentations` and `Drawings` |
| `%LOCALAPPDATA%\Programs\364 LibreOffice` | The 364 LibreOffice app |
| Desktop and Start menu | **364 LibreOffice** and **364 LibreOffice Settings** shortcuts |
| `C:\ProgramData\LibreOfficeAutoUpdate` and Task Scheduler | The updater and the **LibreOffice Auto Update** task (only with administrator permission) |

Setup never moves, changes or deletes documents.

## Automatic updates

A scheduled task runs every day at 12:30, and 10 minutes after the computer starts. It asks Windows Package Manager for a newer LibreOffice and installs it silently. If LibreOffice is open, it waits for the next run, so nobody loses work.

What happened on each run is written to `C:\ProgramData\LibreOfficeAutoUpdate\update.log`, and the latest line is shown in **364 LibreOffice → Settings → Updates**, which also has a **Check now** button.

LibreOffice's own update check is turned off, so the user never sees an update prompt.

## Language

The 364 LibreOffice app and LibreOffice follow the Windows display language. Change it in Windows (**Settings → Time & language → Language & region**) and both switch the next time they open.

The app has English and Spanish built in. LibreOffice has every language, but its Windows installer only adds some of them. To add one, for example Spanish:

1. Download the LibreOffice installer for **the same version** that is installed, from [libreoffice.org/download](https://www.libreoffice.org/download/download-libreoffice/). Older versions are in the [download archive](https://downloadarchive.documentfoundation.org/libreoffice/old/).
2. Run it and choose **Modify**.
3. Open **Additional user interface languages**, choose the language, and finish the installer.
4. In LibreOffice, check that **Tools → Options → Language Settings → Languages → User interface** is set to **Default**, so it follows Windows.

When LibreOffice runs in Spanish, it uses the shortcuts of Spanish Microsoft Office (Ctrl+N bold, Ctrl+K italic, Ctrl+G save), and the app's Settings page shows those.

## Uninstall

Double-click `Uninstall.cmd`. It removes the extension, the templates, the macro, the app and its shortcuts. LibreOffice goes back to its own look, shortcuts and file types.

It **keeps** every document and the `Documents\Office Files` folders. Automatic updates stay on unless you run `Uninstall.cmd -RemoveAutoUpdate`.

## Check that it works

`tests\run-tests.ps1` installs everything into a brand-new, throwaway LibreOffice profile and checks it from inside LibreOffice: every setting, the shortcuts, the Tabbed ribbon in all four apps, new documents in Calibri, the app's file list, running setup twice, and uninstalling. It doesn't change your own LibreOffice. It takes about three minutes and briefly opens LibreOffice windows.

```powershell
powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1
```

## Troubleshooting

| Problem | Fix |
|---|---|
| Setup keeps saying LibreOffice is open | LibreOffice can stay running in the system tray (Quickstarter). Right-click its tray icon and choose **Exit Quickstarter**, or sign out and back in. |
| Something looks wrong after setup | Close LibreOffice and run `Install.cmd` again. |
| LibreOffice still shows the old toolbars | Make sure every LibreOffice window was closed during setup, then run `Install.cmd` again. Or choose **View → User Interface → Tabbed** in LibreOffice. |
| No administrator account to approve updates | Run `Install.cmd -NoAutoUpdate`. LibreOffice still works; update it from libreoffice.org when needed. |
| Want the old LibreOffice settings back | Uninstall, then replace `%APPDATA%\LibreOffice\4\user\registrymodifications.xcu` with the backup setup made next to it (LibreOffice must be closed). |

<div align="center">

<img src="docs/assets/readme/logo.svg" alt="364 LibreOffice logo: 364 in white on a blue rounded square, over four bars in the Writer, Calc, Impress and Draw colors" width="112">

# 364 LibreOffice

**LibreOffice, set up to look and work like Microsoft 365.**<br>
One click turns a fresh LibreOffice into something a Word, Excel and PowerPoint user already knows: the ribbon, the shortcuts, the file types, AutoSave, and a Microsoft-365-style start screen.<br>
Windows · macOS · Linux · LibreOffice 7.6+ · PowerShell · Bash · C# / WPF · Python (UNO)

![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![macOS and Linux](https://img.shields.io/badge/macOS%20%7C%20Linux-LibreOffice%20setup-5B6270?logo=linux&logoColor=white)
![LibreOffice 7.6+](https://img.shields.io/badge/LibreOffice-7.6%2B-18A303?logo=libreoffice&logoColor=white)
![PowerShell 5.1](https://img.shields.io/badge/PowerShell-5.1-5391FE?logo=powershell&logoColor=white)
![C# WPF](https://img.shields.io/badge/C%23-WPF-512BD4?logo=dotnet&logoColor=white)
![Tests](https://img.shields.io/badge/tests-127%20passing-3A8F36)
![No admin needed](https://img.shields.io/badge/admin-only%20for%20auto%20updates-5B6270)
![Cost: free](https://img.shields.io/badge/cost-free-3A8F36)

**[Set it up](SETUP.md)** on a Windows, Mac or Linux computer in about two minutes

[Overview](#overview) · [Features](#features) · [Screens](#screens) · [How it works](#how-it-works) · [Shortcuts](#keyboard-shortcuts) · [Install](#install) · [Testing](#testing) · [Design notes](#design-notes-and-limitations) · [Roadmap](#roadmap)

</div>

<p align="center">
  <img src="docs/assets/readme/screens/home.png" alt="364 LibreOffice start screen in dark mode: a left rail with Home, Create, My files, Writer, Calc, Impress, Draw, Open and Settings; a greeting; cards to create a blank document, workbook, presentation or drawing; and a list of recent files with their folders and dates" width="100%">
</p>

---

## Overview

Someone who has used Microsoft Office for years sits down at a computer with LibreOffice. The buttons are in different places, Ctrl+D doesn't open the font dialog, files save as `.odt`, and nothing saves itself. They give up and ask for Office.

364 LibreOffice closes that gap. It doesn't change LibreOffice itself; it changes LibreOffice's settings and adds a start screen, all for the current Windows user and all reversible.

| | |
|---|---|
| **What it is** | A one-click setup for LibreOffice on Windows, plus a start screen app in the style of the Microsoft 365 app |
| **Who it's for** | Families, schools and small offices moving off Microsoft Office, and whoever sets up their computers |
| **Look** | The Tabbed ribbon in Writer, Calc, Impress and Draw, Office-style icons, no menu bar, no first-run tips |
| **Habits** | 88 Microsoft Office keyboard shortcuts, Office file types by default, AutoSave every minute, Calibri in new files |
| **Start screen** | Recent, pinned and all files, one page per app, file actions (share, rename, copy, PDF, delete) |
| **Upkeep** | LibreOffice updates itself daily, silently, only while it is closed |
| **Languages** | Follows the Windows language. English and Spanish in the app; every language LibreOffice has |
| **Tested** | 127 automated checks on a brand-new LibreOffice profile, from inside LibreOffice |

## Features

| Feature | Status |
|---|---|
| **Tabbed ribbon** in Writer, Calc, Impress and Draw from the first launch, with the menu bar hidden like Office | Done |
| **Office keyboard shortcuts**: Ctrl+D font, Ctrl+Shift+> bigger text, Ctrl+M indent, F12 Save As, Alt+= AutoSum, Ctrl+D duplicate slide, Alt+Q search commands, and more | Done |
| **Spanish Office shortcuts** when LibreOffice runs in Spanish (Ctrl+N bold, Ctrl+K italic, Ctrl+G save) | Done |
| **Office file types by default**: `.docx`, `.xlsx`, `.pptx`, named like Office in Save As ("Word Document (.docx)") | Done |
| **AutoSave** every minute, saving the document itself, in every app | Done |
| **Office-style new files**: Calibri 11, 1.08 line spacing, 8 pt after paragraphs and 1 inch margins in Writer; Calibri 11 in Calc; Calibri in Impress and Draw | Done |
| **Excel formula syntax** in Calc, no "Keep current format?" prompt, no tip of the day | Done |
| **Documents\Office Files**: Save As opens in Documents, Workbooks, Presentations or Drawings, depending on the app | Done |
| **364 LibreOffice app**: start screen with create cards, Recent, Pinned and My files, search, a page per app with a **+** button | Done |
| **File actions**: open, share (Windows share sheet), rename, make a copy, save a copy as PDF, delete to the Recycle Bin, pin, properties | Done |
| Files show **instantly** and update live as files are added or deleted | Done |
| Light and dark themes that follow Windows, themed dialogs | Done |
| **Automatic LibreOffice updates** through Windows Package Manager | Done |
| Settings page: theme, language, AutoSave, LibreOffice options, extensions, update status and a shortcut cheat sheet | Done |
| One-click uninstall that keeps every document | Done |
| Installer as a signed `.exe` instead of a script | Next |

## Screens

Real screenshots, taken by the test suite on a brand-new LibreOffice profile with sample files (`tests\run-tests.ps1 -UpdateReadmeScreens`).

<table>
  <tr>
    <td width="50%"><img src="docs/assets/readme/screens/libreoffice-writer.png" alt="LibreOffice Writer with the Tabbed ribbon: File, Home, Insert, Layout, References, Review, View tabs; Calibri 11 in the font box; a heading and a paragraph"></td>
    <td width="50%"><img src="docs/assets/readme/screens/libreoffice-calc.png" alt="LibreOffice Calc with the Tabbed ribbon and a small table of months, sales and costs with totals"></td>
  </tr>
  <tr>
    <td align="center"><b>Writer.</b> The ribbon, Calibri 11 and Office spacing from the first launch.</td>
    <td align="center"><b>Calc.</b> Excel formulas, Excel shortcuts, saves as .xlsx.</td>
  </tr>
  <tr>
    <td><img src="docs/assets/readme/screens/libreoffice-impress.png" alt="LibreOffice Impress with the Tabbed ribbon and a title slide reading Project kickoff"></td>
    <td><img src="docs/assets/readme/screens/libreoffice-draw.png" alt="LibreOffice Draw with the Tabbed ribbon and no menu bar"></td>
  </tr>
  <tr>
    <td align="center"><b>Impress.</b> Opens straight to a slide, no template picker.</td>
    <td align="center"><b>Draw.</b> Same ribbon, menu bar hidden like the others.</td>
  </tr>
  <tr>
    <td><img src="docs/assets/readme/screens/writer-files.png" alt="The Writer page of the 364 LibreOffice app: every Word document with its folder and date, and a blue plus button in the corner"></td>
    <td><img src="docs/assets/readme/screens/file-menu.png" alt="The file menu: Open, Share, Rename, Make a copy, Save a copy as PDF, Delete, Pin to list, Open file location, Copy path, Properties"></td>
  </tr>
  <tr>
    <td align="center"><b>A page per app.</b> Every document of that type, and <b>+</b> to start a new one.</td>
    <td align="center"><b>File actions.</b> Right-click a file or press <b>⋯</b>.</td>
  </tr>
</table>

<details>
<summary><b>More screens</b>: settings, the delete dialog and Spanish</summary>

<br>

<img src="docs/assets/readme/screens/settings.png" alt="Settings: appearance, language, AutoSave, LibreOffice options and extensions, Office Files folders, automatic updates with a Check now button, and keyboard shortcuts">

<img src="docs/assets/readme/screens/delete-dialog.png" alt="Delete this file? dialog in the app's dark theme with a red Delete button and Cancel" width="480">

<img src="docs/assets/readme/screens/home-spanish.png" alt="The start screen in Spanish: Buenas tardes, Crear nuevo, Recientes">

</details>

## How it works

364 LibreOffice is four small parts. The installer puts them in place for one Windows user; nothing in `Program Files` changes.

```mermaid
flowchart LR
    subgraph Setup["Install.cmd → scripts/install.ps1"]
        FIND["Find LibreOffice<br/>(or install it with winget)"]
        CLEAN["Clear old values<br/>for managed settings"]
        OXT["Zip extension/ → .oxt<br/>unopkg add"]
        COPY["Copy templates<br/>and the macro"]
        BUILD["Compile the app<br/>with csc.exe"]
        TASK["Scheduled task<br/>(admin, optional)"]
    end

    subgraph LO["LibreOffice user profile"]
        EXT["364 LibreOffice extension<br/>ribbon · shortcuts · file types<br/>AutoSave · filter names"]
        TPL["Calibri templates<br/>(Writer, Impress)"]
        MAC["OfficeFolders.py<br/>OnNew / OnLoad"]
    end

    APP["364 LibreOffice app<br/>(WPF)"]
    UPD["update.ps1 as SYSTEM<br/>winget upgrade"]
    FILES[("Documents\Office Files")]

    FIND --> CLEAN --> OXT --> EXT
    COPY --> TPL
    COPY --> MAC
    BUILD --> APP
    TASK --> UPD
    MAC -- "sets the Save As folder" --> FILES
    APP -- "lists and opens" --> FILES
    APP -- "starts" --> LO
    UPD -- "only while LibreOffice is closed" --> LO
```

### 1. The extension: settings, not code

Everything LibreOffice-side is plain configuration in [`extension/`](extension): `.xcu` files that LibreOffice merges into its own settings. Removing the extension removes every change.

| File | What it sets |
|---|---|
| `ToolbarMode.xcu` | Tabbed ribbon in all four apps; Draw's menu bar hidden to match |
| `Accelerators.xcu` | 88 Office shortcuts, global and per app, with Spanish variants where Spanish Office differs |
| `Setup.xcu` | `.docx` / `.xlsx` / `.pptx` as default formats, and the Writer and Impress templates as defaults for new files |
| `CalcWindowState.xcu` | Hides Calc's Formatting toolbar, which repeats the ribbon |
| `VCL.xcu` | Calibri as LibreOffice's default font, so spreadsheets, drawings and other new files start in it |
| `FilterNames.xcu` | "Word Document (.docx)" instead of "Word 2007–365", in English and Spanish |
| `Recovery.xcu` | AutoSave every minute, saving the document itself |
| `Common.xcu`, `Writer.xcu`, `Impress.xcu`, `Calc.xcu`, `Jobs.xcu` | Icons, rulers, prompts, Excel formula syntax, LibreOffice's own update check off |
| `Events.xcu` | Runs `OfficeFolders.py` when a document is created or opened (Save As folder, and Calibri 11 in new workbooks) |

### 2. Settings already saved win, so setup clears them

LibreOffice keeps the user's own choices in `registrymodifications.xcu`, and those beat any extension. Someone who once switched to the Standard toolbar would never see the ribbon. Setup backs the file up and removes saved values only for the settings it manages, listed in [`scripts/common.ps1`](scripts/common.ps1).

### 3. The app

[`app/364LibreOffice.cs`](app/364LibreOffice.cs) is a single-file WPF app, compiled on the target computer by the C# compiler that ships with Windows' .NET Framework. No SDK, no runtime download, nothing to sign.

```mermaid
sequenceDiagram
    participant U as User
    participant A as 364 LibreOffice
    participant C as filecache.tsv
    participant W as Background scan
    participant FS as Documents, Desktop,<br/>Downloads, OneDrive

    U->>A: open
    A->>C: read last list
    C-->>A: files on screen (≈0.4 s)
    A->>W: refresh
    W->>FS: walk folders, read Recent .lnk files
    W-->>A: new list (≈50 ms)
    A->>C: save if changed
    FS-->>A: FileSystemWatcher: file added, renamed or deleted
    A->>W: refresh (debounced 300 ms)
```

Recent files come from Windows' Recent folder and LibreOffice's own history. The `.lnk` shortcuts are parsed directly (the MS-SHLLINK format) instead of through Windows Script Host, which took 15 seconds for 600 shortcuts and now takes under 100 ms.

### 4. Updates

[`autoupdate/update.ps1`](autoupdate/update.ps1) runs as SYSTEM from a scheduled task, daily and after start-up. It skips the run if LibreOffice is open, then runs `winget upgrade` for LibreOffice and writes one line to a log the app shows in Settings.

## Keyboard shortcuts

The ones Office users reach for first. The full list is in [`extension/Accelerators.xcu`](extension/Accelerators.xcu) and on the app's Settings page.

| Shortcut | Word / Writer | Excel / Calc | PowerPoint / Impress |
|---|---|---|---|
| Ctrl+D | Font dialog | Fill down | Duplicate slide |
| Ctrl+R | Align right | Fill right | Align right |
| Ctrl+Shift+> / < | Bigger / smaller text | | Bigger / smaller text |
| Ctrl+M / Ctrl+Shift+M | Indent / outdent | | |
| Ctrl+1 / 2 / 5 | Line spacing 1 / 2 / 1.5 | | |
| Alt+= | | AutoSum | |
| Shift+F11 | | New sheet | |
| Ctrl+9 / Ctrl+0 | | Hide rows / columns | |
| Ctrl+G / Ctrl+Shift+G | | | Group / ungroup |
| F12 / Shift+F12 / Ctrl+F12 | Save As / Save / Open | Save As / Save / Open | Save As / Save / Open |
| Alt+Q | Search commands, like "Tell me" | Search commands | Search commands |
| Ctrl+Alt+M | New comment | New comment | New comment |

## Install

1. Download this repository as a ZIP and unblock it (right-click → Properties → Unblock).
2. Unzip it and double-click **`Install.cmd`**.
3. Close LibreOffice if asked, and choose **Yes** when Windows asks for permission for automatic updates.

The full guide, with what each step changes, options, languages and troubleshooting, is in **[SETUP.md](SETUP.md)**. To remove everything except your documents, double-click **`Uninstall.cmd`**.

On **macOS** double-click **`Install.command`**; on **Linux** run `./Install.command` in a terminal. They make the same LibreOffice changes and add the same start screen app (from the release ZIP); automatic updates are Windows-only ([details](SETUP.md#macos-and-linux)).

## Testing

```powershell
powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1
```

On macOS and Linux, `bash tests/run-tests.sh` runs the same checks except the app's (on macOS from inside LibreOffice, the only place macOS lets LibreOffice's Python run).

The suite installs into a **brand-new, throwaway LibreOffice profile** and folders under `tests\out`, so it never touches your own setup. It runs in about three minutes and briefly opens LibreOffice windows.

- **Static:** every PowerShell script parses, every `.xcu` is valid XML and listed in the manifest, the Python compiles, every template is referenced.
- **Inside LibreOffice:** a private, hidden LibreOffice reads back 46 settings through UNO: the ribbon per app, default formats, AutoSave, filter names in English and Spanish, ten shortcuts across the apps, the macro events, and that a new document really is Calibri 11 with 8 pt after paragraphs.
- **On screen:** Writer, Calc, Impress and Draw open visibly, and the layout manager confirms the menu bar and classic toolbars are hidden. These are the screenshots above. Switching between all four apps is then repeated twice more as fast as possible, because the crashes it found came and went.
- **Twice:** setup runs a second time and every setting is checked again.
- **The app:** it is built and started on sample files, which must appear within 3 seconds; a file added or deleted while it is open must appear or disappear by itself.
- **Uninstall:** the extension, app, shortcuts and templates are gone, and the documents are kept.

## Project layout

```text
364-LibreOffice/
├── Install.cmd / Uninstall.cmd   # double-click entry points (Windows)
├── Install.command / Uninstall.command  # the same for macOS and Linux
├── SETUP.md                      # the setup guide
├── extension/                    # the LibreOffice extension, as source (.xcu files + manifest)
├── templates/                    # Calibri templates for Writer and Impress
├── macros/OfficeFolders.py       # points Save As at Documents\Office Files
├── app/                          # the 364 LibreOffice app: one C# file and its icon
├── autoupdate/                   # update.ps1 and the scheduled-task setup
├── scripts/                      # install.ps1, uninstall.ps1, common.ps1; install.sh, uninstall.sh, common.sh, lo364.pl
├── tests/                        # run-tests.ps1 and run-tests.sh, checks inside LibreOffice, screenshots
├── tools/make_templates.py       # rebuilds the templates
└── docs/assets/readme/           # logo and screenshots used here
```

## Design notes and limitations

Choices made on purpose, and what's left:

- **Configure, don't fork.** Everything LibreOffice-side is configuration in an extension, so LibreOffice keeps updating normally and the change is fully reversible. The cost: LibreOffice's ribbon is close to Office's but not identical, and some Office features have no LibreOffice equivalent.
- **Microsoft's icons aren't used.** They are Microsoft's artwork. Colibre, LibreOffice's Office-style icon set, is the closest legal match, and the app uses the Segoe Fluent icons that ship with Windows.
- **Draw needed one extra setting.** LibreOffice's own Tabbed layout for Draw keeps the menu bar, unlike Writer, Calc and Impress. The extension turns it off for Draw too.
- **No macro on window focus.** The Save As folder macro first ran on `OnFocus` as well, so switching windows switched folders. With the Tabbed ribbon, that made LibreOffice crash when one document closed and another opened. The visual test found it, and bisecting showed `OnFocus` plus the ribbon was the cause. The macro now runs only when a document is created or opened, so with two different apps open, Save As uses the folder of the one opened last.
- **The app is built on the target computer.** Shipping source and compiling it with Windows' own C# compiler avoids an unsigned `.exe` download and SmartScreen warnings. The cost is C# 5 syntax, the newest the built-in compiler supports.
- **Clearing saved settings is opinionated.** If the user picked the Standard toolbar before, setup puts the ribbon back. A backup of the settings file is kept.
- **No Calc template.** A default Calc template together with the Tabbed ribbon made LibreOffice crash now and then while creating a new spreadsheet. The tests isolated it step by step: the ribbon alone, or the template alone, never crashed. Calc now gets Calibri from LibreOffice's default-font setting, and the Office Files macro sets 11 pt when a new workbook opens.
- **Calibri, not Aptos.** Microsoft 365 switched its default font to Aptos in 2024, but Aptos only comes with Microsoft 365 and can't be shipped here. Calibri, the Office default before that, is part of Windows.
- **One app for three systems.** The start screen is being rebuilt with Avalonia, which draws every pixel itself, so it looks the same on Windows, macOS and Linux ([plan](docs/plans/cross-platform-home-screen.md)). Until that version is confirmed on a real Windows PC, Windows setup keeps compiling the original WPF app; `Install.cmd -NewApp` (with the release ZIP) installs the new one to try it. Automatic updates stay Windows-only.
- **No OneNote.** LibreOffice has no OneNote equivalent and can't open `.one` files. Visio files open in Draw but can't be saved back as Visio.
- **"Share" depends on Windows.** It opens the Windows share sheet, which offers what Windows offers on that computer.

## Roadmap

| Done | Next | Later |
|---|---|---|
| Extension, templates, folder macro, app with file actions, live file list, themes, English and Spanish, automatic updates, installer, uninstaller, end-to-end tests | A signed installer `.exe`, more app languages, Excel's Ctrl+Shift+L filter shortcut | Optional cloud folder shortcuts, a per-machine install for every user |

## Acknowledgements

Built on [LibreOffice](https://www.libreoffice.org/) by The Document Foundation. Microsoft, Microsoft 365, Word, Excel, PowerPoint, OneNote and Visio are trademarks of Microsoft Corporation. 364 LibreOffice is not affiliated with or endorsed by Microsoft or The Document Foundation; it only changes LibreOffice's settings to feel familiar to Office users.

## License

Not chosen yet.

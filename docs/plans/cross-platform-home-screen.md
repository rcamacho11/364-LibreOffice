# Plan: one 364 LibreOffice home screen for Windows, macOS and Linux

Status: **milestones 1–7 and 9 done; 8 written, not yet run** (2026-12-13) · **Next: run CI, tag a release, then milestone 10 on a Windows PC** · Decided 2026-12-13 · Follows issue #1 (macOS and Linux setup)

Where we left off (2026-12-13):
- **Done and tested on this Mac:** milestones 1–7 and 9 (macOS). 147 tests in `dotnet test app/tests` (one is opt-in: `LOHOME_TEST_TRASH=1` really uses the Trash). The macOS end-to-end suite `tests/run-tests.sh` passed 144 of 144, including the new app checks.
- **Written but not run:** the GitHub Actions workflow (milestone 8, `.github/workflows/app.yml`) runs on the first push of the branch. Linux and Windows code compiles here (`dotnet build -r linux-x64 / win-x64`) but has never run on those systems: Docker wasn't running, and there is no Windows PC here.
- **Windows keeps the WPF app by default.** `install.ps1` installs the new app only with `-NewApp` (from a release ZIP), until milestone 10.
- **Nothing is committed yet:** everything sits uncommitted on branch `macos-linux-install`.
- **Next:** push the branch and fix whatever CI finds; tag `v2.0.0` to get the first release ZIP with `app/bin/`; on a Windows PC run `Install.cmd -NewApp` and `tests/run-tests.ps1`, compare the screenshots, then do milestone 10.

## Why

The home screen (`app/364LibreOffice.cs`) is a WPF app, and WPF only runs on Windows. After issue #1, macOS and Linux get every LibreOffice change but no home screen; Mac users only see LibreOffice's own Start Center. The goal is **one app that runs on all three**, and it must be **reliable, quick and cross-platform**.

## Decision: C# with Avalonia, built with Native AOT

These options were weighed:

| Option | Verdict |
|---|---|
| Native SwiftUI (Mac only) | Rejected: it would leave three separate apps to maintain |
| Tauri (web UI in a native window) | Lighter (about 3–10 MB) and the UI is fast to write, but it renders with three different system web engines (WebView2, WKWebView, WebKitGTK). WebKitGTK varies by Linux distro and is a known source of glitches. Almost a full rewrite. |
| **Avalonia** | **Chosen.** It draws everything itself with Skia, so it looks and behaves the same on every OS and doesn't depend on what is installed. Same language as today's app, so the file logic, pins, search and translations can be carried over. About 40–70 MB, or about 15–30 MB trimmed. Starts well under a second with Native AOT. |

**What we accept:** the app is built ahead of time per OS (GitHub Actions), and setup copies the finished app. It is no longer compiled on the user's computer. An unsigned Mac app shows an "unidentified developer" warning the first time it opens, unless the app is signed and notarized (Apple Developer account, $99/year).

## What the app must do (parity with the WPF app 1.5)

Everything below exists today in `app/364LibreOffice.cs`, and the new app keeps all of it.

- **Layout:** a left rail with Home, Create, My files, then Writer, Calc, Impress and Draw (colored tiles), then Open and Settings. Window 1320×860, minimum 900×600.
- **Home page:**
  - A search box (Alt+Q / Ctrl+F; Esc clears it; Enter opens the first match).
  - A greeting by time of day.
  - **Create new** cards: Document, Workbook, Presentation, Drawing, Open.
  - Tabs **Recent / Pinned / My files**, with list columns Name, Location, Modified ("Today, …", "Yesterday, …").
- **Category pages (Writer, Calc, Impress, Draw):** a title, that app's files, and a round **+** button that makes a new file.
- **File sources:**
  - Recent: LibreOffice's PickList in `registrymodifications.xcu`, plus the OS's own recent files (the Windows Recent folder today).
  - My files: a scan of Documents, Desktop, Downloads and OneDrive.
  - The list shows instantly from a cache (`filecache.tsv`), refreshes in the background, and updates live through folder watchers.
  - File types: `.docx .doc .odt .rtf .txt .xlsx .xls .xlsm .ods .csv .pptx .ppt .odp .odg .pdf`.
- **File actions** (right-click and "…" menu):
  - Open, Pin/Unpin, Share, Rename, Make a copy, Save a copy as PDF (headless `soffice --convert-to pdf`), Delete to Trash/Recycle Bin, Open file location, Copy path, Properties.
  - Refuse while the file is open in LibreOffice.
- **Settings page:** Appearance (system, light or dark), Language (follows LibreOffice), Where your files are saved (Open Office Files), Updates (on Windows: the last check and **Check now**), Keyboard shortcuts, AutoSave, Add-ons, Classic start screen, LibreOffice version.
- **Languages:** English and Spanish built in (the `Lang` table), following the LibreOffice UI language. Spanish uses the Spanish Office shortcut names.
- **Keyboard:** Ctrl+N new file (for the current category), Ctrl+O open, Alt+Q / Ctrl+F search. On macOS, ⌘ replaces Ctrl.
- **Themed dialogs and toasts** instead of system message boxes.
- **Test hooks kept:** `LOHOME_DEMO_ROOT`, `LOHOME_TEST_TIMING`, `LOHOME_TEST_LANG`, `LOHOME_TEST_MENU`, `LOHOME_TEST_DIALOG`, and the `--show=` / `--settings` arguments. `tests/run-tests.ps1` relies on them.
- **New test hooks:** `LOHOME_TEST_THEME=dark|light` (a theme without touching settings.txt) and `LOHOME_TEST_SNAPSHOT=<file.png>` (draws the window into a PNG and quits; the same pixels on every OS, with no screen-recording permission needed).

## Look: identical to the Windows app

**Requirement (user, 2026-12-13):** the new app must look the same as the WPF app on every OS. The reference images are the screenshots in `docs/assets/readme/screens/` (`home.png`, `writer-files.png`, `file-menu.png`, `delete-dialog.png`, `settings.png`, `home-spanish.png`). Avalonia draws every pixel itself, so this is achievable. The only differences are the ones listed under *Unavoidable differences*.

**Exact values, copied from `app/364LibreOffice.cs` (don't eyeball them):**

| | Dark | Light |
|---|---|---|
| Background | `#1F1F1F` | `#F5F5F5` |
| Rail (Panel) | `#181818` | `#EBEBEB` |
| Card | `#2B2B2B` | `#FFFFFF` |
| Card hover | `#353535` | `#F0F0F0` |
| Text / secondary text | `#FFFFFF` / `#ADADAD` | `#1A1A1A` / `#616161` |
| Lines | `#3A3A3A` | `#E0E0E0` |
| Accent (selected tab underline) | `#4CA0E0` | `#0F6CBD` |

The selected rail item uses Card, not Card hover (`SelectRail` in the WPF app).

App colors: Writer `#185ABD`, Calc `#107C41`, Impress `#C43E1C`, Draw `#7719AA`, PDF `#B30B00`, Open card `#5C5C5C`.

**Sizes (in WPF units, which Avalonia uses too):**
- Window: WPF's 1320×860 (minimum 900×600) counts its frame and title bar; the inside is 1304×821 (minimum 884×561), and that is what Avalonia's `Width`/`Height` set.
- Layout rounding is off, as in WPF, so fractional heights (an 11 pt label is 14.6 high) add up the same way.
- Rail: 90 wide, with a 1 px right border. Items have a 6 px corner radius; the colored app tiles are 32×32 with radius 7.
- Main column: 56 margin left and right, 22 top, maximum width 1240.
- Search box: 38 high, maximum 620 wide, radius 6.
- Greeting: 28 SemiBold. Section headers: 16 SemiBold.
- Create cards: 196 wide, padding 14, radius 8, icon tile 44×44 with radius 8.
- Tabs: 14 pt with a 2 px accent underline.
- List columns follow `RowGrid()`.
- The category page's **+** button: 60×60 circle with a drop shadow.

Copy the rest (list rows, menus, dialogs, toasts, settings sections) from the same code when each screen is built.

**Fonts and icons:**
- **Windows:** Segoe UI Variable and Segoe Fluent Icons, as today.
- **macOS and Linux:** Segoe can't be bundled, because its license doesn't allow it. Use **Selawik** instead: Microsoft's own open-source (OFL) stand-in for Segoe UI, with the same letter widths, bundled inside the app. That keeps text the same size and line breaks in the same places.
  - Selawik's line spacing is 1.2× the size, but Segoe's is 1.33×, so labels came out about 1 px shorter. `app/tools/make-ui-font.py` copies Segoe's spacing into the font. "Selawik" is a Reserved Font Name, so the changed copy is renamed **LOHomeSans** (`app/Assets/Fonts/README.md`).
- **Icons:** bundle **Fluent UI System Icons** (Microsoft, MIT) and use them on all three OSes. `app/tools/subset-icons.py` keeps only the icons the app uses (7 KB instead of 3 MB) and lists the Segoe glyph each one replaces. Fluent glyphs fill about 5/6 of their box, so they are drawn 1.2× the WPF size (`Icons.Scale`). They are the same design family as Segoe Fluent Icons, so every OS gets the same icons. Map each glyph used today (`` Home, `` Add, `` Folder, `` Document, `` Table, `` Slideshow, `` Edit, `` Open, `` Settings, `` Search, and so on) to its Fluent UI counterpart.

**Unavoidable differences (on purpose):**
- **Window title bar:** Windows keeps its dark title bar. On macOS, the content extends into the title bar in the same background color, and the red/yellow/green buttons stay, because people expect them. Linux uses the system's title bar.
- **Text rendering:** each OS smooths text slightly differently. This is not visible at normal viewing distance.
- **Keyboard hints:** "Alt+Q" reads "⌥Q", and Ctrl reads ⌘ on macOS.
- **Time formats:** times follow each OS's own locale data. Spanish on Windows shows "07:05 p. m.", and macOS shows "7:05 p.m.". (English matches: the narrow space macOS puts before AM/PM becomes a normal space, because the bundled font has no glyph for it.)

**How it is checked:** the test suites take the same screenshots as today (`--show=` and the `LOHOME_TEST_*` hooks, sample files from `LOHOME_DEMO_ROOT`, the same window size). Each screen is compared side by side with the WPF screenshot in light, dark and Spanish before its milestone counts as done.

## What differs per OS

Each of these sits behind a small `IPlatform` interface with one implementation per OS, so the UI code has no `if (Windows)` branches.

| | Windows | macOS | Linux |
|---|---|---|---|
| Find LibreOffice | Registry App Paths, then `Program Files` (today's `FindSoffice`) | `/Applications/LibreOffice.app/Contents/MacOS/soffice`, then `~/Applications` | `soffice` on `PATH`, `/usr/lib*/libreoffice/program` |
| Profile (PickList, language) | `%APPDATA%\LibreOffice\4` | `~/Library/Application Support/LibreOffice/4` | `~/.config/libreoffice/4` |
| App data (pins, cache, settings) | `%LOCALAPPDATA%\364 LibreOffice` (keep today's files) | `~/Library/Application Support/364 LibreOffice` | `~/.local/share/364 LibreOffice` |
| OS recent files | `%APPDATA%\Microsoft\Windows\Recent\*.lnk` | Skip at first (LibreOffice's PickList is enough) | `~/.local/share/recently-used.xbel` |
| Dark mode | Avalonia follows the system on all three (no code of ours) | Same | Same |
| Trash | Recycle Bin (`Microsoft.VisualBasic.FileIO`) | `NSFileManager trashItemAtURL` (ObjC interop, no prompt, "Put Back" works) | `gio trash`, else `kioclient`, else `trash-put` |
| Show in folder | `explorer /select,` | `open -R` ("Show in Finder") | freedesktop `FileManager1.ShowItems` over D-Bus, else `xdg-open` on the folder |
| Share | Windows share sheet (`ShellExecuteEx` verb `Windows.ModernShare`) | Left out of the menu for now | Left out |
| Properties | `ShellExecuteEx` verb `properties` | Finder's Get Info (`osascript`; macOS asks once to control Finder) | Left out |
| Language settings button | `ms-settings:regionlanguage` | System Settings › Language & Region | None (only "Choose in LibreOffice") |
| Updates section | winget, the update log, **Check now** | "LibreOffice checks for updates by itself" | "Updated with the rest of your system" |
| "Is LibreOffice open" | `soffice.bin` processes | `soffice` processes | `soffice.bin` processes |

These match the shell helpers from issue #1 (`scripts/common.sh`) so the two stay consistent.

## Project layout

```text
app/
├── 364LibreOffice.csproj        # net10.0, Avalonia 12, PublishAot=true
├── Program.cs / App.axaml       # startup, theme
├── Views/                       # MainWindow, HomePage, CategoryPage, SettingsPage, dialogs (AXAML)
├── ViewModels/                  # plain C#, no ReactiveUI (keeps AOT simple)
├── Core/                        # Doc, FileIndex (scan, cache, watchers), Pins, Settings, Lang, LibreOffice launcher
├── Platform/                    # IPlatform + WindowsPlatform, MacPlatform, LinuxPlatform
├── tests/                       # xUnit tests for Core (dotnet test app/tests)
├── Assets/Fonts/                # LOHomeSans (Selawik) and the Fluent icon subset, with licenses
└── tools/                       # scripts that rebuild the bundled fonts
```

Build output goes to `app/build/` and `app/publish/<rid>/` (git-ignored), because `app/bin/<os>/` holds the shipped apps. The WPF source `app/364LibreOffice.cs` stays in the same folder until milestone 10; the project leaves it out of the build.

`Core/` is the logic moved over from today's `364LibreOffice.cs`; only the UI is rewritten.

## Build and ship

- **GitHub Actions:** a `windows-latest`, `macos-latest` (arm64 + x64) and `ubuntu-latest` matrix runs `dotnet publish -c Release -r <rid> -p:PublishAot=true`. A tagged release attaches the outputs.
  - Windows: `364LibreOffice.exe`
  - macOS: `364 LibreOffice.app` (universal, via `lipo`)
  - Linux: `364libreoffice` and a `.desktop` file
- **Setup changes:**
  - **`install.ps1`:** copies the prebuilt exe instead of running `csc.exe`. The `Build-Home` step changes, and the desktop and Start menu shortcuts stay.
  - **`install.sh` on macOS:** copies `364 LibreOffice.app` to `~/Applications`, adds it to the Dock (optional), and removes the quarantine flag on our own copy.
  - **`install.sh` on Linux:** copies the binary to `~/.local/share/364 LibreOffice/` and writes `~/.local/share/applications/364-libreoffice.desktop`.
  - **Uninstall** removes all of these.
- **Where setup gets the binaries:** they are bundled in the release ZIP under `app/bin/<os>/`, so setup still works offline. Developers can also build locally with `dotnet publish`.

## Milestones

1. **Skeleton:** an Avalonia project that runs on the Mac, with the window, rail and theme. It uses the exact colors and sizes, bundled Selawik and Fluent UI icons, and AOT publish works on macOS. The rail must match `home.png` before going on. **Done 2026-12-13:** every rail item lines up with `home.png` to within 1 px (checked with `LOHOME_TEST_SNAPSHOT`); AOT publish for `osx-arm64` has no warnings, is about 36 MB, and draws its first frame in about 0.2 s. On the real Mac window (screenshot), the red/yellow/green buttons sit 8–19.5 px from the top of the 30 px title strip, and the rail starts at 30 px, so they don't overlap.
2. **Core moved over:** Doc, scanning, cache, watchers, pins, settings and `Lang` (English and Spanish), with unit tests (`dotnet test`). **Done 2026-12-13:**
   - `Core/`: `Doc` and `DocKind` (the four apps and their file types), `Paths` (case-insensitive except on Linux; `ShortFolder`), `Format` (Modified column, greeting), `AppData` (data folder, the old "LibreOfficeHome" migration on Windows, `LOHOME_DEMO_ROOT`, `LOHOME_TEST_TIMING`), `SettingsFile`, `Pins`, `FileCache`, `LoProfile` (PickList, UI language, AutoSave), `LibreOffice` (installed languages, "is it open"), `OsRecent` (Windows `.lnk`, Linux `recently-used.xbel`), `FileIndex` (scan, Recent merging, cache first, a background refresh 300 ms after the last change, watchers, search and tab filters).
   - `Lang` holds the WPF table, all 139 entries copied verbatim. Detection takes its inputs as arguments so it can be tested; `Program` runs it at startup, so the rail is already translated.
   - `IPlatform` gained `ProfileDir`, `FindSoffice()` and `FileSources()` per OS, because `Lang` and `FileIndex` need them now. Milestone 7 keeps Trash, Show in folder, Share and theme detection.
   - `FileIndex.Changed` fires on a background thread; the UI must move to its own thread (milestone 3).
   - Small fixes over the WPF code: `ShortFolder` no longer treats `/Users/meg` as inside `/Users/me`, and the scan skips macOS bundles (`.app`, `.photoslibrary`).
   - Tests: `app/tests` (xUnit), 72 tests, about 1 s. They include a live watcher test (add, delete and rename show within 3 s). Each project builds into its own `app/build/{bin,obj}/<project>/`.
3. **Home page:** search, greeting, Create cards, the Recent/Pinned/My files list, and launching LibreOffice. **Done 2026-12-13:**
   - `Views/HomePage.axaml(.cs)`: search box (hint, Esc clears, Enter opens the first match), greeting, the five Create cards, the tabs, the list header and rows (type tile, name, location, modified, a pin and "…" on hover, the path as tooltip), and the three empty-list messages.
   - `MainWindow` owns the `FileIndex`: it loads the cache, then starts the watchers and a refresh once the window opens, and again each time the window is activated. Rail: Home, Create, My files, Open. Keys: Alt+Q / Ctrl+F, Ctrl+N, Ctrl+O (⌥Q, ⌘F, ⌘N, ⌘O on macOS). `--show=mine|pinned` works.
   - Launching: `LibreOffice.Start` runs soffice directly (arguments passed as a list, so no quoting). PDFs open in the default app (`IPlatform.OpenWithDefaultApp`). Open uses Avalonia's file picker with the WPF filters. Errors show in the themed `Dialog.Alert`, which milestone 5 extends with Confirm.
   - Checked against `home.png` (dark) and `home-spanish.png` with `LOHOME_TEST_SNAPSHOT` and the 7 sample files. Every element sits at the same place, give or take 1 px (the snapshot has no Windows frame: +8 px across, +1 px down). Tried for real on the Mac: running soffice opens the file in Writer. The AOT build has no warnings and shows the list about 0.14 s after start (warm).
   - Fixed while testing: the pin was only clickable on the icon's lines (Avalonia hit-tests a TextBlock only where it draws), so a click often opened the file. It now has a transparent background, as in WPF.
   - Tests: the test project moved to xUnit v3 for `Avalonia.Headless.XUnit`. 8 headless UI tests drive the real page: typing, Esc and Enter, tabs, the pin, rows, cards, "…", Spanish labels. 3 more cover the shortcuts. 86 tests in all.
   - Bug fixes after review (2026-12-13), each with a test that fails without the fix:
     - **⌥Q on macOS:** the shortcut also typed "œ" into the search box it had just focused; that character is now dropped. Shortcuts live in `Views/Shortcuts.cs`.
     - **A crash in the background refresh:** an unexpected error while reading a source ended the app, because it ran on a timer thread. It is now caught and logged (`LOHOME_TEST_TIMING`), and the next change retries.
     - **Closing the window while files were changing could hang:** `FileIndex.Dispose` held a lock while stopping watchers whose handlers wait on that lock.
     - **Two scans at once** could finish in the wrong order and show the older list. Scans now run one at a time.
   - Left for later: the file menu ("…" and right-click) is milestone 5. The settings page is blank until milestone 6. (Category pages and Ctrl+N per page: done in milestone 4.) Reopening when LibreOffice's language changes goes with the settings page (milestone 6).
4. **Category pages and the + button.** **Done 2026-12-13:**
   - `Views/CategoryPage.axaml(.cs)` (WPF: `BuildCategoryPage`, `BuildFab`, `ShowCategory`, `RenderCategory`): the title (`DocKind.Title`), the same list header as Home, that kind's files from `FileIndex.OfKind` (newest first), and "Nothing here yet. Click + to create your first one." when there are none.
   - The round **+** button: 60×60, the app's color, tooltip `DocKind.NewLabel`, 36 from the right and 32 from the bottom, 0.88 opacity on hover. It starts `DocKind.Arg`. It floats over the page and doesn't scroll, as in WPF. The WPF drop shadow (blur 16, depth 3, 45 % black) is `BoxShadow="2.1 2.1 16 0 #73000000"`; its falloff matches `writer-files.png` pixel for pixel. The plus glyph is drawn at 26, not 24 × `Icons.Scale`, so its arms are 20 px across, as in the screenshot.
   - The category page has its own ScrollViewer and sits beside `MainScroll` in the main column; one of the two shows at a time. `MainWindow.CurrentKind` is the kind shown, or null elsewhere.
   - Ctrl+N / ⌘N makes the current page's kind, and a Writer file elsewhere. `--show=writer|calc|impress|draw` and the rail open the pages. A scan or a pin redraws whichever list is showing.
   - The file rows, their styles and `IFileActions` moved out of `HomePage` into `Views/FileRows.cs` and `Views/FileRows.axaml`, so both pages share them.
   - Checked with `LOHOME_TEST_SNAPSHOT` and the 7 sample files against `writer-files.png` in dark: the title, header, rows and + button sit at the same place, give or take 1 px (plus the usual frame offset). Light, Spanish (Calc, and Draw's empty page) and Impress look right too. The home page didn't move.
   - `MainWindow` has a second constructor for tests (pins, file sources, command line, and a `start` that records soffice arguments instead of running them).
   - Tests: `tests/CategoryPageTests.cs`, 7 headless tests on the real window: `--show=writer`, the + button (size, color, tooltip, shadow, place, click), Ctrl+N per page, rail switching and the empty message, opening a row and a file added on disk, pinning on a category page, and Spanish labels. 93 tests in all. The AOT build has no warnings.
5. **File actions,** with dialogs and toasts. **Done 2026-12-13:**
   - The file menu (`MainWindow.FileMenuItems`, themes in `Views/FileMenu.axaml`): Open, Share, Rename, Make a copy, Save a copy as PDF, Delete, Pin/Unpin, Open file location ("Show in Finder" on macOS), Copy path, Properties ("Get Info" on macOS). Share and Properties appear only where the OS has them. It opens under "…" (right-aligned) or at the pointer on right-click, and the row stays highlighted while it is open. Against `file-menu.png`, the place and width match, items are 31 apart and separators 15, as in WPF.
   - The work is in `Core/FileOps.cs` (rename checks, copy names, the headless PDF export with a private profile). Rename and Delete refuse a file open in LibreOffice. Toast: `MainWindow.Toast`, 4 seconds. Rename prompt: `Dialog.Prompt`. `LOHOME_TEST_MENU` and `LOHOME_TEST_DIALOG` work, and snapshots draw the menu (popups are drawn inside the window in snapshot mode). `delete-dialog.png` matches within 1–2 px.
   - Icon glyphs now get `LineHeight` = the WPF size, because a Segoe icon line is exactly its font size tall; without it, menu rows and section headers were 2 px taller.
   - Fixed: a second click on "…" soon after the first is a `DoubleTapped`, not a `Tapped`, and didn't open the menu.
   - `WindowDeps` lets tests give the window a fake OS layer, scripted dialogs and a stand-in soffice (`tests/Fakes.cs`). Tests: `FileActionsTests` (17).
6. **Settings page.** **Done 2026-12-13:** `Views/SettingsPage.axaml(.cs)`, all seven WPF sections. The theme switches live (WPF reopened its window). Text that names Windows says macOS, or "the system" on Linux. The LibreOffice version comes from the Info.plist on macOS and `soffice --version` on Linux, off the UI thread. Against `settings.png`, every line is within 1 px. The page is 890 wide at most; in WPF its width came from its longest wrapping text. The window reopens in the new language when LibreOffice's language changed while it was in the background. New Spanish strings are in `Lang.SpanishExtra`, so `Lang.Spanish` stays the WPF table. Tests: `SettingsPageTests` and `SettingsWindowTests` (16).
7. **Platform layer.** **Done 2026-12-13:** `Platform/WindowsPlatform.cs`, `MacPlatform.cs`, `LinuxPlatform.cs` (see the table above). P/Invoke uses `LibraryImport`, so AOT stays warning-free. The real macOS Trash call was tested (opt-in test). Windows and Linux compile but haven't run.
8. **CI builds** for all three OSes, plus release artifacts. **Written 2026-12-13, not yet run:** `.github/workflows/app.yml`.
   - Tests run on Windows, macOS and Ubuntu.
   - Native AOT builds: `win-x64`, `win-arm64`, `linux-x64` (Ubuntu 22.04 for an older glibc), `linux-arm64`, and a universal macOS app (`make-mac-app.sh --universal`). Each Linux and Mac build opens a window and snapshots it.
   - A `v*` tag makes a release ZIP with the project plus `app/bin/{windows,windows-arm64,macos,linux-x64,linux-arm64}`.
   - The universal app was built here: 54 MB, and its Intel half runs under Rosetta. `app/bin/` is git-ignored.
9. **Setup and uninstall** on all three OSes. **Done 2026-12-13 (macOS tested; Linux and Windows written):**
   - **macOS:** `install.sh` copies `app/bin/macos/364 LibreOffice.app` to `~/Applications`, removes the quarantine flag and registers it with Launch Services. Without a prebuilt app but with the .NET SDK (a developer's clone), it builds one with `make-mac-app.sh`. Otherwise it skips the app with a note. Not added to the Dock.
   - **Linux:** copies `app/bin/linux-<arch>/` to `~/.local/share/364 LibreOffice/app` and writes `~/.local/share/applications/364-libreoffice.desktop`. The binary keeps the name `364LibreOffice`.
   - **Both:** the install record gains `homeApp` and `desktopEntry`, which `uninstall.sh` removes after quitting the app. `--apps-dir` and `--no-shortcuts` (leave the app out) are new options.
   - **Windows:** `install.ps1` uses the prebuilt app only with `-NewApp`, or by itself once `app/364LibreOffice.cs` is gone (milestone 10). Until then it compiles the WPF app as before. `uninstall.ps1` needed no change.
   - **Tests:** `tests/run-tests.sh` installs the app into `tests/out/apps`. It checks that the files show within 3 s (1.3 s here), that files added and deleted while the app is open show up and disappear, and that uninstall removes it. `run-tests.ps1` works unchanged with either app.
   - Docs: README and SETUP now describe the app on macOS and Linux.
10. **Retire the WPF app** once Windows parity is confirmed on a real Windows PC. **Not started:** needs a Windows PC.
    - Run `Install.cmd -NewApp` from a release ZIP, then `tests/run-tests.ps1`, and compare its screenshots with `docs/assets/readme/screens/`.
    - Then delete `app/364LibreOffice.cs` and `Build-Home`, and refresh the README screenshots from the new app.

11. **Updates of 364 LibreOffice from GitHub.** **Written 2026-12-14 (tested here with a fake GitHub; not yet against a real release):**
    - `app/Core/AppUpdate.cs`: once a day `GET /repos/rcamacho11/364-LibreOffice/releases/latest`. A newer tag shows the update bar (`MainWindow.RenderUpdateBar`) and a section in Settings → Updates. The last result is kept in `settings.txt` (`updateLatest`, `updateLastCheck`, `updateAuto`, `updateFailed`), so the bar shows offline too.
    - **Automatic by default:** the ZIP downloads in the background and installs when the app quits (`desktop.Exit`, not a window's `Closed`, because a language change swaps windows), only if LibreOffice is closed. Off means notify only. **Update now** installs and reopens the app.
    - Installing runs the **new** release's `scripts/update.sh` / `update.ps1`: wait for the app to quit, run setup unattended, write `update/result.txt`, and optionally relaunch. Older apps start newer scripts, so keep `--wait-pid`, `--result` and `--relaunch` (`-WaitPid`, `-ResultFile`, `-Relaunch`) working.
    - Safety: only this repository's release assets, checked against GitHub's `sha256` digest. A failed version isn't retried automatically. There are no checks in demo mode, in snapshots, or with `LOHOME_NO_UPDATE_CHECK=1`.
    - **Versions must agree:** the app compares the csproj `<Version>` with the tag, and setup records `extension/description.xml`. The release job fails unless the tag and both files match (bumped to 2.0.0).
    - **Hardened 2026-12-14:** releases are signed with ECDSA P-256. CI signs with the `UPDATE_SIGNING_KEY` secret, and the app checks against `AppUpdate.PublicKeys`; unsigned releases are never offered. The ZIP's `description.xml` must match its tag (no downgrades). `update.sh`/`update.ps1` back up the app and restore it if setup fails, and hold `update/running` so a reopened app doesn't clean up mid-install. Silent updates on Windows never prompt for admin. Staged rollout uses a `rollout: N%` line in the release notes, with a per-install random id; Check now bypasses it. `updateChannel=beta` gets pre-releases. `update/updates.log` is for support. Release steps are in SETUP.md, *Releasing*.
    - **Still missing for "big app" level:** code signing (Apple notarization, Windows Authenticode), so every update can trigger Gatekeeper/SmartScreen; update telemetry; delta updates; an atomic swap of the whole install (only the app is rolled back, not the LibreOffice profile changes).
    - **To verify with a real release:** install v2.0.0, tag v2.0.1, and check that the bar appears and that Update now and install on exit both work on each OS.

## Testing

- **Mac:** develop and test here.
- **Linux:** test in Docker (Ubuntu 24.04 + Xvfb). Docker Desktop must be running.
- **Windows:** GitHub Actions build, plus one manual run on a Windows PC before the WPF app is removed.
- **Keep the existing app tests:** sample files show within 3 seconds, and a file added or deleted while the app is open appears or disappears on its own.

## Open questions

- Sign and notarize the Mac app ($99/year Apple Developer account), or accept the first-run warning? The warning is fine for now.
- Should the macOS installer add the app to the Dock automatically?
- ~~Install the .NET SDK on this Mac.~~ Done: .NET 10 SDK in `~/.dotnet` (user-only, no admin). .NET 9 left support on 2026-11-10, so the app targets .NET 10 (LTS, to 2028-11) and Avalonia 12 instead of the planned .NET 9 and Avalonia 11.

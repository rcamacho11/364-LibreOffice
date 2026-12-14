# Setting up 364 LibreOffice on a computer

This guide is for the person doing the setup. The person who uses the computer afterwards doesn't need to read anything: they open **364 LibreOffice** from the desktop and work as they would in Microsoft 365.

Setup takes about two minutes. Run it once for each Windows account that will use LibreOffice.

On a Mac or a Linux computer, see [macOS and Linux](#macos-and-linux): the LibreOffice changes and the start screen app are the same, but there is no automatic updater.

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

### Updates of 364 LibreOffice itself

This part works the same on Windows, macOS and Linux. It applies to the new cross-platform app only; the older Windows WPF app doesn't check.

- **Checking:** once a day, the 364 LibreOffice app asks GitHub for the latest release. If it's newer, a bar at the top of the window says so, with **Update now**, **What's new** and **Later**. **Settings → Updates** shows the same thing and has a **Check for 364 LibreOffice updates** button.
- **Automatic (the default):** the new version downloads in the background and installs when you quit 364 LibreOffice, as long as LibreOffice is closed too. Turn this off in **Settings → Updates** to only be told about new versions.
- **Update now:** downloads the new version, closes the app, re-runs setup and opens the app again. Close LibreOffice first.
- **Signed:** each release ZIP is signed, and the app refuses any ZIP that isn't signed with the project's key, that fails GitHub's checksum, or whose contents are a different version than its tag. A stolen GitHub login alone can't push an update to installed apps.
- **Rollback:** the update script backs up the installed app first and puts it back if setup fails. The next start says the update failed, and it isn't retried by itself; **Update now** tries again.
- **Logs**, in the app's data folder under `update/`: `updates.log` has every check and download, and why one was refused. `update.log` has setup's output from the last update.
- **Windows:** an update that installs by itself never shows a permission prompt. Windows only asks when you click **Update now**, and only if LibreOffice's own updater changed in that release. Shortcuts stay off if you installed without them.
- **Beta:** add `updateChannel=beta` to `settings.txt` in the app's data folder to also get pre-releases.

## Releasing

1. Set `<Version>` in `app/364LibreOffice.csproj` and `<version>` in `extension/description.xml` to the new version (for example `2.1.0`), and commit.
2. Tag and push: `git tag v2.1.0 && git push origin v2.1.0`. CI builds the apps, checks that both versions match the tag, signs the ZIP and publishes the release with `364-LibreOffice-v2.1.0.zip` and `.zip.sig`.
3. Optional, **staged rollout:** edit the release notes and add a line `rollout: 10%`. Only that share of installs is offered it by itself (**Check now** always finds it). Raise the number over the next days, or remove the line for everyone.
4. Optional, **beta first:** mark the release as a pre-release (`gh release edit v2.1.0 --prerelease`). Only beta installs get it. Run `gh release edit v2.1.0 --prerelease=false --latest` to release it to everyone.
5. **To pull a bad release:** mark it a pre-release or delete it. The previous release becomes the latest again. Installs that already updated stay on it, so fix forward with a newer version.

**The signing key.** CI signs with the `UPDATE_SIGNING_KEY` repository secret, a P-256 private key in PEM format. Its public half is in `app/Core/AppUpdate.cs` (`PublicKeys`), and CI refuses to release if the two don't match. **Keep a backup of the private key** somewhere safe, such as a password manager. Without it, installed apps can't update themselves any more, and every user would have to download the next ZIP by hand. To change keys, add the new public key to `PublicKeys`, ship one release signed with the old key, and then switch the secret.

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

## macOS and Linux

Setup makes the same changes to LibreOffice as on Windows: the extension (ribbon, shortcuts, file types, AutoSave), the templates, the Office Files macro and the `Office Files` folders. It also adds the **364 LibreOffice start screen app**, the same app as on Windows:

- **macOS:** `364 LibreOffice` in your **Applications** folder (`~/Applications`). Open it from Launchpad or Spotlight, or drag it to the Dock. The first time it lists your files, macOS asks whether it may read Documents, Desktop and Downloads; choose **Allow**.
- **Linux:** `364 LibreOffice` in the applications menu. The app itself is in `~/.local/share/364 LibreOffice/app`.

The app comes ready-built in the release ZIP from the [Releases](../../releases) page. A copy made with **Code → Download ZIP** doesn't include it, so setup skips the app there (on a Mac with the .NET SDK, it builds it instead).

**Automatic updates** are Windows-only. On macOS, LibreOffice's own update check stays on; on Linux, the package manager updates LibreOffice.

### What you need

| | |
|---|---|
| **macOS** | Any version LibreOffice 7.6 or newer runs on. If LibreOffice isn't installed and [Homebrew](https://brew.sh) is, setup offers to install it (`brew install --cask libreoffice`). |
| **Linux** | LibreOffice 7.6 or newer from the distribution's packages or from libreoffice.org, with Python macro support. On Debian and Ubuntu that is `sudo apt-get install libreoffice libreoffice-script-provider-python`; setup prints the right command if LibreOffice is missing. The Flatpak and Snap versions are not supported, because their settings live inside a sandbox. |
| **Administrator rights** | Not needed. Everything is installed for the current user. |

### Install

1. Download the release ZIP from the [Releases](../../releases) page (or the project with **Code → Download ZIP**, which has no start screen app) and unzip it.
2. **macOS:** double-click `Install.command`. If macOS says it can't check the file, right-click it, choose **Open**, then **Open** again.
   **Linux:** open a terminal in the folder and run `./Install.command`.
3. Quit LibreOffice if setup asks you to (on macOS, **LibreOffice → Quit LibreOffice**; closing the windows isn't enough).

Running it again is safe. The same options as on Windows work in lowercase with dashes, for example `./Install.command --unattended`.

### What setup changes

| Where | What |
|---|---|
| LibreOffice, for this user | The same extension, templates and macro as on Windows. The profile is `~/Library/Application Support/LibreOffice/4` on macOS and `~/.config/libreoffice/4` on Linux. |
| LibreOffice settings file | Removes older saved values for those settings, with a backup next to `registrymodifications.xcu` |
| `Documents/Office Files` | Creates `Documents`, `Workbooks`, `Presentations` and `Drawings` (on Linux, in the Documents folder your desktop uses) |
| `~/Library/Application Support/364 LibreOffice` (macOS), `~/.local/share/364 LibreOffice` (Linux) | A record of the install, used by `Uninstall.command` |

Without Microsoft's Calibri font, LibreOffice shows **Carlito**, a free font with exactly the same letter widths, so documents keep their layout. Install Calibri to see Calibri itself.

### Uninstall

Double-click `Uninstall.command` (Linux: `./Uninstall.command`). It removes the extension, the templates, the macro and the install record, and keeps every document and the `Office Files` folders.

## Check that it works

`tests\run-tests.ps1` installs everything into a brand-new, throwaway LibreOffice profile and checks it from inside LibreOffice: every setting, the shortcuts, the Tabbed ribbon in all four apps, new documents in Calibri, the app's file list, running setup twice, and uninstalling. It doesn't change your own LibreOffice. It takes about three minutes and briefly opens LibreOffice windows.

```powershell
powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1
```

On macOS and Linux, `tests/run-tests.sh` does the same apart from the app: static checks, install, every setting from inside LibreOffice, the Tabbed ribbon in all four apps, running setup twice, and uninstalling. On Linux it needs `python3-uno`, and `xvfb-run` when there is no screen.

```bash
bash tests/run-tests.sh
```

## Troubleshooting

| Problem | Fix |
|---|---|
| Setup keeps saying LibreOffice is open | LibreOffice can stay running in the system tray (Quickstarter). Right-click its tray icon and choose **Exit Quickstarter**, or sign out and back in. |
| Something looks wrong after setup | Close LibreOffice and run `Install.cmd` again. |
| LibreOffice still shows the old toolbars | Make sure every LibreOffice window was closed during setup, then run `Install.cmd` again. Or choose **View → User Interface → Tabbed** in LibreOffice. |
| No administrator account to approve updates | Run `Install.cmd -NoAutoUpdate`. LibreOffice still works; update it from libreoffice.org when needed. |
| Want the old LibreOffice settings back | Uninstall, then replace `%APPDATA%\LibreOffice\4\user\registrymodifications.xcu` with the backup setup made next to it (LibreOffice must be closed). |

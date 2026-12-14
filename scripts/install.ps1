<#
.SYNOPSIS
    Installs 364 LibreOffice: makes LibreOffice look and work like Microsoft 365 for the current Windows user.

.DESCRIPTION
    Runs for the current user. Administrator rights are only asked for (one Windows prompt) to set up
    automatic LibreOffice updates, and that step can be skipped with -NoAutoUpdate.
    Safe to run again: every step replaces what an earlier run put there.

    -NewApp installs the new cross-platform start screen from the release ZIP (app\bin\windows) instead of
    compiling the WPF one, for trying it before it replaces the WPF app (docs/plans/cross-platform-home-screen.md).

    The path parameters exist so the test suite can install into a throwaway profile and folders.
    Normal users never need them.
#>
param(
    [string]$ProfileDir   = (Join-Path $env:APPDATA 'LibreOffice\4'),
    [string]$AppDir       = (Join-Path $env:LOCALAPPDATA 'Programs\364 LibreOffice'),
    [string]$DesktopDir   = [Environment]::GetFolderPath('Desktop'),
    [string]$StartMenuDir = [Environment]::GetFolderPath('Programs'),
    [string]$DocumentsDir = [Environment]::GetFolderPath('MyDocuments'),
    [switch]$NoAutoUpdate,
    [switch]$NoShortcuts,
    [switch]$NewApp,             # install the new cross-platform start screen (app\bin\windows) instead of the WPF one
    [switch]$Unattended          # never wait for a key press (used by tests)
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'common.ps1')

$ProfileDir = [IO.Path]::GetFullPath($ProfileDir)
$ProfileUrl = ConvertTo-FileUrl $ProfileDir
$UserDir    = Join-Path $ProfileDir 'user'

Write-Title '364 LibreOffice setup'

# 1. LibreOffice ---------------------------------------------------------------------------
Write-Step 'Looking for LibreOffice'
$soffice = Find-Soffice
if (-not $soffice) {
    Write-Warn 'LibreOffice is not installed.'
    $winget = Get-Command winget.exe -ErrorAction SilentlyContinue
    if (-not $winget) { Fail 'Install LibreOffice from https://www.libreoffice.org/download/ and run this setup again.' }
    if ($Unattended -or (Ask 'Install LibreOffice now? It is free and takes a few minutes.')) {
        & $winget.Source install --id TheDocumentFoundation.LibreOffice --exact --source winget `
            --accept-package-agreements --accept-source-agreements
        $soffice = Find-Soffice
    }
    if (-not $soffice) { Fail 'LibreOffice could not be found after installing it.' }
}
$program = Split-Path $soffice
$version = (Get-Item (Join-Path $program 'soffice.bin')).VersionInfo.ProductVersion
Write-Ok "LibreOffice $version in $(Split-Path $program)"
if ([version]($version -replace '[^\d\.].*$','') -lt [version]'7.6') { Fail '364 LibreOffice needs LibreOffice 7.6 or newer. Update LibreOffice and run this setup again.' }

# 2. LibreOffice must be closed while its settings are changed ------------------------------
Wait-LibreOfficeClosed -ProfileDir $ProfileDir -Unattended:$Unattended

# 3. Make sure the LibreOffice profile exists -----------------------------------------------
$reg = Join-Path $UserDir 'registrymodifications.xcu'
if (-not (Test-Path $reg)) {
    Write-Step 'Creating your LibreOffice settings for the first time'
    Invoke-Soffice $soffice @('--headless', '--norestore', '--nologo', '--terminate_after_init', "-env:UserInstallation=$ProfileUrl")
    for ($i = 0; $i -lt 60 -and -not (Test-Path $reg); $i++) { Start-Sleep -Milliseconds 500 }
    if (-not (Test-Path $reg)) { Fail "LibreOffice did not create its settings in $UserDir." }
}

# 4. Clear older personal values for the settings 364 LibreOffice manages ------------------------
#    Values saved in the profile override the extension, so they are removed (after a backup).
Write-Step 'Clearing old values for the settings 364 LibreOffice sets'
$backup = "$reg.bak-364libreoffice-$(Get-Date -Format yyyyMMdd-HHmmss)"
Copy-Item $reg $backup
$removed = Remove-ManagedOverrides $reg
Write-Ok "$removed old value(s) cleared. Backup: $(Split-Path $backup -Leaf)"

# 5. The extension: shortcuts, Tabbed ribbon, Office file types, AutoSave, and more ---------
Write-Step 'Installing the 364 LibreOffice extension into LibreOffice'
$oxt = Join-Path ([IO.Path]::GetTempPath()) "364LibreOffice-$([guid]::NewGuid().ToString('N')).oxt"
New-Oxt -Source (Join-Path $Root 'extension') -Destination $oxt
try {
    $out = & (Join-Path $program 'unopkg.com') add --force --suppress-license "-env:UserInstallation=$ProfileUrl" $oxt 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { Fail "LibreOffice refused the extension: $out" }
} finally { Remove-Item $oxt -ErrorAction SilentlyContinue }
Write-Ok 'Extension installed'

# 6. Templates (Calibri, Office spacing and margins) and the folder macro -------------------
Write-Step 'Adding the Office-style templates and the Office Files macro'
$tpl = Join-Path $UserDir 'template'; New-Item -ItemType Directory -Force $tpl | Out-Null
Copy-Item (Join-Path $Root 'templates\*') $tpl -Force
# Versions before 1.8 also had a Calc template; it is no longer used (see extension\VCL.xcu).
Remove-Item (Join-Path $tpl '364 LibreOffice - Excel.ots') -Force -ErrorAction SilentlyContinue
$py = Join-Path $UserDir 'Scripts\python'; New-Item -ItemType Directory -Force $py | Out-Null
Copy-Item (Join-Path $Root 'macros\OfficeFolders.py') $py -Force
Write-Ok 'Templates and macro added'

# 7. Documents\Office Files ------------------------------------------------------------------
Write-Step 'Creating Documents\Office Files'
foreach ($d in 'Documents', 'Workbooks', 'Presentations', 'Drawings') {
    New-Item -ItemType Directory -Force (Join-Path $DocumentsDir "Office Files\$d") | Out-Null
}
Write-Ok (Join-Path $DocumentsDir 'Office Files')

# 8. The 364 LibreOffice app ----------------------------------------------------------------------
Write-Step 'Adding the 364 LibreOffice app'
$oldRemoved = Remove-OldNames -ProfileDir $ProfileDir -DesktopDir $DesktopDir -StartMenuDir $StartMenuDir -IncludeOldApp:(-not $PSBoundParameters.ContainsKey('AppDir'))
if ($oldRemoved) { Write-Info "Removed $oldRemoved item(s) left from the older LibreOffice Home version" }
$exe = Install-Home -Root $Root -AppDir $AppDir -NewApp:$NewApp
Write-Ok $exe

if (-not $NoShortcuts) {
    Write-Step 'Adding shortcuts'
    New-Shortcut (Join-Path $DesktopDir '364 LibreOffice.lnk') $exe '' 'Create and open documents, workbooks and presentations'
    New-Shortcut (Join-Path $StartMenuDir '364 LibreOffice.lnk') $exe '' 'Create and open documents, workbooks and presentations'
    New-Shortcut (Join-Path $StartMenuDir '364 LibreOffice Settings.lnk') $exe '--settings' '364 LibreOffice settings'
    Write-Ok 'Desktop and Start menu'
}

# 9. Automatic updates (needs administrator rights once) ------------------------------------
$auto = 'skipped'
if (-not $NoAutoUpdate) {
    Write-Step 'Turning on automatic LibreOffice updates'
    # The task runs as SYSTEM, which Windows hides from non-administrators, so the installed updater is compared instead.
    $installed = Join-Path $env:ProgramData 'LibreOfficeAutoUpdate\update.ps1'
    if ((Test-Path $installed) -and (Get-FileHash $installed).Hash -eq (Get-FileHash (Join-Path $Root 'autoupdate\update.ps1')).Hash) {
        $auto = 'already on'; Write-Ok 'Already on'
    } else {
        Write-Info 'Windows will ask for permission. Choose Yes.'
        $result = Join-Path ([IO.Path]::GetTempPath()) "364libreoffice-autoupdate-$PID.txt"
        try {
            $psArgs = "-NoProfile -ExecutionPolicy Bypass -File `"$Root\autoupdate\setup-autoupdate.ps1`" -Source `"$Root\autoupdate`" -ResultFile `"$result`""
            Start-Process powershell.exe -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList $psArgs
            $r = if (Test-Path $result) { (Get-Content $result -Raw).Trim() } else { 'no result' }
            if ($r -eq 'OK') { $auto = 'on'; Write-Ok 'On: checks every day and installs updates while LibreOffice is closed' }
            else { $auto = 'failed'; Write-Warn "Automatic updates were not turned on ($r). Run Install.cmd again to retry." }
        } catch {
            $auto = 'declined'; Write-Warn 'Permission was not given, so automatic updates are off. Run Install.cmd again to turn them on.'
        } finally { Remove-Item $result -ErrorAction SilentlyContinue }
    }
}

# 10. Remember what was installed, for Uninstall.cmd ---------------------------------------
[ordered]@{
    installed    = (Get-Date).ToString('s')
    version      = (Get-ProjectVersion)
    profileDir   = $ProfileDir
    appDir       = $AppDir
    shortcuts    = if ($NoShortcuts) { @() } else { @((Join-Path $DesktopDir '364 LibreOffice.lnk'), (Join-Path $StartMenuDir '364 LibreOffice.lnk'), (Join-Path $StartMenuDir '364 LibreOffice Settings.lnk')) }
    autoUpdate   = $auto
    settingsBackup = $backup
} | ConvertTo-Json | Set-Content (Join-Path $AppDir '364libreoffice-install.json') -Encoding utf8

Write-Title 'Done'
Write-Host '  Open 364 LibreOffice from the desktop to get started.'
Write-Host '  Word, Excel and PowerPoint shortcuts work in LibreOffice, and files save as .docx, .xlsx and .pptx.'
Write-Host ''
if (-not $Unattended) { Pause-Key }

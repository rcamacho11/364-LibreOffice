# Shared helpers for install.ps1, uninstall.ps1 and the tests. Dot-source it; it does nothing by itself.

# ---- messages -----------------------------------------------------------------------------
function Write-Title($t) { Write-Host ''; Write-Host "  $t" -ForegroundColor Cyan; Write-Host ('  ' + ('-' * $t.Length)) -ForegroundColor DarkCyan }
function Write-Step($t)  { Write-Host ''; Write-Host "  > $t" -ForegroundColor White }
function Write-Ok($t)    { Write-Host "    OK  $t" -ForegroundColor Green }
function Write-Info($t)  { Write-Host "        $t" -ForegroundColor Gray }
function Write-Warn($t)  { Write-Host "    !   $t" -ForegroundColor Yellow }
function Fail($t)        { Write-Host ''; Write-Host "    X   $t" -ForegroundColor Red; throw $t }
function Ask($q)         { (Read-Host "    ?   $q (Y/N)") -match '^\s*[yYsS]' }
function Pause-Key       { Write-Host '  Press Enter to close this window.' -ForegroundColor DarkGray; [void](Read-Host) }

# ---- paths --------------------------------------------------------------------------------
function ConvertTo-FileUrl([string]$path) { ([Uri]([IO.Path]::GetFullPath($path))).AbsoluteUri }

function Get-ProjectVersion {
    $d = Join-Path (Split-Path -Parent $PSScriptRoot) 'extension\description.xml'
    ([xml](Get-Content $d -Raw)).description.version.value
}

# Finds soffice.exe wherever LibreOffice is installed.
function Find-Soffice {
    foreach ($view in 'Registry64', 'Registry32') {
        try {
            $hk = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $view)
            $k = $hk.OpenSubKey('SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\soffice.exe')
            if ($k) { $p = $k.GetValue(''); if ($p -and (Test-Path $p)) { return $p } }
            $k = $hk.OpenSubKey('SOFTWARE\LibreOffice\UNO\InstallPath')
            if ($k) { $p = $k.GetValue(''); if ($p -and (Test-Path (Join-Path $p 'soffice.exe'))) { return (Join-Path $p 'soffice.exe') } }
        } catch { }
    }
    $p = Join-Path $env:ProgramFiles 'LibreOffice\program\soffice.exe'
    if (Test-Path $p) { return $p }
    return $null
}

function Invoke-Soffice([string]$soffice, [string[]]$arguments, [int]$timeoutSec = 180) {
    $quoted = $arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }
    $p = Start-Process $soffice -ArgumentList $quoted -PassThru -WindowStyle Hidden
    if (-not $p.WaitForExit($timeoutSec * 1000)) { try { $p.Kill() } catch { }; Fail 'LibreOffice did not finish in time.' }
}

# LibreOffice processes that use this profile. The default profile is used by every LibreOffice
# that was not started with -env:UserInstallation.
function Get-LibreOfficeProcesses([string]$ProfileDir) {
    $default = [IO.Path]::GetFullPath((Join-Path $env:APPDATA 'LibreOffice\4')).TrimEnd('\')
    $isDefault = [IO.Path]::GetFullPath($ProfileDir).TrimEnd('\') -ieq $default
    $url = ConvertTo-FileUrl $ProfileDir
    @(Get-CimInstance Win32_Process -Filter "Name='soffice.bin' OR Name='soffice.exe'" -ErrorAction SilentlyContinue | Where-Object {
        $cl = [string]$_.CommandLine
        if ($cl -match 'UserInstallation=') { $cl -like "*$url*" } else { $isDefault }
    })
}

function Wait-LibreOfficeClosed([string]$ProfileDir, [switch]$Unattended) {
    if (-not (Get-LibreOfficeProcesses $ProfileDir)) { return }
    if ($Unattended) { Fail 'LibreOffice is open. Close it and run this again.' }
    Write-Warn 'LibreOffice is open. Save your work and close every LibreOffice window.'
    while (Get-LibreOfficeProcesses $ProfileDir) {
        Write-Info 'Waiting for LibreOffice to close... (press Ctrl+C to cancel)'
        Start-Sleep 3
    }
    Start-Sleep 2
    Write-Ok 'LibreOffice is closed'
}

# ---- the extension ------------------------------------------------------------------------
# Zips extension\ into an .oxt. Entry names use forward slashes, which LibreOffice requires.
function New-Oxt([string]$Source, [string]$Destination) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    if (Test-Path $Destination) { Remove-Item $Destination }
    $src = [IO.Path]::GetFullPath($Source).TrimEnd('\') + '\'
    $zip = [IO.Compression.ZipFile]::Open($Destination, 'Create')
    try {
        Get-ChildItem $src -Recurse -File | ForEach-Object {
            $name = $_.FullName.Substring($src.Length).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $name)
        }
    } finally { $zip.Dispose() }
}

# Settings 364 LibreOffice sets. A value saved in the user's profile would win over the extension,
# so these are removed from registrymodifications.xcu. Each entry: path regex, property names (* = all).
$ManagedSettings = @(
    @('^/org\.openoffice\.Office\.UI\.ToolbarMode(/|$)', '*'),
    @('^/org\.openoffice\.Office\.UI\.CalcWindowState/UIElements/States/.*formatobjectbar', 'Visible'),
    @('^/org\.openoffice\.Office\.Common/Misc$', 'SymbolStyle', 'ShowTipOfTheDay'),
    @('^/org\.openoffice\.Office\.Common/Save/Document$', 'WarnAlienFormat'),
    @('^/org\.openoffice\.Office\.Writer/Content/Display$', 'TextBoundaries'),
    @('^/org\.openoffice\.Office\.Writer/Layout/Window$', 'HorizontalRuler'),
    @('^/org\.openoffice\.Office\.Impress/Layout/Display$', 'Ruler'),
    @('^/org\.openoffice\.Office\.Impress/Misc/NewDoc$', 'AutoPilot'),
    @('^/org\.openoffice\.Office\.Calc/Formula/Syntax$', 'Grammar'),
    @('^/org\.openoffice\.Office\.UI/FilePicker/ShowFilterDialog/', 'show'),
    @('^/org\.openoffice\.Setup/Office/Factories/', 'ooSetupFactoryDefaultFilter', 'ooSetupFactoryTemplateFile'),
    @('^/org\.openoffice\.Office\.Recovery/(AutoSave|RecoveryInfo)$', '*'),
    @('^/org\.openoffice\.Office\.Jobs/Jobs/.*UpdateCheck', 'AutoCheckEnabled')
)

function Remove-ManagedOverrides([string]$xcu) {
    $doc = New-Object Xml.XmlDocument; $doc.PreserveWhitespace = $true; $doc.Load($xcu)
    $ns = 'http://openoffice.org/2001/registry'
    $remove = @()
    foreach ($item in $doc.DocumentElement.ChildNodes) {
        if ($item.LocalName -ne 'item') { continue }
        $path = $item.GetAttribute('path', $ns)
        $prop = $item.ChildNodes | Where-Object { $_.LocalName -eq 'prop' } | Select-Object -First 1
        if (-not $prop) { continue }
        $name = $prop.GetAttribute('name', $ns)
        foreach ($rule in $ManagedSettings) {
            if ($path -match $rule[0] -and ($rule[1] -eq '*' -or $rule[1..($rule.Count - 1)] -contains $name)) { $remove += $item; break }
        }
    }
    foreach ($n in $remove) {
        $prev = $n.PreviousSibling
        if ($prev -and $prev.NodeType -eq 'Whitespace') { [void]$doc.DocumentElement.RemoveChild($prev) }
        [void]$doc.DocumentElement.RemoveChild($n)
    }
    if ($remove.Count) {
        $w = New-Object Xml.XmlTextWriter($xcu, (New-Object Text.UTF8Encoding $false))
        try { $doc.Save($w) } finally { $w.Close() }
    }
    $remove.Count
}

# ---- the 364 LibreOffice app ---------------------------------------------------------------------
function Build-Home([string]$Source, [string]$AppDir) {
    $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (-not (Test-Path "$fw\csc.exe")) { $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    if (-not (Test-Path "$fw\csc.exe")) { Fail '.NET Framework 4 was not found. It is part of every Windows 10 and 11.' }
    $tmp = Join-Path ([IO.Path]::GetTempPath()) "364LibreOffice-$([guid]::NewGuid().ToString('N')).exe"
    $out = & "$fw\csc.exe" /nologo /target:winexe /optimize+ "/out:$tmp" "/win32icon:$Source\app.ico" `
        "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
        "/r:$fw\System.Xaml.dll" /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.VisualBasic.dll `
        "$Source\364LibreOffice.cs" 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { Fail "The 364 LibreOffice app did not build:`n$out" }
    New-Item -ItemType Directory -Force $AppDir | Out-Null
    $exe = Join-Path $AppDir '364LibreOffice.exe'
    Get-ChildItem $AppDir -Filter '364LibreOffice.old*.exe' -ErrorAction SilentlyContinue | ForEach-Object { try { Remove-Item $_.FullName -ErrorAction Stop } catch { } }
    try { Copy-Item $tmp $exe -Force -ErrorAction Stop }
    catch {
        # The app is open: Windows allows renaming a running program, so move it aside.
        Rename-Item $exe "364LibreOffice.old$(Get-Random).exe" -Force
        Copy-Item $tmp $exe -Force
    }
    Remove-Item $tmp -ErrorAction SilentlyContinue
    $exe
}

# Puts the start screen app in AppDir and returns the exe's path. Until the new cross-platform app is confirmed on a
# real Windows PC, the WPF app is compiled here with csc as before; the new one (app\bin\windows in the release ZIP,
# built by CI) is used with -NewApp, and always once the WPF source is gone (milestone 10 of the plan).
function Install-Home([string]$Root, [string]$AppDir, [switch]$NewApp) {
    $wpf = Join-Path $Root 'app\364LibreOffice.cs'
    if ((Test-Path $wpf) -and -not $NewApp) { return Build-Home -Source (Join-Path $Root 'app') -AppDir $AppDir }
    $bins = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'windows-arm64', 'windows' } else { @('windows') }   # x64 also runs on ARM64
    $prebuilt = $bins | ForEach-Object { Join-Path $Root "app\bin\$_" } | Where-Object { Test-Path (Join-Path $_ '364LibreOffice.exe') } | Select-Object -First 1
    if (-not $prebuilt) {
        if (Test-Path $wpf) { Write-Warn 'This copy has no prebuilt new app (app\bin\windows), so the WPF app was built instead.'; return Build-Home -Source (Join-Path $Root 'app') -AppDir $AppDir }
        Fail 'This copy has no 364 LibreOffice app for Windows. Download the release ZIP from GitHub.'
    }
    New-Item -ItemType Directory -Force $AppDir | Out-Null
    # The exe and its libraries are replaced together, so a running copy is closed first.
    Get-Process 364LibreOffice -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($AppDir, 'OrdinalIgnoreCase') } |
        ForEach-Object { $_.CloseMainWindow() | Out-Null; if (-not $_.WaitForExit(5000)) { $_.Kill() } }
    Get-ChildItem $AppDir -Filter '364LibreOffice.old*.exe' -ErrorAction SilentlyContinue | ForEach-Object { try { Remove-Item $_.FullName -ErrorAction Stop } catch { } }
    Copy-Item (Join-Path $prebuilt '*') $AppDir -Recurse -Force
    Join-Path $AppDir '364LibreOffice.exe'
}

function New-Shortcut([string]$Path, [string]$Target, [string]$Arguments, [string]$Description) {
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    $sh = New-Object -ComObject WScript.Shell
    $s = $sh.CreateShortcut($Path)
    $s.TargetPath = $Target; $s.Arguments = $Arguments; $s.Description = $Description
    $s.WorkingDirectory = Split-Path $Target; $s.IconLocation = "$Target,0"
    $s.Save()
}

# ---- earlier versions ---------------------------------------------------------------------
# Before it was called 364 LibreOffice, the app was "LibreOffice Home" and the templates were "Office Look - *".
function Remove-OldNames([string]$ProfileDir, [string]$DesktopDir, [string]$StartMenuDir, [switch]$IncludeOldApp) {
    $n = 0
    foreach ($l in (Join-Path $DesktopDir 'LibreOffice Home.lnk'), (Join-Path $StartMenuDir 'LibreOffice Home.lnk'), (Join-Path $StartMenuDir 'LibreOffice Settings.lnk')) {
        if (Test-Path $l) { Remove-Item $l -Force; $n++ }
    }
    Get-ChildItem (Join-Path $ProfileDir 'user\template') -Filter 'Office Look - *' -ErrorAction SilentlyContinue | ForEach-Object { Remove-Item $_.FullName -Force; $n++ }
    $old = Join-Path $env:LOCALAPPDATA 'Programs\LibreOfficeHome'
    if ($IncludeOldApp -and (Test-Path $old)) {
        Get-Process LibreOfficeHome -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($old, 'OrdinalIgnoreCase') } |
            ForEach-Object { $_.CloseMainWindow() | Out-Null; if (-not $_.WaitForExit(5000)) { $_.Kill() } }
        try { Remove-Item $old -Recurse -Force -ErrorAction Stop; $n++ } catch { Write-Warn "Could not remove $old. Delete it later." }
    }
    $n
}

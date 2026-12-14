<#
.SYNOPSIS
    Removes 364 LibreOffice. Your documents, including everything in Documents\Office Files, are never touched.

.DESCRIPTION
    Removes the LibreOffice extension (LibreOffice goes back to its own look, shortcuts and file types),
    the templates, the folder macro, the 364 LibreOffice app and its shortcuts.
    Automatic updates stay on unless you add -RemoveAutoUpdate (asks for administrator rights).
#>
param(
    [string]$AppDir = (Join-Path $env:LOCALAPPDATA 'Programs\364 LibreOffice'),
    [string]$ProfileDir,
    [switch]$RemoveAutoUpdate,
    [switch]$Unattended
)
$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'common.ps1')

Write-Title 'Remove 364 LibreOffice'

$record = Join-Path $AppDir '364libreoffice-install.json'
$info = if (Test-Path $record) { Get-Content $record -Raw | ConvertFrom-Json } else { $null }
if (-not $ProfileDir) { $ProfileDir = if ($info) { $info.profileDir } else { Join-Path $env:APPDATA 'LibreOffice\4' } }
$UserDir = Join-Path $ProfileDir 'user'

$soffice = Find-Soffice
Wait-LibreOfficeClosed -ProfileDir $ProfileDir -Unattended:$Unattended

if ($soffice) {
    Write-Step 'Removing the 364 LibreOffice extension from LibreOffice'
    $out = & (Join-Path (Split-Path $soffice) 'unopkg.com') remove local.msoffice.look.and.keys "-env:UserInstallation=$(ConvertTo-FileUrl $ProfileDir)" 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0) { Write-Ok 'Removed' } else { Write-Warn "Not installed, or already removed." }
}

Write-Step 'Removing the templates and the folder macro'
Get-ChildItem (Join-Path $UserDir 'template') -Filter '364 LibreOffice - *' -ErrorAction SilentlyContinue | Remove-Item -Force
Remove-Item (Join-Path $UserDir 'Scripts\python\OfficeFolders.py') -Force -ErrorAction SilentlyContinue
Write-Ok 'Removed'

Write-Step 'Removing the 364 LibreOffice app'
$links = if ($info -and $info.shortcuts) { @($info.shortcuts) } else {
    @((Join-Path ([Environment]::GetFolderPath('Desktop')) '364 LibreOffice.lnk'),
      (Join-Path ([Environment]::GetFolderPath('Programs')) '364 LibreOffice.lnk'),
      (Join-Path ([Environment]::GetFolderPath('Programs')) '364 LibreOffice Settings.lnk')) }
foreach ($l in $links) { Remove-Item $l -Force -ErrorAction SilentlyContinue }
Get-Process 364LibreOffice -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($AppDir, 'OrdinalIgnoreCase') } |
    ForEach-Object { Write-Info 'Closing 364 LibreOffice'; $_.CloseMainWindow() | Out-Null; if (-not $_.WaitForExit(5000)) { $_.Kill() } }
if (Test-Path $AppDir) { Remove-Item $AppDir -Recurse -Force }
Write-Ok 'Removed'

if ($RemoveAutoUpdate) {
    Write-Step 'Turning off automatic LibreOffice updates'
    Write-Info 'Windows will ask for permission. Choose Yes.'
    $result = Join-Path ([IO.Path]::GetTempPath()) "364libreoffice-autoupdate-$PID.txt"
    try {
        Start-Process powershell.exe -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$Root\autoupdate\setup-autoupdate.ps1`" -Remove -ResultFile `"$result`""
        if ((Test-Path $result) -and (Get-Content $result -Raw).Trim() -eq 'OK') { Write-Ok 'Off' } else { Write-Warn 'Could not turn them off.' }
    } catch { Write-Warn 'Permission was not given, so automatic updates are still on.' }
    finally { Remove-Item $result -ErrorAction SilentlyContinue }
}

Write-Title 'Done'
Write-Host '  364 LibreOffice was removed. Your documents and the Documents\Office Files folders were kept.'
if (-not $RemoveAutoUpdate) { Write-Host '  Automatic LibreOffice updates are still on. Run: Uninstall.cmd -RemoveAutoUpdate to turn them off.' }
Write-Host ''
if (-not $Unattended) { Pause-Key }

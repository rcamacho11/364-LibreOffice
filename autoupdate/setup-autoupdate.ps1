# Turns on automatic LibreOffice updates. Must run as administrator (install.ps1 asks Windows for it).
# Installs update.ps1 into C:\ProgramData\LibreOfficeAutoUpdate and registers a scheduled task that runs it
# as SYSTEM every day at 12:30 and 10 minutes after the computer starts.
#   -Remove   turns automatic updates off again (used by uninstall.ps1)
param([string]$Source = $PSScriptRoot, [string]$ResultFile, [switch]$Remove)
$ErrorActionPreference = 'Stop'
$dir  = Join-Path $env:ProgramData 'LibreOfficeAutoUpdate'
$task = 'LibreOffice Auto Update'
function Set-Result($t) { if ($ResultFile) { Set-Content -Path $ResultFile -Value $t -Encoding utf8 } else { Write-Host $t } }
try {
    if ($Remove) {
        Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
        if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
        Set-Result 'OK'; exit 0
    }
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item (Join-Path $Source 'update.ps1') (Join-Path $dir 'update.ps1') -Force
    if (-not (Test-Path (Join-Path $dir 'update.log'))) { New-Item -ItemType File (Join-Path $dir 'update.log') | Out-Null }
    # Only SYSTEM and Administrators may change the script. Everyone else can read it and the log.
    & icacls $dir /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-32-545:(OI)(CI)RX' | Out-Null

    $action    = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$dir\update.ps1`""
    $daily     = New-ScheduledTaskTrigger -Daily -At '12:30'
    $boot      = New-ScheduledTaskTrigger -AtStartup; $boot.Delay = 'PT10M'
    $settings  = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
                 -ExecutionTimeLimit (New-TimeSpan -Hours 1) -MultipleInstances IgnoreNew -RunOnlyIfNetworkAvailable
    $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
    Register-ScheduledTask -TaskName $task -Action $action -Trigger $daily, $boot -Settings $settings -Principal $principal `
        -Description 'Keeps LibreOffice up to date automatically (installs updates silently when LibreOffice is closed).' -Force | Out-Null
    Start-ScheduledTask -TaskName $task
    Set-Result 'OK'
} catch {
    Set-Result ('ERROR: ' + $_.Exception.Message)
    exit 1
}

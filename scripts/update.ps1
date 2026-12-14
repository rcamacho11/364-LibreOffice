<#
.SYNOPSIS
    Installs this copy of 364 LibreOffice over the installed one: the app's self-update on Windows (app/Core/AppUpdate.cs).

.DESCRIPTION
    The app downloads a release ZIP, checks its signature, unpacks it and starts this script from it, then quits. This
    script waits for the app to quit, backs up the installed app, runs install.ps1 unattended with the new app (it replaces
    everything in place) and puts the backup back if setup fails, so a failed update still leaves a working app. It writes
    "ok <version>" or "failed <version>" to the result file and setup's output to update.log next to it, and with -Relaunch
    opens the app again. While it runs, a "running" file next to the result keeps the app from cleaning up.
    The macOS and Linux version is update.sh.

    Earlier choices are kept: shortcuts stay off if they were off. LibreOffice's automatic updater is only set up again
    with -Relaunch (the user clicked Update now and is there to answer Windows' permission prompt), and only if it was on.
    An update that installs by itself when the app closes never shows that prompt; the install record keeps saying
    the updater is on.

    Apps of older versions start this script from newer releases: keep these parameters working.
#>
param(
    [int]$WaitPid,
    [Parameter(Mandatory)][string]$ResultFile,
    [switch]$Relaunch
)

$Root = Split-Path -Parent $PSScriptRoot
$dir = Split-Path $ResultFile
$log = Join-Path $dir 'update.log'
$running = Join-Path $dir 'running'
$backup = Join-Path $dir 'backup'
$appDir = Join-Path $env:LOCALAPPDATA 'Programs\364 LibreOffice'
$record = Join-Path $appDir '364libreoffice-install.json'

New-Item -ItemType Directory -Force $dir | Out-Null
Set-Content $running (Get-Date -Format s)
try {
    if ($WaitPid) { try { (Get-Process -Id $WaitPid -ErrorAction Stop).WaitForExit(30000) | Out-Null } catch { } }

    $version = '?'
    if ((Get-Content (Join-Path $Root 'extension\description.xml') -Raw) -match '<version\s+value="([^"]+)"') { $version = $Matches[1] }

    $installArgs = @('-Unattended', '-NewApp')
    $prevAuto = $null
    if (Test-Path $record) {
        try {
            $prev = Get-Content $record -Raw | ConvertFrom-Json
            $prevAuto = $prev.autoUpdate
            if (-not $Relaunch -or $prevAuto -notin 'on', 'already on') { $installArgs += '-NoAutoUpdate' }
            if (@($prev.shortcuts).Count -eq 0) { $installArgs += '-NoShortcuts' }
        } catch { }
    }

    "== $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  updating to $version from $Root ($($installArgs -join ' '))" | Set-Content $log
    if (Test-Path $backup) { Remove-Item $backup -Recurse -Force }
    if (Test-Path (Join-Path $appDir '364LibreOffice.exe')) {
        Copy-Item $appDir $backup -Recurse -Force
        "backed up $appDir" | Add-Content $log
    }

    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'scripts\install.ps1') @installArgs *>> $log
    if ($LASTEXITCODE -eq 0) {
        # -NoAutoUpdate records "skipped"; the updater from before is still installed, so say so again.
        if ($prevAuto -and $installArgs -contains '-NoAutoUpdate' -and (Test-Path $record)) {
            $now = Get-Content $record -Raw | ConvertFrom-Json
            $now.autoUpdate = $prevAuto
            $now | ConvertTo-Json | Set-Content $record -Encoding utf8
        }
        Set-Content -Path $ResultFile -Value "ok $version" -Encoding ascii
        Remove-Item $backup -Recurse -Force -ErrorAction SilentlyContinue
    } else {
        Set-Content -Path $ResultFile -Value "failed $version" -Encoding ascii
        if (Test-Path $backup) {
            Get-Process 364LibreOffice -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($appDir, 'OrdinalIgnoreCase') } | Stop-Process -Force
            Remove-Item $appDir -Recurse -Force -ErrorAction SilentlyContinue
            Move-Item $backup $appDir
            "setup failed: put the previous app back in $appDir" | Add-Content $log
        }
    }

    if ($Relaunch) {
        $exe = Join-Path $appDir '364LibreOffice.exe'
        if (Test-Path $exe) { Start-Process $exe }
    }
} finally {
    Remove-Item $running -ErrorAction SilentlyContinue
}

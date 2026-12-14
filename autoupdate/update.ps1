# LibreOffice automatic updater - runs as SYSTEM from the "LibreOffice Auto Update" scheduled task.
$ErrorActionPreference = 'Continue'
$dir = 'C:\ProgramData\LibreOfficeAutoUpdate'
$log = Join-Path $dir 'update.log'
function Write-Log($m) { Add-Content -Path $log -Value ("{0:yyyy-MM-dd HH:mm}  {1}" -f (Get-Date), $m) -Encoding utf8 }

# keep the log short
if ((Test-Path $log) -and (Get-Item $log).Length -gt 200KB) { Get-Content $log -Tail 200 | Set-Content $log -Encoding utf8 }

if (Get-Process -Name soffice, soffice.bin -ErrorAction SilentlyContinue) {
    Write-Log 'LibreOffice is open, so the update check was skipped. It will try again later.'
    exit 0
}

$winget = Get-ChildItem 'C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_*_x64__8wekyb3d8bbwe\winget.exe' -ErrorAction SilentlyContinue |
          Sort-Object { [version]($_.Directory.Name -split '_')[1] } | Select-Object -Last 1
if (-not $winget) { Write-Log 'ERROR: Windows Package Manager (winget) was not found.'; exit 1 }

$out = & $winget.FullName upgrade --id TheDocumentFoundation.LibreOffice --exact --source winget --silent `
        --accept-package-agreements --accept-source-agreements --disable-interactivity 2>&1 | Out-String
$code = $LASTEXITCODE
$clean = ($out -split "`r?`n" | Where-Object { $_ -match '\w' -and $_ -notmatch '^[\s\-\\|/]+$' -and $_ -notmatch '[^\x00-\x7F]' }) -join ' / '

if ($out -match 'No available upgrade|No newer package|No applicable upgrade') { Write-Log 'LibreOffice is up to date.' }
elseif ($out -match 'Successfully installed') { Write-Log 'LibreOffice was updated successfully.' }
else { Write-Log ("winget exit code {0}: {1}" -f $code, $clean) }

<#
.SYNOPSIS
    Tests 364 LibreOffice end to end without touching your own LibreOffice settings, app or shortcuts.

.DESCRIPTION
    1. Static checks: every PowerShell script parses, every XML file is valid, the Python compiles,
       the app compiles.
    2. Installs into a brand-new LibreOffice profile and throwaway folders under tests\out.
    3. Checks 46 settings, shortcuts and template results inside a private, hidden LibreOffice.
    4. Opens Writer, Calc, Impress and Draw and checks that the Tabbed ribbon is showing.
    5. Runs the installer a second time (it must be safe to repeat) and checks again.
    6. Starts the 364 LibreOffice app on sample files and checks that they show up fast.
    7. Uninstalls and checks that everything is gone except the documents.

    Screenshots are saved in tests\out\screens. Add -UpdateReadmeScreens to copy them into docs\.
    Needs LibreOffice installed. Takes about 3 minutes. Windows will briefly show LibreOffice windows.
#>
param([switch]$UpdateReadmeScreens, [switch]$KeepOutput)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
. (Join-Path $Root 'scripts\common.ps1')
. (Join-Path $PSScriptRoot 'capture.ps1')

$Out = Join-Path $PSScriptRoot 'out'
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
New-Item -ItemType Directory -Force $Out | Out-Null
$Screens = Join-Path $Out 'screens'; New-Item -ItemType Directory -Force $Screens | Out-Null
$P = @{ ProfileDir = "$Out\profile"; AppDir = "$Out\app"; DesktopDir = "$Out\desktop"; StartMenuDir = "$Out\start"; DocumentsDir = "$Out\documents" }
$ProfileUrl = ConvertTo-FileUrl $P.ProfileDir

$script:pass = 0; $script:fail = 0
function Check([string]$name, [bool]$ok, [string]$detail = '') {
    if ($ok) { $script:pass++; Write-Host ("  PASS  {0}" -f $name) -ForegroundColor Green }
    else { $script:fail++; Write-Host ("  FAIL  {0}  {1}" -f $name, $detail) -ForegroundColor Red }
}
function Section($t) { Write-Host ''; Write-Host "== $t" -ForegroundColor Cyan }
function Count-Python([string]$text) {
    foreach ($line in ($text -split "`r?`n")) {
        if ($line -match '^PASS\s') { $script:pass++; Write-Host "  $line" -ForegroundColor Green }
        elseif ($line -match '^FAIL\s') { $script:fail++; Write-Host "  $line" -ForegroundColor Red }
    }
}

$soffice = Find-Soffice
if (-not $soffice) { throw 'LibreOffice is not installed.' }
$python = Join-Path (Split-Path $soffice) 'python.exe'

# 1 -----------------------------------------------------------------------------------------
Section 'Static checks'
foreach ($f in Get-ChildItem $Root -Recurse -Filter *.ps1 | Where-Object { $_.FullName -notlike "$Out*" }) {
    $errs = $null; [void][Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$null, [ref]$errs)
    Check "PowerShell parses: $($f.Name)" (-not $errs) ($errs | Select-Object -First 1)
}
foreach ($f in Get-ChildItem (Join-Path $Root 'extension') -Recurse -Include *.xcu, *.xml) {
    try { [void]([xml](Get-Content $f.FullName -Raw)); Check "XML is valid: $($f.Name)" $true } catch { Check "XML is valid: $($f.Name)" $false $_.Exception.Message }
}
$manifest = Get-Content (Join-Path $Root 'extension\META-INF\manifest.xml') -Raw
foreach ($f in Get-ChildItem (Join-Path $Root 'extension') -Filter *.xcu) { Check "manifest lists $($f.Name)" ($manifest -match [regex]::Escape($f.Name)) }
foreach ($f in Get-ChildItem $Root -Recurse -Filter *.py | Where-Object { $_.FullName -notlike "$Out*" }) {
    $r = & $python -c "import ast,sys; ast.parse(open(sys.argv[1],encoding='utf-8').read())" $f.FullName 2>&1 | Out-String
    Check "Python compiles: $($f.Name)" ($LASTEXITCODE -eq 0) $r
}
foreach ($t in Get-ChildItem (Join-Path $Root 'templates')) {
    Check "template referenced by Setup.xcu: $($t.Name)" ((Get-Content (Join-Path $Root 'extension\Setup.xcu') -Raw) -match [regex]::Escape([Uri]::EscapeDataString($t.Name)))
}

# 2 -----------------------------------------------------------------------------------------
Section 'Install into a brand-new LibreOffice profile'
$log = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'scripts\install.ps1') @P -NoAutoUpdate -Unattended 2>&1 | Out-String
$log | Set-Content "$Out\install-1.log"
Check 'installer finished' ($LASTEXITCODE -eq 0) "see tests\out\install-1.log"
$exe = Join-Path $P.AppDir '364LibreOffice.exe'
Check 'app built' (Test-Path $exe)
foreach ($l in "$($P.DesktopDir)\364 LibreOffice.lnk", "$($P.StartMenuDir)\364 LibreOffice.lnk", "$($P.StartMenuDir)\364 LibreOffice Settings.lnk") {
    Check "shortcut: $(Split-Path (Split-Path $l) -Leaf)\$(Split-Path $l -Leaf)" (Test-Path $l)
}
foreach ($d in 'Documents', 'Workbooks', 'Presentations', 'Drawings') { Check "folder Office Files\$d" (Test-Path "$($P.DocumentsDir)\Office Files\$d") }

# 3 -----------------------------------------------------------------------------------------
Section 'Settings, shortcuts and templates (inside LibreOffice)'
Count-Python (& $python (Join-Path $PSScriptRoot 'verify_config.py') $soffice $ProfileUrl 2>&1 | Out-String)

# 4 -----------------------------------------------------------------------------------------
Section 'Tabbed ribbon in every app (visible windows)'
$vis = Join-Path $Out 'visual'; New-Item -ItemType Directory -Force $vis | Out-Null
$py = Start-Process $python -ArgumentList "`"$PSScriptRoot\visual_check.py`"", "`"$soffice`"", $ProfileUrl, "`"$vis`"" -PassThru -NoNewWindow `
      -RedirectStandardOutput "$vis\log.txt" -RedirectStandardError "$vis\err.txt"
foreach ($app in 'writer', 'calc', 'impress', 'draw') {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while (-not (Test-Path "$vis\ready-$app") -and $sw.Elapsed.TotalSeconds -lt 90 -and -not $py.HasExited) { Start-Sleep -Milliseconds 200 }
    if (Test-Path "$vis\ready-$app") {
        $pids = @(Get-CimInstance Win32_Process -Filter "Name='soffice.bin'" | Where-Object { $_.CommandLine -like "*$ProfileUrl*" } | ForEach-Object { [int]$_.ProcessId })
        [void](Save-WindowShot $pids "$Screens\libreoffice-$app.png")
    }
    New-Item "$vis\done-$app" -ItemType File -Force | Out-Null
}
[void]$py.WaitForExit(120000)
Count-Python (Get-Content "$vis\log.txt" -Raw)
$err = [string](Get-Content "$vis\err.txt" -Raw)
Check 'LibreOffice did not crash' ($err -notmatch 'Traceback') $err
# The crashes this caught came and went, so switching apps is repeated (no screenshots, as fast as possible).
foreach ($n in 2..3) {
    $rep = Join-Path $Out "visual-$n"; New-Item -ItemType Directory -Force $rep | Out-Null
    'writer', 'calc', 'impress', 'draw' | ForEach-Object { New-Item "$rep\done-$_" -ItemType File -Force | Out-Null }
    $py = Start-Process $python -ArgumentList "`"$PSScriptRoot\visual_check.py`"", "`"$soffice`"", $ProfileUrl, "`"$rep`"" -PassThru -NoNewWindow `
          -RedirectStandardOutput "$rep\log.txt" -RedirectStandardError "$rep\err.txt"
    if (-not $py.WaitForExit(180000)) { Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*$ProfileUrl*" } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force } }
    $reached = ([regex]::Matches([string](Get-Content "$rep\log.txt" -Raw), '^PASS\s+\w+\s+Tabbed ribbon', 'Multiline')).Count
    Check "switching between all four apps, round $n" ($reached -eq 4) ([string](Get-Content "$rep\err.txt" -Raw))
}

# 5 -----------------------------------------------------------------------------------------
Section 'Run the installer again (must be safe to repeat)'
$log = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'scripts\install.ps1') @P -NoAutoUpdate -Unattended 2>&1 | Out-String
$log | Set-Content "$Out\install-2.log"
Check 'second install finished' ($LASTEXITCODE -eq 0) "see tests\out\install-2.log"
$again = & $python (Join-Path $PSScriptRoot 'verify_config.py') $soffice $ProfileUrl 2>&1 | Out-String
Check 'all settings still correct after the second install' ($LASTEXITCODE -eq 0) (($again -split "`n" | Where-Object { $_ -match '^FAIL' }) -join '; ')

# 6 -----------------------------------------------------------------------------------------
Section 'The 364 LibreOffice app'
# Real sample files, made by LibreOffice from plain text, so the app has something to show.
$demo = Join-Path $Out 'demo'; $demoSrc = Join-Path $Out 'demo-src'; New-Item -ItemType Directory -Force $demo, $demoSrc | Out-Null
$samples = [ordered]@{
    'Quarterly report.docx' = @('txt', 'Quarterly report'); 'Meeting notes.docx' = @('txt', 'Meeting notes'); 'Cover letter.docx' = @('txt', 'Cover letter')
    'Budget 2027.xlsx' = @('csv', "Month,Amount`nJanuary,1200"); 'Sales by region.xlsx' = @('csv', "Region,Sales`nNorth,4100")
    'Project kickoff.pptx' = @('txt', 'Project kickoff'); 'Training plan.pptx' = @('txt', 'Training plan')
}
$conv = Join-Path $Out 'convert-profile'
foreach ($name in $samples.Keys) {
    $kind, $text = $samples[$name]
    $base = [IO.Path]::GetFileNameWithoutExtension($name)
    $ext = [IO.Path]::GetExtension($name).TrimStart('.')
    if ($ext -eq 'pptx') {
        # Impress can't read plain text, so presentations are converted from the PowerPoint template.
        $src = "$demoSrc\$base.otp"; Copy-Item (Join-Path $Root 'templates\364 LibreOffice - PowerPoint.otp') $src
    } else { $src = "$demoSrc\$base.$kind"; Set-Content $src $text -Encoding utf8 }
    Invoke-Soffice $soffice @('--headless', '--norestore', "-env:UserInstallation=$(ConvertTo-FileUrl $conv)", '--convert-to', $ext, '--outdir', $demo, $src)
}
$i = 0; foreach ($f in Get-ChildItem $demo -File) { $f.LastWriteTime = (Get-Date).AddHours(-3 * $i++) }
Check 'sample files created' ((Get-ChildItem $demo -File).Count -eq $samples.Count) "$((Get-ChildItem $demo -File).Name -join ', ')"

function Start-App([string]$arguments, [hashtable]$envs) {
    $saved = @{}
    foreach ($k in $envs.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $envs[$k]) }
    try { if ($arguments) { Start-Process $exe -ArgumentList $arguments -PassThru } else { Start-Process $exe -PassThru } }
    finally { foreach ($k in $envs.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) } }
}
$timing = Join-Path $Out 'app-timing.log'
# English for the README screenshots, whatever language this computer uses (one Spanish screen is taken on purpose).
$base = @{ LOHOME_DEMO_ROOT = $demo; LOHOME_TEST_TIMING = $timing; LOHOME_TEST_LANG = 'en' }

$app = Start-App '' $base; Start-Sleep 5
[void](Save-WindowShot @($app.Id) "$Screens\home.png")
$t = Get-Content $timing -ErrorAction SilentlyContinue
$shown = $t | Where-Object { $_ -match "shown recent=\d+ mine=$($samples.Count)\b" } | Select-Object -First 1
Check 'app lists every sample file' ([bool]$shown) ($t -join ' | ')
if ($shown) { $ms = [int]($shown -split "`t")[0]; Check "files on screen fast ($ms ms after start)" ($ms -lt 3000) }
# A new file must appear by itself, without reopening the app.
Copy-Item "$demo\Meeting notes.docx" "$demo\Added while open.docx"
Start-Sleep 2
Check 'new file shows up while the app is open' ([bool]((Get-Content $timing) -match "mine=$($samples.Count + 1)\b")) ((Get-Content $timing) -join ' | ')
Remove-Item "$demo\Added while open.docx"; Start-Sleep 2
Check 'deleted file disappears while the app is open' ([bool]((Get-Content $timing | Select-Object -Last 1) -match "mine=$($samples.Count)\b"))
Stop-Process -Id $app.Id

foreach ($shot in @(
    @{ n = 'writer-files'; a = '--show=writer'; e = @{} },
    @{ n = 'file-menu'; a = '--show=writer'; e = @{ LOHOME_TEST_MENU = '1' } },
    @{ n = 'delete-dialog'; a = '--show=writer'; e = @{ LOHOME_TEST_DIALOG = 'delete' }; small = $true },
    @{ n = 'settings'; a = '--settings'; e = @{} },
    @{ n = 'home-spanish'; a = ''; e = @{ LOHOME_TEST_LANG = 'es' } })) {
    $envs = $base.Clone(); foreach ($k in $shot.e.Keys) { $envs[$k] = $shot.e[$k] }
    $app = Start-App $shot.a $envs; Start-Sleep 5
    if ($shot.n -eq 'file-menu') {
        # The menu is its own window: capture the main window and the menu, then put the menu on top.
        [void](Save-WindowShot @($app.Id) "$Out\menu-main.png"); [void](Save-WindowShot @($app.Id) "$Out\menu-pop.png" -Smallest)
        Add-Type -AssemblyName System.Drawing
        $main = [Drawing.Image]::FromFile("$Out\menu-main.png"); $pop = [Drawing.Image]::FromFile("$Out\menu-pop.png")
        $g = [Drawing.Graphics]::FromImage($main); $g.DrawImage($pop, $main.Width - $pop.Width - 70, 180); $g.Dispose()
        $main.Save("$Screens\file-menu.png"); $main.Dispose(); $pop.Dispose()
        $ok = $true
    } else { $ok = Save-WindowShot @($app.Id) "$Screens\$($shot.n).png" -Smallest:([bool]$shot.small) }
    Check "app screen: $($shot.n)" ($ok -and -not $app.HasExited)
    if (-not $app.HasExited) { Stop-Process -Id $app.Id }
}

# 7 -----------------------------------------------------------------------------------------
Section 'Uninstall'
$log = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'scripts\uninstall.ps1') -AppDir $P.AppDir -ProfileDir $P.ProfileDir -Unattended 2>&1 | Out-String
$log | Set-Content "$Out\uninstall.log"
Check 'uninstaller finished' ($LASTEXITCODE -eq 0) "see tests\out\uninstall.log"
Check 'app removed' (-not (Test-Path $P.AppDir))
Check 'shortcuts removed' (-not (Get-ChildItem $P.DesktopDir, $P.StartMenuDir -Filter *.lnk -ErrorAction SilentlyContinue))
Check 'templates removed' (-not (Get-ChildItem "$($P.ProfileDir)\user\template" -Filter '364 LibreOffice - *' -ErrorAction SilentlyContinue))
Check 'Office Files folders kept' (Test-Path "$($P.DocumentsDir)\Office Files\Documents")
$list = & (Join-Path (Split-Path $soffice) 'unopkg.com') list "-env:UserInstallation=$ProfileUrl" 2>&1 | Out-String
Check 'extension removed from LibreOffice' ($list -notmatch 'local\.msoffice\.look\.and\.keys')

# Automatic updates are machine-wide, so they are only reported, never changed, by the tests.
Section 'Automatic updates on this computer (report only)'
# The task runs as SYSTEM, which Windows hides from non-administrators, so the installed files are checked instead.
$ud = Join-Path $env:ProgramData 'LibreOfficeAutoUpdate'
if (Test-Path "$ud\update.ps1") {
    $same = (Get-FileHash "$ud\update.ps1").Hash -eq (Get-FileHash (Join-Path $Root 'autoupdate\update.ps1')).Hash
    Write-Host "  Set up. Installed updater matches this package: $same"
    if (Test-Path "$ud\update.log") { Write-Host "  Last log line: $(Get-Content "$ud\update.log" -Tail 1)" }
} else { Write-Host '  Not set up on this computer (install without -NoAutoUpdate to add it).' }

if ($UpdateReadmeScreens) {
    $dst = Join-Path $Root 'docs\assets\readme\screens'; New-Item -ItemType Directory -Force $dst | Out-Null
    Copy-Item "$Screens\*.png" $dst -Force
    Write-Host "`n  Screenshots copied to docs\assets\readme\screens"
}

Write-Host ''
$color = if ($script:fail) { 'Red' } else { 'Green' }
Write-Host ("  {0} passed, {1} failed" -f $script:pass, $script:fail) -ForegroundColor $color
if (-not $KeepOutput -and -not $script:fail) { Get-ChildItem $Out -Exclude screens | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue }
exit ([int]($script:fail -gt 0))

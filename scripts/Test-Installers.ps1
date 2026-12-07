$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$fixture = Join-Path $repo "build\installer-check-$([Guid]::NewGuid().ToString('N'))"
$fixture = Join-Path $fixture 'Windows profile %sample% & spaces'
$installDir = Join-Path $fixture 'Programs\ScreenshotBoard'
$installed = Join-Path $installDir 'ScreenshotBoard.exe'
$startMenu = Join-Path $fixture 'StartMenu\Programs'
$english = Join-Path $repo 'dist\ScreenshotBoard-Setup-en.exe'
$turkish = Join-Path $repo 'dist\ScreenshotBoard-Setup-tr.exe'

function Run-Setup([string]$File, [int]$ExpectedCode = 0) {
    $arguments = @('--quiet', ('"--smoke-test:{0}"' -f $fixture))
    $process = Start-Process -FilePath $File -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    try {
        if ($process.ExitCode -ne $ExpectedCode) { throw "$File returned $($process.ExitCode), expected $ExpectedCode." }
    }
    finally { $process.Dispose() }
}

function Assert-Installed([string]$Language, [string]$ProductName) {
    $built = Join-Path $repo "build\$Language\ScreenshotBoard.exe"
    if ((Get-FileHash -LiteralPath $installed).Hash -ne (Get-FileHash -LiteralPath $built).Hash) {
        throw "The setup did not deploy the $Language build."
    }
    if (-not (Test-Path -LiteralPath (Join-Path $startMenu "$ProductName.lnk"))) {
        throw "$ProductName Start menu shortcut was not created."
    }
    $installedLicense = Join-Path $installDir 'ScreenshotBoard-LICENSE.txt'
    if ((Get-FileHash -LiteralPath $installedLicense).Hash -ne (Get-FileHash -LiteralPath (Join-Path $repo 'LICENSE')).Hash) {
        throw 'The installed license does not match the repository license.'
    }
}

Run-Setup $english
Assert-Installed 'en' 'Screenshot Board'
$registrationAudit = Join-Path $fixture 'registry-ops.log'
$startup = Get-Content -Raw -LiteralPath $registrationAudit
if (-not $startup.Contains(('"{0}" --tray' -f $installed))) { throw 'The startup registration did not request tray mode.' }

$app = [Diagnostics.Process]::Start($installed, '--tray')
try {
    if (-not $app.WaitForInputIdle(6000) -or $app.HasExited) { throw 'The fixture app failed to start.' }
    Run-Setup $turkish 2
    if ($app.HasExited) { throw 'Setup closed the running app.' }
    Assert-Installed 'en' 'Screenshot Board'
}
finally {
    if (-not $app.HasExited) { $app.Kill(); $app.WaitForExit() }
    $app.Dispose()
}

Run-Setup $turkish
Assert-Installed 'tr' 'Fotoğraf Panosu'
if (Test-Path -LiteralPath (Join-Path $startMenu 'Screenshot Board.lnk')) { throw 'The old Start menu shortcut remains.' }

$unrelated = Join-Path $installDir 'keep.bak'
$userFile = Join-Path $fixture 'user-photo.txt'
Set-Content -LiteralPath $unrelated -Value 'Unrelated file in the install directory'
Set-Content -LiteralPath $userFile -Value 'User file outside the install directory'
$uninstaller = Join-Path $installDir 'Uninstall.exe'
Run-Setup $uninstaller
foreach ($path in $installed, $uninstaller, (Join-Path $startMenu 'Fotoğraf Panosu.lnk'), (Join-Path $installDir 'ScreenshotBoard-LICENSE.txt')) {
    if (Test-Path -LiteralPath $path) { throw "Uninstall left $path on the installed path." }
}
foreach ($path in $unrelated, $userFile) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Uninstall removed the unrelated file $path." }
}
if ((Get-Content -Raw -LiteralPath $registrationAudit) -notmatch 'DELETE HKCU\\.+\[ScreenshotBoard\]') {
    throw 'Uninstall did not request startup entry removal.'
}
Write-Host 'Install, upgrade, locked-app handling and uninstall checks passed (isolated test profile).'

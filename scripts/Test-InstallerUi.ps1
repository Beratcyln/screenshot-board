$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$testRoot = Join-Path $repo "build\installer-ui"
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
$compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$logo = Join-Path $repo 'assets\logo.png'
$license = Join-Path $repo 'LICENSE'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $repo 'installer') -Filter '*.cs' -File |
    Select-Object -ExpandProperty FullName)
$harness = Join-Path $repo 'tests\SetupUiSmoke.cs'

foreach ($language in 'en', 'tr') {
    $target = Join-Path $testRoot "SetupUiSmoke-$language.exe"
    $payload = Join-Path $repo "build\$language\ScreenshotBoard.exe"
    $manifest = Join-Path $repo 'installer\app.manifest'
    $flags = @('/nologo', '/target:winexe', '/codepage:65001', '/main:ScreenshotBoard.Installer.SetupUiSmoke',
        "/define:LANG_$($language.ToUpperInvariant())", "/out:$target", "/win32manifest:$manifest",
        "/resource:$logo,ScreenshotBoard.Logo", "/resource:$payload,ScreenshotBoard.Payload", "/resource:$license,ScreenshotBoard.License",
        '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')
    & $compiler @flags @sources $harness
    if ($LASTEXITCODE -ne 0) { throw "The $language installer UI test did not compile." }

    foreach ($scale in '100', '150') {
        $fixture = Join-Path $testRoot "profile-$language-$scale-$([Guid]::NewGuid().ToString('N'))"
        $snapshot = Join-Path $testRoot "$language-$scale.png"
        $arguments = '"{0}" "{1}" {2} "{3}"' -f $fixture, $snapshot, $scale, $logo
        $process = [Diagnostics.Process]::Start($target, $arguments)
        try {
            if (-not $process.WaitForExit(15000)) {
                $process.Kill()
                $process.WaitForExit()
                throw "The $language installer UI did not close at $scale% scale."
            }
            if ($process.ExitCode -ne 0) {
                throw "The $language installer UI check failed at $scale% scale (exit $($process.ExitCode))."
            }
        }
        finally { $process.Dispose() }
        Write-Host "$language at $scale%: logo, button layout, stable size and automatic close passed."
    }
}

Add-Type -AssemblyName System.Drawing
foreach ($scale in '100', '150') {
    $en = [Drawing.Image]::FromFile((Join-Path $testRoot "en-$scale.png"))
    try {
        $tr = [Drawing.Image]::FromFile((Join-Path $testRoot "tr-$scale.png"))
        try {
            if ($en.Size -ne $tr.Size) { throw "English and Turkish window sizes differ at $scale%." }
        }
        finally { $tr.Dispose() }
    }
    finally { $en.Dispose() }
    Write-Host "Both languages have the same window size at $scale%."
}

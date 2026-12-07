$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$framework = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:SystemRoot 'Microsoft.NET\Framework\v4.0.30319'
}

$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw '.NET Framework 4.8 with the Windows C# compiler is required.'
}
$src = Join-Path $repo 'src'
$sourceFiles = @(Get-ChildItem -LiteralPath $src -Filter '*.cs' -File | Sort-Object Name |
    Select-Object -ExpandProperty FullName)
$icon = Join-Path $src 'ScreenshotBoard.ico'
$license = Join-Path $repo 'LICENSE'
$references = @(
    '/r:System.dll'
    '/r:System.Core.dll'
    '/r:System.Drawing.dll'
    '/r:System.Windows.Forms.dll'
    '/r:System.Xaml.dll'
    "/r:$(Join-Path $framework 'WPF\WindowsBase.dll')"
    "/r:$(Join-Path $framework 'WPF\PresentationCore.dll')"
    "/r:$(Join-Path $framework 'WPF\PresentationFramework.dll')"
)
foreach ($language in 'en', 'tr') {
    $output = Join-Path $repo "build\$language"
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    $target = Join-Path $output 'ScreenshotBoard.exe'
    $flags = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', '/utf8output',
        "/win32icon:$icon", "/resource:$license,ScreenshotBoard.License", "/out:$target")
    if ($language -eq 'tr') { $flags += '/define:TURKISH' }
    & $compiler @flags @references @sourceFiles
    if ($LASTEXITCODE -ne 0) { throw "Could not build the $language application." }
    Write-Host "Built $target"
}

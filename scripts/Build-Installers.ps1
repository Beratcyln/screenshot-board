[CmdletBinding()]
param(
    [string]$Root = "",
    [string]$EnExePath = "",
    [string]$TrExePath = "",
    [string]$OutDir = "",
    [string]$IconPath = "",
    [ValidateSet("all", "en", "tr")]
    [string]$Lang = "all",
    [string]$Version = "",
    [string]$EnOutName = "ScreenshotBoard-Setup-en.exe",
    [string]$TrOutName = "ScreenshotBoard-Setup-tr.exe",
    [switch]$SkipVerify
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($Root)) {
    $Root = Split-Path -Parent $PSScriptRoot
}
$Root = [System.IO.Path]::GetFullPath($Root)

if ([string]::IsNullOrWhiteSpace($EnExePath)) {
    $EnExePath = Join-Path $Root "build\en\ScreenshotBoard.exe"
}
if ([string]::IsNullOrWhiteSpace($TrExePath)) {
    $TrExePath = Join-Path $Root "build\tr\ScreenshotBoard.exe"
}
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $Root "dist"
}
if ([string]::IsNullOrWhiteSpace($IconPath)) {
    $IconPath = Join-Path $Root "src\ScreenshotBoard.ico"
}

function Find-CscCompiler {
    $candidates = @(
        (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
        (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
    )
    foreach ($c in $candidates) {
        if (Test-Path -LiteralPath $c) {
            return $c
        }
    }
    throw "Built-in .NET 4.8 csc.exe was not found under $env:WINDIR\Microsoft.NET."
}

function Resolve-PayloadVersion([string]$PayloadExe, [string]$OverrideVersion) {
    if (-not [string]::IsNullOrWhiteSpace($OverrideVersion)) {
        return $OverrideVersion.Trim()
    }
    try {
        $fvi = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($PayloadExe)
        if (-not [string]::IsNullOrWhiteSpace($fvi.ProductVersion)) {
            return $fvi.ProductVersion.Trim()
        }
        if (-not [string]::IsNullOrWhiteSpace($fvi.FileVersion)) {
            return $fvi.FileVersion.Trim()
        }
    } catch {
    }
    return "1.0.0.0"
}

function Normalize-NumericVersion([string]$VerText) {
    $m = [regex]::Match($VerText, '^(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?')
    if ($m.Success) {
        $a = $m.Groups[1].Value
        $b = $m.Groups[2].Value
        $c = if ($m.Groups[3].Success) { $m.Groups[3].Value } else { "0" }
        $d = if ($m.Groups[4].Success) { $m.Groups[4].Value } else { "0" }
        return "$a.$b.$c.$d"
    }
    return "1.0.0.0"
}

function Build-SingleInstaller {
    param(
        [string]$CscPath,
        [string]$LangCode,
        [string]$PayloadExe,
        [string]$OutExeName
    )

    if (-not (Test-Path -LiteralPath $PayloadExe)) {
        throw "Payload executable not found for '$LangCode': $PayloadExe"
    }

    $installerDir = Join-Path $Root "installer"
    $manifestPath = Join-Path $installerDir "app.manifest"
    if (-not (Test-Path -LiteralPath $manifestPath)) {
        throw "Installer manifest not found: $manifestPath"
    }

    $csFiles = Get-ChildItem -LiteralPath $installerDir -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName }
    if (-not $csFiles -or $csFiles.Count -eq 0) {
        throw "No C# installer source files found in $installerDir"
    }

    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
    $objDir = Join-Path $OutDir "_obj_tmp"
    New-Item -ItemType Directory -Path $objDir -Force | Out-Null

    $resolvedVersion = Resolve-PayloadVersion -PayloadExe $PayloadExe -OverrideVersion $Version
    $numericVersion = Normalize-NumericVersion -VerText $resolvedVersion
    $productTitle = if ($LangCode -eq "tr") { "Fotoğraf Panosu Kurulumu" } else { "Screenshot Board Setup" }
    $productName = if ($LangCode -eq "tr") { "Fotoğraf Panosu" } else { "Screenshot Board" }

    $asmInfoPath = Join-Path $objDir "AssemblyInfo.$LangCode.$([Guid]::NewGuid().ToString('N')).cs"
    $asmInfoContent = @"
using System.Reflection;

[assembly: AssemblyTitle("$productTitle")]
[assembly: AssemblyProduct("$productName")]
[assembly: AssemblyCompany("$productName")]
[assembly: AssemblyVersion("$numericVersion")]
[assembly: AssemblyFileVersion("$numericVersion")]
[assembly: AssemblyInformationalVersion("$resolvedVersion")]
"@
    [System.IO.File]::WriteAllText($asmInfoPath, $asmInfoContent, [System.Text.UTF8Encoding]::new($true))

    $outExe = Join-Path $OutDir $OutExeName
    $defineSym = if ($LangCode -eq "tr") { "LANG_TR" } else { "LANG_EN" }

    $cscArgs = New-Object System.Collections.Generic.List[string]
    $cscArgs.Add("/nologo")
    $cscArgs.Add("/target:winexe")
    $cscArgs.Add("/optimize+")
    $cscArgs.Add("/platform:anycpu")
    $cscArgs.Add("/codepage:65001")
    $cscArgs.Add("/utf8output")
    $cscArgs.Add("/define:$defineSym")
    $cscArgs.Add("/win32manifest:$manifestPath")
    if (Test-Path -LiteralPath $IconPath) {
        $cscArgs.Add("/win32icon:$IconPath")
    }
    $logoPath = Join-Path $Root "assets\logo.png"
    if (-not (Test-Path -LiteralPath $logoPath)) {
        throw "Installer logo not found: $logoPath"
    }
    $cscArgs.Add("/resource:$logoPath,ScreenshotBoard.Logo")
    $licensePath = Join-Path $Root "LICENSE"
    $cscArgs.Add("/resource:$licensePath,ScreenshotBoard.License")
    $cscArgs.Add("/resource:$PayloadExe,ScreenshotBoard.Payload")
    $cscArgs.Add("/reference:System.dll")
    $cscArgs.Add("/reference:System.Core.dll")
    $cscArgs.Add("/reference:System.Drawing.dll")
    $cscArgs.Add("/reference:System.Windows.Forms.dll")
    $cscArgs.Add("/out:$outExe")
    foreach ($f in $csFiles) {
        $cscArgs.Add($f)
    }
    $cscArgs.Add($asmInfoPath)

    Write-Host "[$LangCode] Compiling installer via csc.exe:"
    Write-Host "  `"$CscPath`" $($cscArgs -join ' ')"

    try {
        & $CscPath @cscArgs
        if ($LASTEXITCODE -ne 0) {
            throw "csc.exe failed for '$LangCode' with exit code $LASTEXITCODE"
        }

        if (-not $SkipVerify) {
            $verifyOut = (& $outExe --verify-payload --quiet | Out-String).Trim()
            if ($LASTEXITCODE -ne 0) {
                throw "Payload verification failed for $outExe (exit $LASTEXITCODE): $verifyOut"
            }
            Write-Host "[$LangCode] Verified: $verifyOut"
        }

        $info = Get-Item -LiteralPath $outExe
        Write-Host "[$LangCode] Built $outExe ($($info.Length) bytes)"
        return $outExe
    } finally {
        if (Test-Path -LiteralPath $asmInfoPath) {
            Remove-Item -LiteralPath $asmInfoPath -Force -ErrorAction SilentlyContinue
        }
    }
}

$csc = Find-CscCompiler
$built = @()

if ($Lang -eq "all" -or $Lang -eq "en") {
    $built += Build-SingleInstaller -CscPath $csc -LangCode "en" -PayloadExe $EnExePath -OutExeName $EnOutName
}
if ($Lang -eq "all" -or $Lang -eq "tr") {
    $built += Build-SingleInstaller -CscPath $csc -LangCode "tr" -PayloadExe $TrExePath -OutExeName $TrOutName
}

Write-Output $built

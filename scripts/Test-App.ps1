$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

function Assert-Equal([string]$Expected, [string]$Actual, [string]$Case) {
    if ($Expected -cne $Actual) {
        throw "$Case expected '$Expected', got '$Actual'."
    }
}

$folderSource = Get-Content -Raw -LiteralPath (Join-Path $repo 'src\ScreenshotFolders.cs')
Add-Type -TypeDefinition ($folderSource + @'

public static class ScreenshotFolderTests
{
    public static string Select(string pictures, string shell, bool turkish)
    {
        return ScreenshotBoard.ScreenshotFolders.Select(pictures, shell, turkish);
    }
}
'@)
$sample = Join-Path $repo "build\verify-$([Guid]::NewGuid().ToString('N'))"
$english = Join-Path $sample 'Pictures\Screenshots'
$turkish = Join-Path $sample 'Pictures\Ekran Görüntüleri'
$redirected = Join-Path $sample 'Redirected\Shots'
$pictures = Split-Path -Parent $english

New-Item -ItemType Directory -Path $turkish, $redirected -Force | Out-Null
Assert-Equal $turkish ([ScreenshotFolderTests]::Select($pictures, '', $false)) 'Existing Turkish folder on English Windows'
New-Item -ItemType Directory -Path $english -Force | Out-Null
Assert-Equal $english ([ScreenshotFolderTests]::Select($pictures, '', $false)) 'English preference when both exist'
Assert-Equal $turkish ([ScreenshotFolderTests]::Select($pictures, '', $true)) 'Turkish preference when both exist'
Assert-Equal $redirected ([ScreenshotFolderTests]::Select($pictures, $redirected, $true)) 'Existing redirected location'
$missing = Join-Path $sample 'Not created\Screenshots'
$missingPictures = Split-Path -Parent $missing
Assert-Equal $missing ([ScreenshotFolderTests]::Select($missingPictures, $missing, $false)) 'Shell path before first capture'

foreach ($edition in @(@{ Id = 'en'; Name = 'Screenshot Board' }, @{ Id = 'tr'; Name = 'Fotoğraf Panosu' })) {
    $binary = Join-Path $repo "build\$($edition.Id)\ScreenshotBoard.exe"
    Assert-Equal $edition.Name ([Diagnostics.FileVersionInfo]::GetVersionInfo($binary).ProductName) 'Localized binary'
    $p = [Diagnostics.Process]::Start($binary, '--tray')
    try {
        if (-not $p.WaitForInputIdle(6000)) { throw "$($edition.Id): the app did not become responsive." }
        $p.Refresh()
        if ($p.HasExited) { throw "$($edition.Id): the app stopped after launch." }
        if ($p.MainWindowHandle -ne [IntPtr]::Zero) { throw "$($edition.Id): tray startup showed the board." }
        Write-Host "$($edition.Id): localized executable starts with the board hidden."
    }
    finally {
        if (-not $p.HasExited) {
            $p.Kill()
            $p.WaitForExit()
        }
        $p.Dispose()
    }
}
Write-Host 'Screenshot folder checks passed.'

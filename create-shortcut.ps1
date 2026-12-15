param(
    [switch]$IncludeStartMenu
)

$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$LauncherExe = Join-Path $RootDir "AntigravityLauncher.exe"

if (-not (Test-Path $LauncherExe)) {
    throw "AntigravityLauncher.exe not found. Please run build.ps1 first."
}

$shell = New-Object -ComObject WScript.Shell
$desktopDir = [Environment]::GetFolderPath("Desktop")
$desktopLink = Join-Path $desktopDir "Antigravity.lnk"

$sc = $shell.CreateShortcut($desktopLink)
$sc.TargetPath = $LauncherExe
$sc.WorkingDirectory = $RootDir
$sc.IconLocation = "$LauncherExe,0"
$sc.Description = "Launch Antigravity with Startup Animation"
$sc.Save()

Write-Host "Created Desktop shortcut: $desktopLink"

if ($IncludeStartMenu) {
    $startMenuDir = [Environment]::GetFolderPath("Programs")
    $startLink = Join-Path $startMenuDir "Antigravity.lnk"
    $sc2 = $shell.CreateShortcut($startLink)
    $sc2.TargetPath = $LauncherExe
    $sc2.WorkingDirectory = $RootDir
    $sc2.IconLocation = "$LauncherExe,0"
    $sc2.Description = "Launch Antigravity with Startup Animation"
    $sc2.Save()
    Write-Host "Created Start Menu shortcut: $startLink"
}

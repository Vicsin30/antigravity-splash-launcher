$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$LauncherExe = Join-Path $RootDir "AntigravityLauncher.exe"

Write-Host "=== Antigravity Splash Launcher 卸载清理 ===" -ForegroundColor Cyan

$shell = New-Object -ComObject WScript.Shell
$folders = @(
    [Environment]::GetFolderPath("Desktop"),
    [Environment]::GetFolderPath("Programs")
)

foreach ($dir in $folders) {
    if (-not $dir -or -not (Test-Path $dir)) { continue }
    Get-ChildItem $dir -Filter "*.lnk" -ErrorAction SilentlyContinue | ForEach-Object {
        try {
            $sc = $shell.CreateShortcut($_.FullName)
            if ($sc.TargetPath -and ($sc.TargetPath -ieq $LauncherExe)) {
                Remove-Item -LiteralPath $_.FullName -Force
                Write-Host "已删除快捷方式: $($_.FullName)"
            }
        } catch {}
    }
}

$profileDir = Join-Path $RootDir ".splash-profile"
if (Test-Path $profileDir) {
    Remove-Item -Recurse -Force $profileDir -ErrorAction SilentlyContinue
    Write-Host "已清理浏览器缓存目录: .splash-profile"
}

$logFile = Join-Path $RootDir "launcher.log"
if (Test-Path $logFile) {
    Remove-Item -Force $logFile -ErrorAction SilentlyContinue
    Write-Host "已清理运行日志: launcher.log"
}

Write-Host ""
Write-Host "清理完成！本工具为无损外置启动器，未修改过 Antigravity 原程序文件。" -ForegroundColor Green
Write-Host "如需彻底删除，直接移除本文件夹即可。"

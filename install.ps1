param(
    [switch]$NoShortcut,
    [switch]$IncludeStartMenu
)

$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ConfigPath = Join-Path $RootDir "config.json"
$ExampleConfigPath = Join-Path $RootDir "config.example.json"
$BuildScript = Join-Path $RootDir "build.ps1"
$ShortcutScript = Join-Path $RootDir "create-shortcut.ps1"
$LauncherExe = Join-Path $RootDir "AntigravityLauncher.exe"

Write-Host "=== Antigravity Splash Launcher 安装向导 ===" -ForegroundColor Cyan

if (-not (Test-Path $ConfigPath) -and (Test-Path $ExampleConfigPath)) {
    Copy-Item $ExampleConfigPath $ConfigPath
    Write-Host "[1/4] 已生成默认配置文件: config.json"
} else {
    Write-Host "[1/4] 保留现有配置文件: config.json"
}

Write-Host "[2/4] 正在提取原版图标并编译 AntigravityLauncher.exe..."
& powershell -ExecutionPolicy Bypass -File $BuildScript
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

Write-Host "[3/4] 正在运行本地自检 (--selftest)..."
& $LauncherExe --selftest
if ($LASTEXITCODE -ne 0) {
    Write-Warning "自检返回非零状态 ($LASTEXITCODE)。如果尚未安装 Antigravity 或 Edge，请检查 config.json。"
}

if (-not $NoShortcut) {
    Write-Host "[4/4] 正在创建桌面快捷方式..."
    if ($IncludeStartMenu) {
        & powershell -ExecutionPolicy Bypass -File $ShortcutScript -IncludeStartMenu
    } else {
        & powershell -ExecutionPolicy Bypass -File $ShortcutScript
    }
} else {
    Write-Host "[4/4] 已跳过快捷方式创建 (-NoShortcut)。"
}

Write-Host ""
Write-Host "安装完成！" -ForegroundColor Green
Write-Host "  • 双击桌面上的 Antigravity 图标即可播放开场动画并启动客户端"
Write-Host "  • 仅预览动画（不启动客户端）: .\AntigravityLauncher.exe --preview"
Write-Host "  • 卸载清理: powershell -ExecutionPolicy Bypass -File .\uninstall.ps1"

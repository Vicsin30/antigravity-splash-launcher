<h1 align="center">Antigravity Splash Launcher</h1>

<p align="center">
  为 <strong>Google Antigravity</strong> 打造的 Windows 无损全屏开屏动画启动器。<br/>
  双击桌面图标，先播放 5.8 秒液态极光与 3D 失重粒子开场动画，再平滑进入客户端。
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/Dependencies-Zero%20Runtime-2EA44F?style=flat-square" alt="Zero Dependencies" />
  <img src="https://img.shields.io/badge/Graphics-WebGL2%20%2B%20Canvas2D-8B5CF6?style=flat-square" alt="WebGL2" />
  <img src="https://img.shields.io/badge/License-MIT-blue?style=flat-square" alt="MIT License" />
</p>

<p align="center">
  <a href="#-效果亮点">效果亮点</a> •
  <a href="#-3-步快速开始">快速开始</a> •
  <a href="#-常用自定义configjson">自定义配置</a> •
  <a href="#-工作原理">工作原理</a> •
  <a href="#-卸载与常见问题">卸载与 FAQ</a>
</p>

---

## ✨ 效果亮点

- **无损外置，不改原程序**：不修改、不覆盖 `Antigravity.exe` 或 `app.asar`，官方更新完全不受影响，随时可一键卸载。
- **影院级 5.8 秒开场动画**：
  - **WebGL2 GPU 液态极光**：实时渲染流淌的深空丝绸极光、引力透镜扭曲与点火瞬间的 RGB 色散冲击波。
  - **3D 失重反转粒子**：160 颗 3D 透视粒子先微弱下沉，随后在 `0.75s` 发生重力反转，化作向上涌动的流光拖尾。
  - **三段式 Logo 点亮**：先用等离子激光描边勾勒 Antigravity 拱形轮廓，再点亮四色棱镜填充、变形镜头光晕与双层 3D 陀螺轨道环。
  - **零白屏无缝衔接**：启动时先由原生黑曜石底幕平稳淡入，后台提前拉起客户端，动画结束即平滑切入主窗口。
- **零外部依赖**：基于 Windows 自带的 `.NET Framework 4.x` (`csc.exe`) 与系统 Edge (Kiosk 模式) 运行，无需安装 Node.js 或 Python。
- **支持串联第三方启动器**：如果你平时用汉化启动器或自定义代理脚本打开 Antigravity，也可以直接在 `config.json` 中接管它。

### 5 幕时间轴预览

| 时间 | 阶段 | 视觉表现 |
| :--- | :--- | :--- |
| `0.0s – 0.9s` | **极光苏醒** | 黑曜石底幕无闪白淡入，液态极光展开，3D 粒子下沉后反转上升 |
| `0.9s – 2.2s` | **引力汇聚** | 双色螺旋能量流向中心坍缩，玻璃棱镜汇聚，1.82s 开始激光轮廓描边 |
| `2.2s – 3.0s` | **棱镜点亮** | 四色拱形 Logo 点亮，WebGL 色散冲击波向外扩散，后台静默拉起客户端 |
| `3.0s – 5.0s` | **文字显现** | `ANTIGRAVITY` 逐字光学聚焦显现，3D 陀螺轨道环与微粒持续呼吸 |
| `5.0s – 5.8s` | **失重切入** | 画面轻盈上浮虚化并溶解回黑曜石底色，平滑聚焦 Antigravity 主窗口 |

---

## 🚀 3 步快速开始

> **运行环境**：Windows 10 / 11（系统已自带 Microsoft Edge 与 .NET Framework 4.x，开箱即用）。

### 第一步：下载项目
点击页面右上角 `Code` -> `Download ZIP` 解压到本地任意目录（或者用 Git 克隆）：

```powershell
git clone https://github.com/Vicsin30/antigravity-splash-launcher.git
cd antigravity-splash-launcher
```

### 第二步：一键安装与编译
在项目文件夹中打开 PowerShell，运行安装脚本：

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

脚本会自动完成以下 4 件事：
1. 根据模板生成你的本地配置文件 `config.json`（如果已存在则保留不动）。
2. 从本地 `Antigravity.exe` 提取原版多分辨率图标并编译 `AntigravityLauncher.exe`。
3. 运行 `--selftest` 检查配置、浏览器和本地回环服务是否全部正常。
4. 在桌面生成名为 **Antigravity** 的快捷方式（如需同时放到开始菜单，可追加 `-IncludeStartMenu`）。

### 第三步：双击启动
直接双击桌面上的 **Antigravity** 图标即可！
- **随时跳过动画**：播放期间按 `Esc`、`Space`、`Enter` 或双击屏幕任意位置即可立即跳过并进入客户端。
- **只想预览动画（不启动客户端）**：
  ```powershell
  .\AntigravityLauncher.exe --preview
  ```
  或者直接用浏览器打开 `splash.html`，动画结束后底部会出现 `REPLAY` 按钮。

---

## 🎨 常用自定义（`config.json`）

安装后编辑根目录下的 `config.json` 即可生效（无需重新编译）：

| 配置项 | 作用说明 | 默认值 |
| :--- | :--- | :--- |
| `durationMs` | 开屏动画总时长（毫秒） | `5800` |
| `launchAtMs` | 动画播放到第几毫秒时在后台拉起客户端 | `2600` |
| `title` | 中心主标题文字 | `"ANTIGRAVITY"` |
| `tagline` | 标题下方微标语 | `"BEYOND GRAVITY · AGENT-FIRST"` |
| `enableAudio` | 是否开启 Web Audio 合成的科幻启动音效 | `false` |
| `antigravityPath` | `Antigravity.exe` 路径（留空则自动探测常见安装目录） | `""` |
| `edgePath` | Edge / Chrome 浏览器路径（留空则自动探测） | `""` |
| `fadeInMs` / `fadeOutMs` | 原生黑曜石底幕淡入 / 淡出时长（毫秒） | `140` / `320` |

### 进阶：串联汉化启动器或自定义代理脚本

如果你平时不是直接运行 `Antigravity.exe`，而是通过外部脚本/汉化启动器启动（例如 `launch-antigravity.vbs`），只需填写以下三个字段即可保留原有功能：

```json
{
  "launchTarget": "C:\\Windows\\System32\\wscript.exe",
  "launchArgs": "\"C:\\path\\to\\your-launcher.vbs\" --hans",
  "launchWorkingDir": "C:\\path\\to\\your-launcher-dir"
}
```

> 填写了 `launchTarget` 后，启动器会优先启动它，并自动将你拖放到快捷方式上的文件/文件夹参数继续向后透传。

---

## ⚙️ 工作原理

```mermaid
flowchart LR
    A["双击 Antigravity.lnk"] --> B["原生黑曜石底幕淡入 (#020307)"]
    B --> C["启动本地回环 HTTP 服务"]
    C --> D["独立 Edge Kiosk 全屏渲染 WebGL2 动画"]
    D -->|"2.6s 触发 /launch"| E["后台拉起 Antigravity 客户端"]
    D -->|"5.8s 触发 /done 或按 Esc"| F["Job Object 清理 Edge 进程树"]
    F --> G["置顶并平滑淡出至主窗口"]
```

- **为什么没有白屏闪烁**：由 C# WinForms 原生 `#020307` 窗体先行接管屏幕，Edge 渲染进程使用独立 `.splash-profile` 和 `--no-proxy-server` 启动，同时禁用 Chromium 遮挡休眠。
- **为什么不会残留后台进程**：Edge 进程受 Win32 `Job Object`（`JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE`）托管，启动器退出时系统内核会自动清理全部子进程。

---

## 🧹 卸载与常见问题

### 如何干净卸载？
在项目目录运行卸载脚本即可一键清理桌面/开始菜单快捷方式、`.splash-profile` 缓存和日志文件：

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

随后直接删除本文件夹即可，**不会对原版 Antigravity 造成任何影响**。

### 常见问题（FAQ）

<details>
<summary><strong>1. 运行时只看到黑屏，或者动画没有出现？</strong></summary>

- 先在命令行运行 `.\AntigravityLauncher.exe --selftest` 查看所有检查项是否均为 `True`。
- 查看同目录下的 `launcher.log`（记录了每一步的时间戳与窗口句柄），确认 `httpGetSplash` 和 `httpReady` 是否正常触发。
- 如果本机未安装 Microsoft Edge，可在 `config.json` 中将 `edgePath` 指向 Chrome 可执行文件。
</details>

<details>
<summary><strong>2. 双击时弹出 Windows SmartScreen“已保护你的电脑”？</strong></summary>

本地自编译的可执行文件没有商业代码签名，首次运行时部分系统可能会提示风险。由于本工具是你本机源码直接编译生成，点击 **“更多信息” → “仍要运行”** 即可。
</details>

<details>
<summary><strong>3. 修改了 C# 源码如何重新编译？</strong></summary>

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
</details>

---

## 📁 项目结构

```text
antigravity-splash-launcher/
├── .github/workflows/build.yml   # GitHub Actions 自动构建检查
├── src/
│   └── AntigravityLauncher.cs    # 原生 Windows 启动器源码（C# / WinForms / Win32）
├── splash.html                   # 独立动画页面（WebGL2 Shader + Canvas2D + SVG）
├── config.example.json           # 配置模板（安装时复制为 config.json）
├── install.ps1                   # 一键安装、编译并创建桌面快捷方式
├── build.ps1                     # 图标提取与 csc.exe 编译脚本
├── create-shortcut.ps1           # 单独创建桌面/开始菜单快捷方式
├── uninstall.ps1                 # 一键卸载清理脚本
└── LICENSE                       # MIT 开源协议
```

## 📄 开源协议

本项目基于 [MIT License](LICENSE) 开源。

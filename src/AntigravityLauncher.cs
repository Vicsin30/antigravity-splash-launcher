using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AntigravityLauncher
{
    internal sealed class LauncherConfig
    {
        public string antigravityPath { get; set; }
        public string launchTarget { get; set; }
        public string launchArgs { get; set; }
        public string launchWorkingDir { get; set; }
        public string edgePath { get; set; }
        public int durationMs { get; set; }
        public int launchAtMs { get; set; }
        public string title { get; set; }
        public string subtitle { get; set; }
        public string tagline { get; set; }
        public bool enableAudio { get; set; }
        public int fadeInMs { get; set; }
        public int fadeOutMs { get; set; }
        public int readyTimeoutMs { get; set; }
        public int totalTimeoutMs { get; set; }

        public static LauncherConfig Load(string path)
        {
            var cfg = new LauncherConfig
            {
                antigravityPath = ResolveDefaultAntigravityPath(),
                edgePath = ResolveDefaultEdgePath(),
                durationMs = 5800,
                launchAtMs = 2600,
                title = "ANTIGRAVITY",
                subtitle = "",
                tagline = "BEYOND GRAVITY · AGENT-FIRST",
                enableAudio = false,
                fadeInMs = 140,
                fadeOutMs = 320,
                readyTimeoutMs = 5000,
                totalTimeoutMs = 12000
            };

            string effectivePath = File.Exists(path)
                ? path
                : Path.Combine(Path.GetDirectoryName(path) ?? "", "config.example.json");

            if (File.Exists(effectivePath))
            {
                var json = File.ReadAllText(effectivePath, Encoding.UTF8);
                var ser = new JavaScriptSerializer();
                var loaded = ser.Deserialize<LauncherConfig>(json);
                if (loaded != null)
                {
                    if (!string.IsNullOrWhiteSpace(loaded.antigravityPath)) cfg.antigravityPath = Environment.ExpandEnvironmentVariables(loaded.antigravityPath);
                    if (!string.IsNullOrWhiteSpace(loaded.launchTarget)) cfg.launchTarget = Environment.ExpandEnvironmentVariables(loaded.launchTarget);
                    if (!string.IsNullOrWhiteSpace(loaded.launchArgs)) cfg.launchArgs = Environment.ExpandEnvironmentVariables(loaded.launchArgs);
                    if (!string.IsNullOrWhiteSpace(loaded.launchWorkingDir)) cfg.launchWorkingDir = Environment.ExpandEnvironmentVariables(loaded.launchWorkingDir);
                    if (!string.IsNullOrWhiteSpace(loaded.edgePath)) cfg.edgePath = Environment.ExpandEnvironmentVariables(loaded.edgePath);
                    if (loaded.durationMs > 0) cfg.durationMs = loaded.durationMs;
                    if (loaded.launchAtMs >= 0) cfg.launchAtMs = loaded.launchAtMs;
                    if (!string.IsNullOrWhiteSpace(loaded.title)) cfg.title = loaded.title;
                    if (loaded.subtitle != null) cfg.subtitle = loaded.subtitle;
                    if (!string.IsNullOrWhiteSpace(loaded.tagline)) cfg.tagline = loaded.tagline;
                    cfg.enableAudio = loaded.enableAudio;
                    if (loaded.fadeInMs >= 0) cfg.fadeInMs = loaded.fadeInMs;
                    if (loaded.fadeOutMs >= 0) cfg.fadeOutMs = loaded.fadeOutMs;
                    if (loaded.readyTimeoutMs > 0) cfg.readyTimeoutMs = loaded.readyTimeoutMs;
                    if (loaded.totalTimeoutMs > 0) cfg.totalTimeoutMs = loaded.totalTimeoutMs;
                }
            }

            if (string.IsNullOrWhiteSpace(cfg.antigravityPath) || !File.Exists(cfg.antigravityPath))
            {
                cfg.antigravityPath = ResolveDefaultAntigravityPath();
            }

            if (string.IsNullOrWhiteSpace(cfg.edgePath) || !File.Exists(cfg.edgePath))
            {
                cfg.edgePath = ResolveDefaultEdgePath();
            }

            return cfg;
        }

        private static string ResolveDefaultAntigravityPath()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string[] candidates = new[]
            {
                Path.Combine(local, "Programs", "antigravity", "Antigravity.exe"),
                Path.Combine(local, "Programs", "Antigravity", "Antigravity.exe"),
                Path.Combine(pf, "Antigravity", "Antigravity.exe")
            };
            foreach (var p in candidates)
            {
                if (File.Exists(p)) return p;
            }
            return candidates[0];
        }

        private static string ResolveDefaultEdgePath()
        {
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates = new[]
            {
                Path.Combine(pf86, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(pf, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(pf, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(pf86, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(local, "Google", "Chrome", "Application", "chrome.exe")
            };
            foreach (var p in candidates)
            {
                if (File.Exists(p)) return p;
            }
            return candidates[0];
        }
    }

    internal sealed class Win32JobObject : IDisposable
    {
        private IntPtr _handle;
        private bool _disposed;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetInformationJobObject(IntPtr hJob, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION lpJobObjectInfo, int cbJobObjectInfoLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        private const int JobObjectExtendedLimitInformation = 9;
        private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

        public Win32JobObject()
        {
            _handle = CreateJobObject(IntPtr.Zero, null);
            if (_handle == IntPtr.Zero) return;

            var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
            info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
            int len = Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
            SetInformationJobObject(_handle, JobObjectExtendedLimitInformation, ref info, len);
        }

        public bool IsValid { get { return _handle != IntPtr.Zero; } }

        public bool AddProcess(Process process)
        {
            if (_handle == IntPtr.Zero || process == null) return false;
            try
            {
                return AssignProcessToJobObject(_handle, process.Handle);
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_handle != IntPtr.Zero)
            {
                CloseHandle(_handle);
                _handle = IntPtr.Zero;
            }
        }
    }

    internal sealed class LoopbackServer : IDisposable
    {
        private readonly TcpListener _listener;
        private readonly string _htmlPayload;
        private readonly Action _onGetSplash;
        private readonly Action _onReady;
        private readonly Action _onLaunch;
        private readonly Action _onDone;
        private volatile bool _running;
        private Thread _acceptThread;

        public int Port { get; private set; }

        public LoopbackServer(string splashHtmlPath, LauncherConfig config, Action onGetSplash, Action onReady, Action onLaunch, Action onDone)
        {
            _onGetSplash = onGetSplash;
            _onReady = onReady;
            _onLaunch = onLaunch;
            _onDone = onDone;

            string rawHtml = File.ReadAllText(splashHtmlPath, Encoding.UTF8);
            var ser = new JavaScriptSerializer();
            string configJson = ser.Serialize(new
            {
                durationMs = config.durationMs,
                launchAtMs = config.launchAtMs,
                title = config.title,
                subtitle = config.subtitle,
                tagline = config.tagline,
                enableAudio = config.enableAudio
            });

            string injection = "<script>window.__SPLASH_CONFIG__=" + configJson + ";</script>\n</head>";
            int idx = rawHtml.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            _htmlPayload = idx >= 0
                ? rawHtml.Substring(0, idx) + injection + rawHtml.Substring(idx + 7)
                : rawHtml;

            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _running = true;

            _acceptThread = new Thread(AcceptLoop) { IsBackground = true };
            _acceptThread.Start();
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try
                {
                    TcpClient client = _listener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 2000;
                    client.SendTimeout = 2000;
                    using (var stream = client.GetStream())
                    using (var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true))
                    {
                        string requestLine = reader.ReadLine();
                        if (string.IsNullOrEmpty(requestLine)) return;

                        string line;
                        while (!string.IsNullOrEmpty(line = reader.ReadLine())) { }

                        string[] parts = requestLine.Split(' ');
                        string method = parts.Length > 0 ? parts[0].ToUpperInvariant() : "GET";
                        string rawPath = parts.Length > 1 ? parts[1] : "/";
                        int qIdx = rawPath.IndexOf('?');
                        string path = qIdx >= 0 ? rawPath.Substring(0, qIdx) : rawPath;

                        if (method == "GET" && (path == "/" || path == "/splash.html"))
                        {
                            if (_onGetSplash != null) _onGetSplash();
                            byte[] body = Encoding.UTF8.GetBytes(_htmlPayload);
                            WriteResponse(stream, "200 OK", "text/html; charset=utf-8", body);
                        }
                        else if (method == "POST" && path == "/ready")
                        {
                            if (_onReady != null) _onReady();
                            WriteResponse(stream, "200 OK", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                        }
                        else if (method == "POST" && path == "/launch")
                        {
                            if (_onLaunch != null) _onLaunch();
                            WriteResponse(stream, "200 OK", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                        }
                        else if (method == "POST" && path == "/done")
                        {
                            if (_onDone != null) _onDone();
                            WriteResponse(stream, "200 OK", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                        }
                        else
                        {
                            WriteResponse(stream, "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("not found"));
                        }
                    }
                }
                catch
                {
                    // Ignore transient client disconnects
                }
            }
        }

        private static void WriteResponse(NetworkStream stream, string status, string contentType, byte[] body)
        {
            string header =
                "HTTP/1.1 " + status + "\r\n" +
                "Content-Type: " + contentType + "\r\n" +
                "Content-Length: " + body.Length + "\r\n" +
                "Cache-Control: no-store, no-cache\r\n" +
                "Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            stream.Write(headerBytes, 0, headerBytes.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        public void Dispose()
        {
            _running = false;
            try { _listener.Stop(); } catch { }
        }
    }

    internal sealed class BackdropForm : Form
    {
        public event Action EscapePressed;

        public BackdropForm(Rectangle bounds)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            BackColor = Color.FromArgb(2, 3, 7);
            ShowInTaskbar = false;
            TopMost = true;
            Opacity = 0.0;
            KeyPreview = true;
        }

        protected override bool ShowWithoutActivation { get { return false; } }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape && EscapePressed != null)
            {
                EscapePressed();
            }
        }
    }

    internal static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("kernel32.dll")]
        public static extern bool AttachConsole(int dwProcessId);

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const int SW_SHOW = 5;
        public const int ATTACH_PARENT_PROCESS = -1;
    }

    internal static class Program
    {
        private static int _launchInvoked;
        private static readonly object _logLock = new object();
        private static string _logPath;

        private static void InitLog(string baseDir)
        {
            try
            {
                _logPath = Path.Combine(baseDir, "launcher.log");
                File.WriteAllText(_logPath, "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] start\r\n", Encoding.UTF8);
            }
            catch { }
        }

        private static void Log(string msg)
        {
            if (string.IsNullOrEmpty(_logPath)) return;
            try
            {
                lock (_logLock)
                {
                    File.AppendAllText(_logPath, "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] " + msg + "\r\n", Encoding.UTF8);
                }
            }
            catch { }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            EnableDpiAwareness();

            bool isPreview = false;
            bool isSelfTest = false;
            var forwardArgs = new List<string>();

            foreach (var a in args)
            {
                if (string.Equals(a, "--preview", StringComparison.OrdinalIgnoreCase))
                {
                    isPreview = true;
                }
                else if (string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase))
                {
                    isSelfTest = true;
                }
                else
                {
                    forwardArgs.Add(a);
                }
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string configPath = Path.Combine(baseDir, "config.json");
            string splashPath = Path.Combine(baseDir, "splash.html");
            LauncherConfig config = LauncherConfig.Load(configPath);

            if (isSelfTest)
            {
                return RunSelfTest(config, configPath, splashPath);
            }

            bool hasSplash = File.Exists(splashPath);
            if (!hasSplash || !File.Exists(config.edgePath))
            {
                if (isPreview)
                {
                    MessageBox.Show(
                        hasSplash ? "Preview unavailable: Microsoft Edge was not found."
                                  : "Preview unavailable: splash.html was not found.",
                        "Antigravity Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return 1;
                }

                LaunchAntigravityOnce(config, forwardArgs);
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            RunSplashSequence(baseDir, splashPath, config, isPreview, forwardArgs);
            return 0;
        }

        private static void EnableDpiAwareness()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                if (!NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    NativeMethods.SetProcessDPIAware();
                }
            }
            catch
            {
                try { NativeMethods.SetProcessDPIAware(); } catch { }
            }
        }

        private static int RunSelfTest(LauncherConfig config, string configPath, string splashPath)
        {
            NativeMethods.AttachConsole(NativeMethods.ATTACH_PARENT_PROCESS);
            var checks = new List<string>();
            bool ok = true;

            bool hasConfig = File.Exists(configPath);
            bool hasSplash = File.Exists(splashPath);
            bool hasEdge = File.Exists(config.edgePath);
            bool hasAntigravity = File.Exists(config.antigravityPath);

            checks.Add("config=" + hasConfig);
            checks.Add("splash=" + hasSplash);
            checks.Add("edge=" + hasEdge + " (" + config.edgePath + ")");
            checks.Add("antigravity=" + hasAntigravity + " (" + config.antigravityPath + ")");
            if (!string.IsNullOrWhiteSpace(config.launchTarget))
            {
                bool hasLaunchTarget = File.Exists(config.launchTarget);
                checks.Add("launchTarget=" + hasLaunchTarget + " (" + config.launchTarget + ")");
                ok &= hasLaunchTarget;
            }

            ok &= hasConfig && hasSplash && hasEdge && hasAntigravity;

            bool serverOk = false;
            try
            {
                bool readyHit = false, launchHit = false, doneHit = false;
                using (var srv = new LoopbackServer(splashPath, config, null, () => readyHit = true, () => launchHit = true, () => doneHit = true))
                {
                    using (var wc = new WebClient())
                    {
                        wc.Encoding = Encoding.UTF8;
                        string html = wc.DownloadString("http://127.0.0.1:" + srv.Port + "/?launcher=1");
                        bool hasConfigInject = html.Contains("window.__SPLASH_CONFIG__");
                        wc.UploadString("http://127.0.0.1:" + srv.Port + "/ready", "POST", "");
                        wc.UploadString("http://127.0.0.1:" + srv.Port + "/launch", "POST", "");
                        wc.UploadString("http://127.0.0.1:" + srv.Port + "/done", "POST", "");
                        Thread.Sleep(50);
                        serverOk = hasConfigInject && readyHit && launchHit && doneHit;
                    }
                }
            }
            catch
            {
                serverOk = false;
            }
            checks.Add("loopbackServer=" + serverOk);
            ok &= serverOk;

            bool jobOk = false;
            try
            {
                using (var job = new Win32JobObject())
                {
                    jobOk = job.IsValid;
                }
            }
            catch
            {
                jobOk = false;
            }
            checks.Add("jobObject=" + jobOk);
            ok &= jobOk;

            Console.WriteLine("SELFTEST " + (ok ? "PASS" : "FAIL") + ": " + string.Join("; ", checks.ToArray()));
            return ok ? 0 : 1;
        }

        private static void RunSplashSequence(string baseDir, string splashPath, LauncherConfig config, bool isPreview, List<string> forwardArgs)
        {
            InitLog(baseDir);
            Rectangle screenBounds = Screen.PrimaryScreen.Bounds;
            var getSplashEvent = new ManualResetEventSlim(false);
            var readyEvent = new ManualResetEventSlim(false);
            var doneEvent = new ManualResetEventSlim(false);

            string profileDir = Path.Combine(baseDir, ".splash-profile");
            PrepareEdgeProfile(profileDir);

            using (var backdrop = new BackdropForm(screenBounds))
            using (var job = new Win32JobObject())
            using (var server = new LoopbackServer(
                splashPath,
                config,
                () => { if (!getSplashEvent.IsSet) { getSplashEvent.Set(); Log("httpGetSplash"); } },
                () => { if (!readyEvent.IsSet) { readyEvent.Set(); Log("httpReady"); } },
                () => { Log("httpLaunch"); if (!isPreview) LaunchAntigravityOnce(config, forwardArgs); },
                () => { if (!doneEvent.IsSet) { doneEvent.Set(); Log("httpDone"); } }))
            {
                Log("serverPort=" + server.Port);
                backdrop.EscapePressed += () => { Log("escapePressed"); doneEvent.Set(); };

                backdrop.Show();
                FadeForm(backdrop, 0.0, 1.0, config.fadeInMs);

                string url = "http://127.0.0.1:" + server.Port + "/?launcher=1" + (isPreview ? "&preview=1" : "");
                string edgeArgs =
                    "--kiosk \"" + url + "\" " +
                    "--edge-kiosk-type=fullscreen " +
                    "--user-data-dir=\"" + profileDir + "\" " +
                    "--no-proxy-server " +
                    "--disable-backgrounding-occluded-windows " +
                    "--disable-renderer-backgrounding " +
                    "--no-first-run --no-default-browser-check " +
                    "--disable-session-crashed-bubble --disable-infobars --disable-translate " +
                    "--disable-features=CalculateNativeWinOcclusion,msEdgeFRE,msEdgeSidebarV2,EdgeDiscoverFeed,msHubApps " +
                    "--force-dark-mode --noerrdialogs";

                Process edgeProc = null;
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = config.edgePath,
                        Arguments = edgeArgs,
                        UseShellExecute = false
                    };
                    edgeProc = Process.Start(psi);
                    if (edgeProc != null)
                    {
                        job.AddProcess(edgeProc);
                        Log("edgeLaunched pid=" + edgeProc.Id);
                    }
                }
                catch (Exception ex)
                {
                    Log("edgeLaunchError=" + ex.Message);
                    if (!isPreview) LaunchAntigravityOnce(config, forwardArgs);
                    FadeForm(backdrop, backdrop.Opacity, 0.0, config.fadeOutMs);
                    return;
                }

                // Wait up to min(readyTimeoutMs, 2500) ms for /ready, then unconditionally reveal Edge
                int readyWait = Math.Min(config.readyTimeoutMs, 2500);
                WaitWithMessagePump(readyEvent, readyWait);

                IntPtr edgeHwnd = IntPtr.Zero;
                if (edgeProc != null && !edgeProc.HasExited)
                {
                    edgeHwnd = FindEdgeWindow(edgeProc.Id, 1200);
                }
                Log("edgeHwnd=0x" + edgeHwnd.ToString("X") + " readySet=" + readyEvent.IsSet);

                // Unconditionally drop/hide backdrop so Edge is never trapped behind it
                backdrop.TopMost = false;
                backdrop.Hide();
                Log("backdropHidden");

                if (edgeHwnd != IntPtr.Zero)
                {
                    NativeMethods.ShowWindow(edgeHwnd, NativeMethods.SW_SHOW);
                    NativeMethods.SetWindowPos(
                        edgeHwnd,
                        NativeMethods.HWND_TOPMOST,
                        screenBounds.X,
                        screenBounds.Y,
                        screenBounds.Width,
                        screenBounds.Height,
                        NativeMethods.SWP_SHOWWINDOW);
                    NativeMethods.BringWindowToTop(edgeHwnd);
                    NativeMethods.SetForegroundWindow(edgeHwnd);
                }

                // Wait for /done or watchdog timeout
                int waitBudget = isPreview ? 120000 : config.totalTimeoutMs;
                WaitWithMessagePump(doneEvent, waitBudget);

                // Ensure Antigravity is launched before tearing down splash
                if (!isPreview)
                {
                    LaunchAntigravityOnce(config, forwardArgs);
                }

                // Raise obsidian backdrop above Edge before closing Edge to avoid desktop flash
                backdrop.Opacity = 1.0;
                backdrop.TopMost = true;
                backdrop.Show();
                backdrop.BringToFront();
                PumpFor(100);

                if (edgeProc != null && !edgeProc.HasExited)
                {
                    try
                    {
                        edgeProc.CloseMainWindow();
                        edgeProc.WaitForExit(300);
                    }
                    catch { }
                }

                // Dispose JobObject to guarantee zero orphaned Edge processes
                job.Dispose();

                if (!isPreview)
                {
                    IntPtr agyHwnd = WaitForAntigravityWindow(2500);
                    Log("agyHwnd=0x" + agyHwnd.ToString("X"));
                    if (agyHwnd != IntPtr.Zero)
                    {
                        NativeMethods.ShowWindow(agyHwnd, NativeMethods.SW_SHOW);
                        NativeMethods.SetForegroundWindow(agyHwnd);
                    }
                }

                FadeForm(backdrop, backdrop.Opacity, 0.0, config.fadeOutMs);
                Log("exit");
            }
        }

        private static void PrepareEdgeProfile(string profileDir)
        {
            try
            {
                string defaultDir = Path.Combine(profileDir, "Default");
                Directory.CreateDirectory(defaultDir);

                string firstRun = Path.Combine(profileDir, "First Run");
                if (!File.Exists(firstRun))
                {
                    File.WriteAllText(firstRun, "", Encoding.ASCII);
                }

                string prefsPath = Path.Combine(defaultDir, "Preferences");
                File.WriteAllText(prefsPath, "{\"profile\":{\"exit_type\":\"Normal\",\"exited_cleanly\":true}}", Encoding.UTF8);
            }
            catch
            {
                // Best-effort profile prep
            }
        }

        private static void LaunchAntigravityOnce(LauncherConfig config, List<string> forwardArgs)
        {
            if (Interlocked.Exchange(ref _launchInvoked, 1) != 0) return;

            try
            {
                var quoted = new List<string>();
                foreach (var a in forwardArgs)
                {
                    quoted.Add(QuoteArg(a));
                }
                string extraArgs = string.Join(" ", quoted.ToArray());

                if (!string.IsNullOrWhiteSpace(config.launchTarget) && File.Exists(config.launchTarget))
                {
                    string combinedArgs = string.IsNullOrWhiteSpace(config.launchArgs)
                        ? extraArgs
                        : (string.IsNullOrWhiteSpace(extraArgs) ? config.launchArgs : config.launchArgs + " " + extraArgs);

                    string workDir = !string.IsNullOrWhiteSpace(config.launchWorkingDir) && Directory.Exists(config.launchWorkingDir)
                        ? config.launchWorkingDir
                        : Path.GetDirectoryName(config.launchTarget);

                    var psiCustom = new ProcessStartInfo
                    {
                        FileName = config.launchTarget,
                        Arguments = combinedArgs,
                        UseShellExecute = true,
                        WorkingDirectory = workDir
                    };
                    Process.Start(psiCustom);
                    return;
                }

                if (string.IsNullOrWhiteSpace(config.antigravityPath) || !File.Exists(config.antigravityPath))
                {
                    MessageBox.Show(
                        "Antigravity.exe was not found.\nPlease set \"antigravityPath\" in config.json.",
                        "Antigravity Launcher",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = config.antigravityPath,
                    Arguments = extraArgs,
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(config.antigravityPath)
                };
                Process.Start(psi);
            }
            catch
            {
                // Best-effort launch
            }
        }

        internal static string QuoteArg(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return "\"\"";
            if (arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return arg;

            var result = new StringBuilder();
            result.Append('"');
            int backslashes = 0;
            foreach (char ch in arg)
            {
                if (ch == '\\')
                {
                    backslashes++;
                    continue;
                }

                // Windows parses 2n + 1 backslashes before a quote as n slashes and a literal quote.
                result.Append('\\', ch == '"' ? 2 * backslashes + 1 : backslashes);
                result.Append(ch);
                backslashes = 0;
            }

            // The closing quote must remain a delimiter even when the argument ends in a slash.
            result.Append('\\', 2 * backslashes);
            return result.Append('"').ToString();
        }

        private static IntPtr FindEdgeWindow(int rootPid, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                var edgePids = new HashSet<int> { rootPid };
                try
                {
                    foreach (var p in Process.GetProcessesByName("msedge"))
                    {
                        edgePids.Add(p.Id);
                    }
                }
                catch { }

                IntPtr foundByTitle = IntPtr.Zero;
                IntPtr foundByPid = IntPtr.Zero;
                NativeMethods.EnumWindows((hWnd, lParam) =>
                {
                    if (!NativeMethods.IsWindowVisible(hWnd)) return true;

                    var clsSb = new StringBuilder(64);
                    NativeMethods.GetClassName(hWnd, clsSb, clsSb.Capacity);
                    string cls = clsSb.ToString();
                    if (!cls.StartsWith("Chrome_WidgetWin", StringComparison.Ordinal)) return true;

                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                    var sb = new StringBuilder(256);
                    NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
                    string title = sb.ToString();

                    if (title.IndexOf("Antigravity Splash", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        foundByTitle = hWnd;
                        return false;
                    }
                    if ((int)pid == rootPid || (edgePids.Contains((int)pid) && title.Length > 0))
                    {
                        foundByPid = hWnd;
                    }
                    return true;
                }, IntPtr.Zero);

                if (foundByTitle != IntPtr.Zero) return foundByTitle;
                if (foundByPid != IntPtr.Zero) return foundByPid;
                PumpFor(25);
            }
            return IntPtr.Zero;
        }

        private static IntPtr WaitForAntigravityWindow(int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    var procs = Process.GetProcessesByName("Antigravity");
                    foreach (var p in procs)
                    {
                        if (p.MainWindowHandle != IntPtr.Zero && NativeMethods.IsWindowVisible(p.MainWindowHandle))
                        {
                            return p.MainWindowHandle;
                        }
                    }
                }
                catch { }
                PumpFor(50);
            }
            return IntPtr.Zero;
        }

        private static void WaitWithMessagePump(ManualResetEventSlim ev, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (!ev.IsSet && sw.ElapsedMilliseconds < timeoutMs)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }

        private static void PumpFor(int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                Application.DoEvents();
                Thread.Sleep(12);
            }
        }

        private static void FadeForm(Form form, double from, double to, int durationMs)
        {
            if (durationMs <= 0)
            {
                form.Opacity = to;
                return;
            }
            var sw = Stopwatch.StartNew();
            while (true)
            {
                double p = Math.Min(1.0, sw.ElapsedMilliseconds / (double)durationMs);
                form.Opacity = from + (to - from) * p;
                Application.DoEvents();
                if (p >= 1.0) break;
                Thread.Sleep(10);
            }
        }
    }
}

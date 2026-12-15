$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$AssetsDir = Join-Path $RootDir "assets"
$IcoPath = Join-Path $AssetsDir "antigravity.ico"
$SrcPath = Join-Path $RootDir "src\AntigravityLauncher.cs"
$OutExe = Join-Path $RootDir "AntigravityLauncher.exe"
$ConfigPath = Join-Path $RootDir "config.json"

New-Item -ItemType Directory -Force -Path $AssetsDir | Out-Null

$candidates = @(
    "$env:LOCALAPPDATA\Programs\antigravity\Antigravity.exe",
    "$env:LOCALAPPDATA\Programs\Antigravity\Antigravity.exe",
    "$env:ProgramFiles\Antigravity\Antigravity.exe"
)
$antigravityExe = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (Test-Path $ConfigPath) {
    try {
        $cfg = Get-Content $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($cfg.antigravityPath) {
            $expanded = [Environment]::ExpandEnvironmentVariables($cfg.antigravityPath)
            if (Test-Path $expanded) {
                $antigravityExe = $expanded
            }
        }
    } catch {}
}

$extractorCode = @"
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

public static class PeIconExtractor
{
    private const uint LOAD_LIBRARY_AS_DATAFILE = 0x00000002;
    private static readonly IntPtr RT_ICON = new IntPtr(3);
    private static readonly IntPtr RT_GROUP_ICON = new IntPtr(14);

    private delegate bool EnumResNameProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string lpFileName, IntPtr hFile, uint dwFlags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeLibrary(IntPtr hModule);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumResourceNames(IntPtr hModule, IntPtr lpszType, EnumResNameProc lpEnumFunc, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindResource(IntPtr hModule, IntPtr lpName, IntPtr lpType);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LockResource(IntPtr hResData);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SizeofResource(IntPtr hModule, IntPtr hResInfo);

    private static byte[] ReadResourceBytes(IntPtr hMod, IntPtr name, IntPtr type)
    {
        IntPtr hRes = FindResource(hMod, name, type);
        if (hRes == IntPtr.Zero) return null;
        uint size = SizeofResource(hMod, hRes);
        if (size == 0) return null;
        IntPtr hData = LoadResource(hMod, hRes);
        if (hData == IntPtr.Zero) return null;
        IntPtr ptr = LockResource(hData);
        if (ptr == IntPtr.Zero) return null;
        byte[] buf = new byte[size];
        Marshal.Copy(ptr, buf, 0, (int)size);
        return buf;
    }

    public static bool ExtractFirstIconGroup(string exePath, string outIcoPath)
    {
        IntPtr hMod = LoadLibraryEx(exePath, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE);
        if (hMod == IntPtr.Zero) return false;

        try
        {
            IntPtr firstGroupName = IntPtr.Zero;
            EnumResourceNames(hMod, RT_GROUP_ICON, (m, t, name, lp) =>
            {
                firstGroupName = name;
                return false;
            }, IntPtr.Zero);

            if (firstGroupName == IntPtr.Zero) return false;
            byte[] grp = ReadResourceBytes(hMod, firstGroupName, RT_GROUP_ICON);
            if (grp == null || grp.Length < 6) return false;

            ushort count = BitConverter.ToUInt16(grp, 4);
            var entries = new List<Tuple<byte[], byte[]>>();

            int offset = 6;
            for (int i = 0; i < count; i++)
            {
                if (offset + 14 > grp.Length) break;
                byte[] dirEntry12 = new byte[12];
                Array.Copy(grp, offset, dirEntry12, 0, 12);
                ushort iconId = BitConverter.ToUInt16(grp, offset + 12);
                byte[] iconBytes = ReadResourceBytes(hMod, new IntPtr(iconId), RT_ICON);
                if (iconBytes != null && iconBytes.Length > 0)
                {
                    entries.Add(Tuple.Create(dirEntry12, iconBytes));
                }
                offset += 14;
            }

            if (entries.Count == 0) return false;

            using (var fs = new FileStream(outIcoPath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                // ICONDIR header
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                bw.Write((ushort)entries.Count);

                uint dataOffset = (uint)(6 + entries.Count * 16);
                foreach (var e in entries)
                {
                    bw.Write(e.Item1); // first 12 bytes match GRPICONDIRENTRY
                    bw.Write(dataOffset);
                    dataOffset += (uint)e.Item2.Length;
                }

                foreach (var e in entries)
                {
                    bw.Write(e.Item2);
                }
            }
            return true;
        }
        finally
        {
            FreeLibrary(hMod);
        }
    }
}
"@

$hasIcon = $false
if ($antigravityExe -and (Test-Path $antigravityExe)) {
    Write-Host "Extracting multi-resolution icon from: $antigravityExe"
    Add-Type -TypeDefinition $extractorCode -Language CSharp
    $extracted = [PeIconExtractor]::ExtractFirstIconGroup($antigravityExe, $IcoPath)

    if (-not $extracted -or -not (Test-Path $IcoPath)) {
        Write-Warning "PE icon extraction failed, falling back to ExtractAssociatedIcon..."
        Add-Type -AssemblyName System.Drawing
        $ico = [System.Drawing.Icon]::ExtractAssociatedIcon($antigravityExe)
        $fs = [System.IO.File]::OpenWrite($IcoPath)
        $ico.Save($fs)
        $fs.Close()
    }

    if (Test-Path $IcoPath) {
        $icoInfo = Get-Item $IcoPath
        Write-Host ("Icon ready: {0} ({1} bytes)" -f $IcoPath, $icoInfo.Length)
        $hasIcon = $true
    }
} else {
    Write-Warning "Antigravity.exe not found locally; building without embedded icon (e.g. CI environment)."
}

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "csc.exe not found"
}

Write-Host "Compiling AntigravityLauncher.exe with $csc..."
$cscArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Web.Extensions.dll",
    "/out:$OutExe"
)
if ($hasIcon) {
    $cscArgs += "/win32icon:$IcoPath"
}
$cscArgs += $SrcPath

& $csc @cscArgs

if ($LASTEXITCODE -ne 0) {
    throw "csc.exe compilation failed with exit code $LASTEXITCODE"
}

$exeInfo = Get-Item $OutExe
Write-Host ("Build succeeded: {0} ({1} bytes)" -f $OutExe, $exeInfo.Length)

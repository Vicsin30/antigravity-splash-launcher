// Run from the repository root in a Windows Developer Command Prompt:
// csc /nologo /r:System.Web.Extensions.dll /main:RegressionTests /out:tests\RegressionTests.exe src\AntigravityLauncher.cs tests\RegressionTests.cs
// tests\RegressionTests.exe
using System;
using System.Diagnostics;
using System.Reflection;
using AntigravityLauncher;

internal static class RegressionTests
{
    private static readonly string[] Cases = {
        @"C:\My Folder\", @"C:\My Folder\\", @"C:\plain\", "", "simple",
        "two\twords", "a\"b", "a\\\"b", "a\\\\\"b", @"\\server\shared folder\"
    };

    private static int Main(string[] args)
    {
        // The child receives an index, the argument under test and a sentinel.
        // Compare the actual Windows argv against the original, unquoted value.
        if (args.Length != 0)
        {
            return args.Length == 3 && args[1] == Cases[int.Parse(args[0])] &&
                args[2] == "second" ? 0 : 1;
        }

        string exe = Assembly.GetExecutingAssembly().Location;
        for (int i = 0; i < Cases.Length; i++)
        {
            string commandLine = i + " " + Program.QuoteArg(Cases[i]) + " second";
            var start = new ProcessStartInfo(exe, commandLine) { UseShellExecute = false };
            using (Process child = Process.Start(start))
            {
                child.WaitForExit();
                if (child.ExitCode != 0)
                {
                    Console.Error.WriteLine("Argument round trip failed for case {0}: {1}", i, commandLine);
                    return 1;
                }
            }
        }
        Console.WriteLine("Passed {0} argument round trips.", Cases.Length);
        return 0;
    }
}

using CrossExchange.Doyen.Controllers;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace CrossExchange.Doyen.Utilities
{
    public sealed class ApplicationHelper
    {
        public static bool IsPython3Installed(out string? pythonPath, out string? version)
        {
            pythonPath = null;
            version = null;
            List<string> candidates = new List<string>();
            if(OperatingSystem.IsWindows())
            {
                candidates.AddRange(new[] { "py" }); 
            }
            else if(OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                candidates.AddRange(new[] { "python3", "python" });
            }

            foreach (var exe in candidates)
            {
                try
                {
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = exe,
                            Arguments = "--version",
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        }
                    };

                    process.Start();
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    string result = !string.IsNullOrWhiteSpace(output) ? output : error;
                    if (result.StartsWith("Python 3"))
                    {
                        pythonPath = exe;
                        version = result.Trim();
                        return true;
                    }
                }
                catch
                {
                    // Ignore and try next candidate
                }
            }

            return false;
        }

        public static bool InstallPipDependencies()
        {
            if (ConfigurationController.Instance.AppConfiguration.InstalledPythonDependencies)
            {
                return true;
            }
            if (OperatingSystem.IsWindows())
            {
                if(!RefreshEnvironmentFromRegistry())
                {
                    return false;
                }
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/C py -m pip install --upgrade pip && py -m pip install argparse asyncio grpcio protobuf",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                return process.ExitCode == 0;
            }
            else if (OperatingSystem.IsLinux())
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "sh",
                        Arguments = "-c \"python3 -m pip install --upgrade pip && python3 -m pip install argparse asyncio grpcio protobuf\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode == 0;
            }
            else return false;
        }

        public static bool RefreshEnvironmentFromRegistry()
        {
            try
            {
                if (!OperatingSystem.IsWindows()) return false;
                string machinePath = string.Empty;
                using (var lmKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment", false))
                {
                    if (lmKey != null)
                    {
                        object? val = lmKey.GetValue("Path");
                        if (val != null) machinePath = val.ToString() ?? string.Empty;
                    }
                }

                string userPath = string.Empty;
                using (var cuKey = Registry.CurrentUser.OpenSubKey("Environment", false))
                {
                    if (cuKey != null)
                    {
                        object? val = cuKey.GetValue("Path");
                        if (val != null) userPath = val.ToString() ?? string.Empty;
                    }
                }

                string current = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;

                // Merge registry PATH entries into the current process PATH without duplicating entries.
                string combined = current;
                string[] existingParts = combined.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

                IEnumerable<string> MergeParts(string src)
                {
                    if (string.IsNullOrEmpty(src)) return Array.Empty<string>();
                    return src.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                              .Select(p => p.Trim())
                              .Where(p => !string.IsNullOrEmpty(p));
                }

                foreach (var part in MergeParts(machinePath).Concat(MergeParts(userPath)))
                {
                    bool exists = existingParts.Any(e => string.Equals(e.TrimEnd('\\'), part.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
                    if (!exists)
                    {
                        combined = string.IsNullOrEmpty(combined) ? part : $"{combined};{part}";
                        existingParts = combined.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                    }
                }

                // Set only process-level PATH so we don't alter machine/user environment accidentally.
                Environment.SetEnvironmentVariable("PATH", combined, EnvironmentVariableTarget.Process);
                return true;
            }
            catch(Exception ex)
            {
                return false;
            }
        }

        public static bool StartApplication(string applicationPath, string workingDirectory = "", string arguments = "", string? waitForFileToDisappear = null, int pollIntervalMs = 500, int timeoutMs = 600000, bool shellExecute = false)
        {
            if (string.IsNullOrEmpty(applicationPath)) throw new ArgumentException("Application path cannot be null or empty.", nameof(applicationPath));
            if (!File.Exists(applicationPath)) throw new FileNotFoundException("The specified application was not found.", applicationPath);
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = $@"{applicationPath}",
                Arguments = arguments,
                UseShellExecute = shellExecute,
                WorkingDirectory = string.IsNullOrEmpty(workingDirectory) ? Path.GetDirectoryName(applicationPath) ?? "" : workingDirectory
            };
            var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null) throw new InvalidOperationException("Failed to start process.");

            process.WaitForExit();

            // Optionally poll for a file/folder to disappear (e.g., the app's main exe)
            if (!string.IsNullOrEmpty(waitForFileToDisappear))
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                while (File.Exists(waitForFileToDisappear) && sw.ElapsedMilliseconds < timeoutMs)
                {
                    System.Threading.Thread.Sleep(pollIntervalMs);
                }
                sw.Stop();
                return !File.Exists(waitForFileToDisappear);
            }

            return process.ExitCode == 0;
        }

        internal static string GetOperatingSystem()
        {
            if (OperatingSystem.IsWindows()) return "Windows";
            if (OperatingSystem.IsLinux()) return "Linux";
            if (OperatingSystem.IsMacOS()) return "MacOS";
            return "Unknown";
        }


        internal static string GetArchitecture()
        {
            return RuntimeInformation.OSArchitecture switch
            {
                Architecture.X64 => "x64",
                Architecture.X86 => "x86",
                Architecture.Arm64 => "ARM64",
                Architecture.Arm => "ARM",
                _ => "Unknown"
            };
        }
    }
}

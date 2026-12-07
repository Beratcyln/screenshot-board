using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace ScreenshotBoard.Installer
{
    internal static class ProcessGuard
    {
        public static List<Process> FindRunningInstalledProcesses(string installedExePath)
        {
            var result = new List<Process>();
            if (string.IsNullOrEmpty(installedExePath))
            {
                return result;
            }

            string normalizedTarget = Path.GetFullPath(installedExePath);
            string targetProcessName = Path.GetFileNameWithoutExtension(normalizedTarget);

            Process current = Process.GetCurrentProcess();
            int currentSessionId = current.SessionId;
            int currentPid = current.Id;

            Process[] candidates;
            try
            {
                candidates = Process.GetProcessesByName(targetProcessName);
            }
            catch
            {
                return result;
            }

            foreach (Process p in candidates)
            {
                try
                {
                    if (p.Id == currentPid || p.HasExited)
                    {
                        p.Dispose();
                        continue;
                    }

                    if (p.SessionId != currentSessionId)
                    {
                        p.Dispose();
                        continue;
                    }

                    string modulePath = TryGetMainModulePath(p);
                    if (!string.IsNullOrEmpty(modulePath))
                    {
                        if (string.Equals(Path.GetFullPath(modulePath), normalizedTarget, StringComparison.OrdinalIgnoreCase))
                        {
                            result.Add(p);
                            continue;
                        }
                        p.Dispose();
                        continue;
                    }

                    // Only if MainModule cannot be queried for a same-name process in the same session,
                    // check whether the target file itself is locked by another process.
                    if (IsFileLocked(normalizedTarget))
                    {
                        result.Add(p);
                    }
                    else
                    {
                        p.Dispose();
                    }
                }
                catch
                {
                    p.Dispose();
                }
            }

            return result;
        }

        public static bool EnsureNotRunning(
            string installedExePath,
            bool quiet,
            Func<bool> askUserToExitFromTray)
        {
            while (true)
            {
                List<Process> running = FindRunningInstalledProcesses(installedExePath);
                try
                {
                    if (running.Count == 0 && !IsFileLocked(installedExePath))
                    {
                        return true;
                    }

                    // Attempt graceful IPC close first when supported by the app contract.
                    if (running.Count > 0 && TryRequestGracefulIpcClose(running, 3000))
                    {
                        DisposeProcesses(running);
                        running = FindRunningInstalledProcesses(installedExePath);
                        if (running.Count == 0 && !IsFileLocked(installedExePath))
                        {
                            return true;
                        }
                    }

                    if (quiet || askUserToExitFromTray == null)
                    {
                        return false;
                    }

                    if (!askUserToExitFromTray())
                    {
                        return false;
                    }
                }
                finally
                {
                    DisposeProcesses(running);
                }
            }
        }

        /// <summary>
        /// Hook for graceful IPC close when the installed ScreenshotBoard build exposes one.
        /// Never force-kills any process.
        /// </summary>
        private static bool TryRequestGracefulIpcClose(List<Process> runningProcesses, int timeoutMs)
        {
            // Pending IPC close contract check against src/; currently returns false so the user
            // is safely asked to exit from the system tray icon.
            return false;
        }

        public static bool IsFileLocked(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return false;
            }

            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    return false;
                }
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }

        private static string TryGetMainModulePath(Process p)
        {
            try
            {
                if (p.MainModule != null)
                {
                    return p.MainModule.FileName;
                }
            }
            catch
            {
            }
            return null;
        }

        private static void DisposeProcesses(List<Process> procs)
        {
            if (procs == null) return;
            foreach (Process p in procs)
            {
                try { p.Dispose(); } catch { }
            }
            procs.Clear();
        }
    }
}

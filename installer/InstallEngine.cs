using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace ScreenshotBoard.Installer
{
    internal sealed class InstallPaths
    {
        public string InstallDir { get; private set; }
        public string InstalledExePath { get; private set; }
        public string UninstallerExePath { get; private set; }
        public string StartMenuDir { get; private set; }
        public string ShortcutPath { get; private set; }
        public string OtherShortcutPath { get; private set; }
        public bool UseRealRegistry { get; private set; }
        public string RegistryAuditPath { get; private set; }

        public const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string UninstallSubKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Strings.AppId;

        private InstallPaths()
        {
        }

        public static InstallPaths CreateDefault()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string installDir = Path.Combine(Path.Combine(localAppData, "Programs"), Strings.AppId);
            string startMenuDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            return Build(installDir, startMenuDir, true, null);
        }

        public static InstallPaths CreateSandbox(string sandboxRoot)
        {
            string fullRoot = Path.GetFullPath(sandboxRoot);
            string installDir = Path.Combine(Path.Combine(fullRoot, "Programs"), Strings.AppId);
            string startMenuDir = Path.Combine(Path.Combine(fullRoot, "StartMenu"), "Programs");
            string auditPath = Path.Combine(fullRoot, "registry-ops.log");
            return Build(installDir, startMenuDir, false, auditPath);
        }

        private static InstallPaths Build(string installDir, string startMenuDir, bool useRealRegistry, string registryAuditPath)
        {
            var p = new InstallPaths();
            p.InstallDir = installDir;
            p.InstalledExePath = Path.Combine(installDir, Strings.ExeFileName);
            p.UninstallerExePath = Path.Combine(installDir, Strings.UninstallerFileName);
            p.StartMenuDir = startMenuDir;
            p.ShortcutPath = Path.Combine(startMenuDir, Strings.ShortcutName);
            p.OtherShortcutPath = Path.Combine(startMenuDir, Strings.OtherShortcutName);
            p.UseRealRegistry = useRealRegistry;
            p.RegistryAuditPath = registryAuditPath;
            return p;
        }
    }

    internal enum OperationStatus
    {
        Success = 0,
        Error = 1,
        AppRunning = 2,
        Cancelled = 3
    }

    internal sealed class OperationResult
    {
        public OperationStatus Status { get; set; }
        public string Message { get; set; }
    }

    internal static class InstallEngine
    {
        public static bool VerifyEmbeddedPayload(out long payloadBytes, out string error)
        {
            payloadBytes = 0;
            error = null;

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(Strings.PayloadResourceName))
            {
                if (stream == null)
                {
                    error = Strings.ErrorPayloadMissing;
                    return false;
                }

                payloadBytes = stream.Length;
                if (payloadBytes < 64)
                {
                    error = Strings.ErrorPayloadMissing;
                    return false;
                }

                int b0 = stream.ReadByte();
                int b1 = stream.ReadByte();
                if (b0 != 0x4D || b1 != 0x5A)
                {
                    error = Strings.ErrorPayloadMissing;
                    return false;
                }
            }

            return true;
        }

        public static string GetEmbeddedVersion()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            object[] attrs = asm.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
            if (attrs != null && attrs.Length > 0)
            {
                var infoAttr = attrs[0] as AssemblyInformationalVersionAttribute;
                if (infoAttr != null && !string.IsNullOrEmpty(infoAttr.InformationalVersion))
                {
                    return infoAttr.InformationalVersion.Trim();
                }
            }

            Version ver = asm.GetName().Version;
            return ver != null ? ver.ToString() : "1.0.0.0";
        }

        public static OperationResult Install(
            InstallPaths paths,
            bool enableStartup,
            bool quiet,
            Action<int, string> reportProgress,
            Func<bool> askUserToExitTray)
        {
            try
            {
                Report(reportProgress, 10, Strings.StatusCheckingRunning);

                long payloadSize;
                string payloadError;
                if (!VerifyEmbeddedPayload(out payloadSize, out payloadError))
                {
                    return new OperationResult { Status = OperationStatus.Error, Message = payloadError };
                }

                if (!ProcessGuard.EnsureNotRunning(paths.InstalledExePath, quiet, askUserToExitTray))
                {
                    return new OperationResult
                    {
                        Status = OperationStatus.AppRunning,
                        Message = Strings.ErrorAppRunningQuiet
                    };
                }

                Report(reportProgress, 35, Strings.StatusExtracting);
                Directory.CreateDirectory(paths.InstallDir);
                CleanupRetiredUninstallers(paths);
                CleanupTempFiles(paths);

                ExtractPayloadAtomic(paths.InstalledExePath);
                CopyUninstallerAtomic(paths.UninstallerExePath);
                CopyEmbeddedFile(Path.Combine(paths.InstallDir, "ScreenshotBoard-LICENSE.txt"), "ScreenshotBoard.License");

                Report(reportProgress, 65, Strings.StatusShortcuts);
                DeleteFileIfExists(paths.OtherShortcutPath);
                ShortcutHelper.CreateShortcut(
                    paths.ShortcutPath,
                    paths.InstalledExePath,
                    paths.InstallDir,
                    Strings.ProductName,
                    paths.InstalledExePath);

                UpdateStartupRegistration(paths, enableStartup);

                Report(reportProgress, 85, Strings.StatusRegistering);
                UpdateUninstallRegistration(paths);

                Report(reportProgress, 100, Strings.StatusInstallDone);
                return new OperationResult
                {
                    Status = OperationStatus.Success,
                    Message = Strings.StatusInstallDone
                };
            }
            catch (IOException ex)
            {
                return new OperationResult { Status = OperationStatus.Error, Message = Strings.ErrorGeneric + ex.Message };
            }
            catch (UnauthorizedAccessException ex)
            {
                return new OperationResult { Status = OperationStatus.Error, Message = Strings.ErrorGeneric + ex.Message };
            }
            catch (Exception ex)
            {
                return new OperationResult { Status = OperationStatus.Error, Message = Strings.ErrorGeneric + ex.Message };
            }
        }

        public static OperationResult Uninstall(
            InstallPaths paths,
            bool quiet,
            Action<int, string> reportProgress,
            Func<bool> askUserToExitTray)
        {
            try
            {
                Report(reportProgress, 15, Strings.StatusCheckingRunning);

                if (!ProcessGuard.EnsureNotRunning(paths.InstalledExePath, quiet, askUserToExitTray))
                {
                    return new OperationResult
                    {
                        Status = OperationStatus.AppRunning,
                        Message = Strings.ErrorAppRunningQuiet
                    };
                }

                Report(reportProgress, 45, Strings.StatusRemovingFiles);
                DeleteFileIfExists(paths.ShortcutPath);
                DeleteFileIfExists(paths.OtherShortcutPath);
                DeleteFileIfExists(paths.InstalledExePath);
                DeleteFileIfExists(Path.Combine(paths.InstallDir, "ScreenshotBoard-LICENSE.txt"));
                CleanupTempFiles(paths);

                string selfPath = GetCurrentExecutablePath();
                bool runningFromInstalledUninstaller =
                    !string.IsNullOrEmpty(selfPath) &&
                    string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(paths.UninstallerExePath), StringComparison.OrdinalIgnoreCase);

                if (runningFromInstalledUninstaller)
                {
                    RetireRunningUninstaller(paths);
                }
                else
                {
                    DeleteFileIfExists(paths.UninstallerExePath);
                    TryRemoveDirectoryIfEmpty(paths.InstallDir);
                }

                Report(reportProgress, 85, Strings.StatusRemovingRegistry);
                RemoveRegistryEntries(paths);
                Report(reportProgress, 100, Strings.StatusUninstallDone);
                return new OperationResult
                {
                    Status = OperationStatus.Success,
                    Message = Strings.StatusUninstallDone
                };
            }
            catch (Exception ex)
            {
                return new OperationResult { Status = OperationStatus.Error, Message = Strings.ErrorGeneric + ex.Message };
            }
        }

        private static void ExtractPayloadAtomic(string targetPath)
        {
            CopyEmbeddedFile(targetPath, Strings.PayloadResourceName);
        }

        private static void CopyEmbeddedFile(string targetPath, string resourceName)
        {
            string tmpPath = targetPath + ".tmp";
            string bakPath = targetPath + ".bak";

            DeleteFileIfExists(tmpPath);
            DeleteFileIfExists(bakPath);

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream src = asm.GetManifestResourceStream(resourceName))
            {
                if (src == null)
                {
                    throw new InvalidOperationException(Strings.ErrorPayloadMissing);
                }

                using (FileStream dst = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    src.CopyTo(dst);
                    dst.Flush(true);
                }
            }

            ReplaceFileAtomic(tmpPath, targetPath, bakPath);
        }

        private static void CopyUninstallerAtomic(string targetPath)
        {
            string selfPath = GetCurrentExecutablePath();
            if (string.IsNullOrEmpty(selfPath) || !File.Exists(selfPath))
            {
                return;
            }

            if (string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string tmpPath = targetPath + ".tmp";
            string bakPath = targetPath + ".bak";
            DeleteFileIfExists(tmpPath);
            DeleteFileIfExists(bakPath);

            File.Copy(selfPath, tmpPath, true);
            ReplaceFileAtomic(tmpPath, targetPath, bakPath);
        }

        private static void ReplaceFileAtomic(string tmpPath, string targetPath, string bakPath)
        {
            if (File.Exists(targetPath))
            {
                File.Replace(tmpPath, targetPath, bakPath);
                DeleteFileIfExists(bakPath);
            }
            else
                File.Move(tmpPath, targetPath);
        }

        private static void UpdateStartupRegistration(InstallPaths paths, bool enableStartup)
        {
            string runValue = "\"" + paths.InstalledExePath + "\" --tray";
            if (!paths.UseRealRegistry)
            {
                AppendAudit(paths, enableStartup
                    ? string.Format("SET HKCU\\{0} [{1}] = {2}", InstallPaths.RunSubKey, Strings.RunValueName, runValue)
                    : string.Format("DELETE HKCU\\{0} [{1}]", InstallPaths.RunSubKey, Strings.RunValueName));
                return;
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(InstallPaths.RunSubKey))
            {
                if (key == null) return;
                if (enableStartup)
                {
                    key.SetValue(Strings.RunValueName, runValue, RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(Strings.RunValueName, false);
                }
            }
        }

        private static void UpdateUninstallRegistration(InstallPaths paths)
        {
            string version = ReadDisplayVersion(paths.InstalledExePath);
            long totalBytes = 0;
            if (File.Exists(paths.InstalledExePath)) totalBytes += new FileInfo(paths.InstalledExePath).Length;
            if (File.Exists(paths.UninstallerExePath)) totalBytes += new FileInfo(paths.UninstallerExePath).Length;
            int estimatedKb = (int)Math.Max(1L, (totalBytes + 1023L) / 1024L);

            string uninstallCmd = "\"" + paths.UninstallerExePath + "\" --uninstall";
            string quietUninstallCmd = "\"" + paths.UninstallerExePath + "\" --uninstall --quiet";
            string displayIcon = paths.InstalledExePath + ",0";
            string installDate = DateTime.Now.ToString("yyyyMMdd");

            if (!paths.UseRealRegistry)
            {
                AppendAudit(paths, string.Format("SET HKCU\\{0} DisplayName={1} DisplayVersion={2} InstallLocation={3} UninstallString={4} QuietUninstallString={5}",
                    InstallPaths.UninstallSubKey, Strings.ProductName, version, paths.InstallDir, uninstallCmd, quietUninstallCmd));
                return;
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(InstallPaths.UninstallSubKey))
            {
                if (key == null) return;
                key.SetValue("DisplayName", Strings.ProductName, RegistryValueKind.String);
                key.SetValue("DisplayIcon", displayIcon, RegistryValueKind.String);
                key.SetValue("DisplayVersion", version, RegistryValueKind.String);
                key.SetValue("Publisher", Strings.Publisher, RegistryValueKind.String);
                key.SetValue("InstallLocation", paths.InstallDir, RegistryValueKind.String);
                key.SetValue("UninstallString", uninstallCmd, RegistryValueKind.String);
                key.SetValue("QuietUninstallString", quietUninstallCmd, RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", estimatedKb, RegistryValueKind.DWord);
                key.SetValue("InstallDate", installDate, RegistryValueKind.String);
            }
        }

        private static void RemoveRegistryEntries(InstallPaths paths)
        {
            if (!paths.UseRealRegistry)
            {
                AppendAudit(paths, string.Format("DELETE HKCU\\{0} [{1}]", InstallPaths.RunSubKey, Strings.RunValueName));
                AppendAudit(paths, string.Format("DELETE TREE HKCU\\{0}", InstallPaths.UninstallSubKey));
                return;
            }

            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(InstallPaths.RunSubKey, true))
                {
                    if (runKey != null)
                    {
                        runKey.DeleteValue(Strings.RunValueName, false);
                    }
                }
            }
            catch
            {
            }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(InstallPaths.UninstallSubKey, false);
            }
            catch
            {
            }
        }

        private static string ReadDisplayVersion(string installedExePath)
        {
            try
            {
                if (File.Exists(installedExePath))
                {
                    FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(installedExePath);
                    if (!string.IsNullOrEmpty(fvi.ProductVersion)) return fvi.ProductVersion.Trim();
                    if (!string.IsNullOrEmpty(fvi.FileVersion)) return fvi.FileVersion.Trim();
                }
            }
            catch
            {
            }
            return GetEmbeddedVersion();
        }

        private static string CleanupDirectory(InstallPaths paths)
        {
            string root = paths.UseRealRegistry
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp")
                : Path.Combine(Path.GetDirectoryName(paths.InstallDir), "Temp");
            return Path.Combine(root, "ScreenshotBoard");
        }

        private static void RetireRunningUninstaller(InstallPaths paths)
        {
            // Windows can rename a running executable on its own volume. The retired copy
            // stays in the per-user temporary area and can be removed after this process exits.
            string directory = CleanupDirectory(paths);
            Directory.CreateDirectory(directory);
            string retired = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".exe");
            File.Move(paths.UninstallerExePath, retired);
            TryRemoveDirectoryIfEmpty(paths.InstallDir);
        }

        private static void CleanupRetiredUninstallers(InstallPaths paths)
        {
            string directory = CleanupDirectory(paths);
            if (!Directory.Exists(directory)) return;
            try
            {
                foreach (string file in Directory.EnumerateFiles(directory, "*.exe"))
                {
                    Guid retired;
                    if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out retired)) continue;
                    try { DeleteFileIfExists(file); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void CleanupTempFiles(InstallPaths paths)
        {
            foreach (string file in new[] { paths.InstalledExePath, paths.UninstallerExePath, Path.Combine(paths.InstallDir, "ScreenshotBoard-LICENSE.txt") })
            {
                DeleteFileIfExists(file + ".tmp");
                DeleteFileIfExists(file + ".bak");
            }
        }

        private static void DeleteFileIfExists(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }

        private static void TryRemoveDirectoryIfEmpty(string dir)
        {
            try
            {
                if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0)
                {
                    Directory.Delete(dir, false);
                }
            }
            catch
            {
            }
        }

        private static string GetCurrentExecutablePath()
        {
            try
            {
                string loc = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(loc)) return loc;
            }
            catch
            {
            }
            try
            {
                return Process.GetCurrentProcess().MainModule.FileName;
            }
            catch
            {
                return null;
            }
        }

        private static void AppendAudit(InstallPaths paths, string line)
        {
            if (string.IsNullOrEmpty(paths.RegistryAuditPath)) return;
            string dir = Path.GetDirectoryName(paths.RegistryAuditPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllText(paths.RegistryAuditPath, line + Environment.NewLine, Encoding.UTF8);
        }

        private static void Report(Action<int, string> reportProgress, int pct, string message)
        {
            if (reportProgress != null)
            {
                reportProgress(pct, message);
            }
        }
    }
}

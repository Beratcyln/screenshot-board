using System;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace ScreenshotBoard.Installer
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool uninstall = IsUninstallerExecutable();
            bool quiet = false;
            bool enableStartup = true;
            bool verifyPayload = false;
            string sandboxRoot = null;

            if (args != null)
            {
                foreach (string raw in args)
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    string arg = raw.Trim();

                    if (arg.Equals("--uninstall", StringComparison.OrdinalIgnoreCase) ||
                        arg.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) ||
                        arg.Equals("-uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        uninstall = true;
                    }
                    else if (arg.Equals("--quiet", StringComparison.OrdinalIgnoreCase) ||
                             arg.Equals("/quiet", StringComparison.OrdinalIgnoreCase) ||
                             arg.Equals("/S", StringComparison.OrdinalIgnoreCase) ||
                             arg.Equals("-q", StringComparison.OrdinalIgnoreCase))
                    {
                        quiet = true;
                    }
                    else if (arg.Equals("--no-startup", StringComparison.OrdinalIgnoreCase) ||
                             arg.Equals("/no-startup", StringComparison.OrdinalIgnoreCase))
                    {
                        enableStartup = false;
                    }
                    else if (arg.Equals("--verify-payload", StringComparison.OrdinalIgnoreCase) ||
                             arg.Equals("--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        verifyPayload = true;
                    }
                    else if (arg.StartsWith("--smoke-test:", StringComparison.OrdinalIgnoreCase))
                    {
                        sandboxRoot = arg.Substring("--smoke-test:".Length).Trim('"');
                    }
                }
            }

            InstallPaths paths = string.IsNullOrEmpty(sandboxRoot)
                ? InstallPaths.CreateDefault()
                : InstallPaths.CreateSandbox(sandboxRoot);

            if (verifyPayload)
            {
                long payloadBytes;
                string payloadError;
                bool ok = InstallEngine.VerifyEmbeddedPayload(out payloadBytes, out payloadError);
                Console.WriteLine("Lang={0};Product={1};AppId={2};PayloadBytes={3};Ok={4}",
                    Strings.LangCode, Strings.ProductName, Strings.AppId, payloadBytes, ok);
                if (!ok)
                {
                    Console.Error.WriteLine(payloadError);
                    return (int)OperationStatus.Error;
                }
                return (int)OperationStatus.Success;
            }

            string user;
            using (var identity = WindowsIdentity.GetCurrent())
                user = identity.User.Value;
            bool acquired;
            using (var gate = new Mutex(true, @"Local\ScreenshotBoard.Setup." + user, out acquired))
            {
                if (!acquired)
                {
                    string message = Strings.LangCode == "tr"
                        ? "Başka bir Fotoğraf Panosu kurulumu veya kaldırma işlemi açık."
                        : "Another Screenshot Board setup or uninstall window is already open.";
                    if (quiet) Console.Error.WriteLine(message);
                    else MessageBox.Show(message, Strings.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return (int)OperationStatus.Error;
                }

                try { return Run(paths, uninstall, enableStartup, quiet); }
                finally { gate.ReleaseMutex(); }
            }
        }

        private static int Run(InstallPaths paths, bool uninstall, bool enableStartup, bool quiet)
        {
            if (quiet)
            {
                OperationResult res = uninstall
                    ? InstallEngine.Uninstall(paths, true, null, null)
                    : InstallEngine.Install(paths, enableStartup, true, null, null);

                if (res.Status != OperationStatus.Success)
                {
                    Console.Error.WriteLine(res.Message);
                }
                else
                {
                    Console.WriteLine(res.Message);
                }
                return (int)res.Status;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new SetupForm(paths, uninstall))
            {
                Application.Run(form);
                return form.ExitCode;
            }
        }

        private static bool IsUninstallerExecutable()
        {
            try
            {
                string exeName = Path.GetFileNameWithoutExtension(
                    typeof(Program).Assembly.Location);
                return string.Equals(exeName, "Uninstall", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}

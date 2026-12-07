using System;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Interop;

namespace ScreenshotBoard
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            bool background = args.Any(argument => string.Equals(argument, "--tray", StringComparison.OrdinalIgnoreCase));
            string user;
            using (var identity = WindowsIdentity.GetCurrent())
                user = identity.User.Value;
            string key = @"Local\ScreenshotBoard." + user;

            bool firstInstance;
            using (var instance = new Mutex(true, key, out firstInstance))
            using (var openBoard = new EventWaitHandle(false, EventResetMode.AutoReset, key + ".Open"))
            {
                if (!firstInstance)
                {
                    if (!background)
                        openBoard.Set();
                    return;
                }

                try
                {
                    Run(background, openBoard);
                }
                finally
                {
                    instance.ReleaseMutex();
                }
            }
        }

        private static void Run(bool background, EventWaitHandle openBoard)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            var window = new MainWindow();
            app.MainWindow = window;

            // Create the message target for the hotkey without showing the board.
            new WindowInteropHelper(window).EnsureHandle();
            var openListener = ThreadPool.RegisterWaitForSingleObject(openBoard, (state, timedOut) =>
            {
                if (!window.Dispatcher.HasShutdownStarted)
                    window.Dispatcher.BeginInvoke(new Action(window.ShowPanel));
            }, null, Timeout.Infinite, false);
            try
            {
                if (!background)
                    window.ShowPanel();
                app.Run();
            }
            finally
            {
                openListener.Unregister(null);
            }
        }
    }
}

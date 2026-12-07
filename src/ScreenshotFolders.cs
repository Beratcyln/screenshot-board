using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace ScreenshotBoard
{
    internal static class ScreenshotFolders
    {
        private const uint DoNotVerify = 0x4000;
        private const string EnglishName = "Screenshots";
        private const string TurkishName = "Ekran Görüntüleri";

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath(ref Guid folder, uint flags, IntPtr token, out IntPtr path);

        public static string DefaultPath()
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures,
                Environment.SpecialFolderOption.DoNotVerify);
            return Select(pictures, ShellPath(), CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "tr");
        }

        internal static string Select(string pictures, string knownFolder, bool turkishWindows)
        {
            if (Directory.Exists(knownFolder))
                return knownFolder;

            if (!string.IsNullOrWhiteSpace(pictures))
            {
                string first = Path.Combine(pictures, turkishWindows ? TurkishName : EnglishName);
                string second = Path.Combine(pictures, turkishWindows ? EnglishName : TurkishName);
                if (Directory.Exists(first))
                    return first;
                if (Directory.Exists(second))
                    return second;
                if (string.IsNullOrWhiteSpace(knownFolder))
                    return first;
            }

            return knownFolder ?? string.Empty;
        }

        private static string ShellPath()
        {
            var folder = new Guid("B7BEDE81-DF94-4682-A7D8-57A52620B86F");
            IntPtr path = IntPtr.Zero;
            try
            {
                return SHGetKnownFolderPath(ref folder, DoNotVerify, IntPtr.Zero, out path) == 0
                    ? Marshal.PtrToStringUni(path)
                    : null;
            }
            finally
            {
                if (path != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(path);
            }
        }
    }
}

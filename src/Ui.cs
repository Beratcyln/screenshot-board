using System.Reflection;

#if TURKISH
[assembly: AssemblyTitle("Fotoğraf Panosu")]
[assembly: AssemblyProduct("Fotoğraf Panosu")]
#else
[assembly: AssemblyTitle("Screenshot Board")]
[assembly: AssemblyProduct("Screenshot Board")]
#endif
[assembly: AssemblyDescription("A local Windows screenshot board")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace ScreenshotBoard
{
    internal static class Ui
    {
#if TURKISH
        public const bool IsTurkish = true;
#else
        public const bool IsTurkish = false;
#endif

        public static string AppName { get { return Text("Fotoğraf Panosu", "Screenshot Board"); } }

        public static string Text(string turkish, string english)
        {
            return IsTurkish ? turkish : english;
        }
    }
}

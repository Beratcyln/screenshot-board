# Screenshot Board

[Read in Turkish](README.tr.md)

Screenshot Board puts recent screenshots one shortcut away. It lives in the Windows notification area. Choose the English or Turkish installer on the [Releases page](../../releases/latest). Both installers provide the same features and use the same installation and settings.

## Install and use

1. Download one installer and run it. Installation is per user and does not require administrator rights.
2. Press **Alt+X** to show or hide the board. You can also click its notification area icon or search for **Screenshot Board** in Start.
3. Click a screenshot to copy it, double-click to open it, or drag it into another application to share the file. Pin screenshots to keep them in **Saved**.

The installer enables **Start with Windows**. At sign-in the app starts in the background, leaving the board hidden. Use the notification area menu to turn this off, change an occupied shortcut, or exit the app.

The board checks the Windows Screenshots location first, including a redirected location. It also recognizes **Screenshots** and **Ekran Görüntüleri** in your Pictures folder. Use **Choose folder** for a custom location or **Use default folder** to restore automatic detection.

Uninstall from **Settings → Apps → Installed apps**. Your screenshots and preferences are kept. Both installer languages replace the same app, so you can switch languages by running the other installer.

Requires Windows 10 or 11 with .NET Framework 4.8. The release installers are unsigned, so Windows may display an unknown-publisher prompt. Verify downloads against the release checksums.

## Build

Run the following from PowerShell on Windows. The scripts use the .NET Framework C# compiler already present on the machine.

~~~powershell
.\scripts\Build-App.ps1
.\scripts\Build-Installers.ps1
~~~

<p align="center"><img src="assets/logo.png" width="64" height="64" alt="Screenshot Board icon"></p>

<h1 align="center">Screenshot Board for Windows</h1>

<p align="center">Find and copy your recent screenshots without opening File Explorer.</p>

<p align="center"><a href="https://github.com/sabitberatceylan-cyber/screenshot-board/releases/latest/download/ScreenshotBoard-Setup-en.exe"><strong>Download for Windows (English)</strong></a> · <a href="https://github.com/sabitberatceylan-cyber/screenshot-board/releases/latest/download/ScreenshotBoard-Setup-tr.exe"><strong>Windows için indir (Türkçe)</strong></a></p>

[Türkçe kılavuz](README.tr.md) · [Release notes and checksums](https://github.com/sabitberatceylan-cyber/screenshot-board/releases/latest)

## What it does

Press **Alt+X** to open a small board with your latest screenshots. Click a screenshot to copy it, then paste it into a chat, email, or document. The board updates when new screenshots arrive and works with the screenshot folder you already use.

## Install and use

1. Download one installer and run it. Installation is per user and does not require administrator rights.
2. Press **Alt+X** to show or hide the board. You can also click its notification area icon or search for **Screenshot Board** in Start.
3. Click a screenshot to copy it, double-click to open it, or drag it into another application to share the file. Pin screenshots to keep them in **Saved**.

The installer closes automatically after a successful installation. By default, the app starts in the notification area with the board hidden, both after setup and at sign-in. Use the notification area menu to change startup or the shortcut, choose a different folder, or exit the app.

The board checks the Windows Screenshots location first, including a redirected location. It also recognizes **Screenshots** and **Ekran Görüntüleri** in your Pictures folder. Use **Choose folder** for a custom location or **Use default folder** to restore automatic detection.

Uninstall from **Settings → Apps → Installed apps**. Your screenshots and preferences are kept. Both installer languages replace the same app, so you can switch languages by running the other installer.

Requires Windows 10 or 11 with .NET Framework 4.8. The release installers are unsigned, so Windows may display an unknown-publisher prompt. Verify downloads against the release checksums.

## Build

Run the following from PowerShell on Windows. The scripts use the .NET Framework C# compiler already present on the machine.

~~~powershell
.\scripts\Build-App.ps1
.\scripts\Build-Installers.ps1
~~~

## License

Released under the [MIT License](LICENSE).

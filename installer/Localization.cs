using System;

namespace ScreenshotBoard.Installer
{
    internal static class Strings
    {
        public const string AppId = "ScreenshotBoard";
        public const string ExeFileName = "ScreenshotBoard.exe";
        public const string UninstallerFileName = "Uninstall.exe";
        public const string RunValueName = "ScreenshotBoard";
        public const string PayloadResourceName = "ScreenshotBoard.Payload";
        public const string IconResourceName = "ScreenshotBoard.Icon";

#if LANG_TR
        public const string LangCode = "tr";
        public const string ProductName = "Fotoğraf Panosu";
        public const string Publisher = "Fotoğraf Panosu";
        public const string ShortcutName = "Fotoğraf Panosu.lnk";
        public const string OtherShortcutName = "Screenshot Board.lnk";

        public const string SetupTitle = "Fotoğraf Panosu Kurulumu";
        public const string UninstallTitle = "Fotoğraf Panosu Kaldırma";
        public const string SetupSubtitle = "Ekran görüntülerinize hızlı erişim için kullanıcı başına kurulum (yönetici izni gerekmez).";
        public const string UninstallSubtitle = "Fotoğraf Panosu yalnızca uygulama dosyaları ve kısayollarından kaldırılır. Fotoğraflarınız ve ayarlarınız korunur.";
        public const string InstallFolderLabel = "Kurulum klasörü:";
        public const string CheckStartup = "Windows açılışında tepside otomatik başlat";
        public const string CheckLaunchAfter = "Kurulumdan sonra Fotoğraf Panosu'nu başlat";
        public const string InstallButton = "Kur";
        public const string ReinstallButton = "Güncelle / Kur";
        public const string UninstallButton = "Kaldır";
        public const string CloseButton = "Kapat";
        public const string CancelButton = "İptal";

        public const string StatusReadyInstall = "Kuruluma hazır.";
        public const string StatusReadyUpdate = "Mevcut kurulum bulundu; aynı ürün klasörüne güncellenecek.";
        public const string StatusReadyUninstall = "Fotoğraf Panosu'nu kaldırmaya hazır.";
        public const string StatusCheckingRunning = "Çalışan uygulama kontrol ediliyor...";
        public const string StatusExtracting = "Uygulama dosyaları kopyalanıyor...";
        public const string StatusShortcuts = "Başlat Menüsü kısayolu ve başlangıç kaydı güncelleniyor...";
        public const string StatusRegistering = "Yüklü uygulamalar kaydı güncelleniyor...";
        public const string StatusRemovingFiles = "Uygulama dosyaları ve kısayollar kaldırılıyor...";
        public const string StatusRemovingRegistry = "Kayıt defteri girdileri temizleniyor...";
        public const string StatusInstallDone = "Kurulum başarıyla tamamlandı.";
        public const string StatusUninstallDone = "Fotoğraf Panosu kaldırıldı. Fotoğraflarınız ve ayarlarınız korundu.";

        public const string PromptAppRunningTitle = "Fotoğraf Panosu Çalışıyor";
        public const string PromptAppRunningBody =
            "Fotoğraf Panosu şu anda bu Windows oturumunda çalışıyor.\r\n\r\n" +
            "Lütfen sistem tepsisindeki (saat yanındaki) Fotoğraf Panosu simgesine sağ tıklayıp Çıkış yapın, ardından Yeniden Dene'ye tıklayın.";
        public const string ConfirmUninstallBody =
            "Fotoğraf Panosu kaldırılsın mı?\r\n\r\n" +
            "Fotoğraflarınıza, ayarlarınıza ve diğer yazılımlara dokunulmayacaktır.";
        public const string ErrorPayloadMissing = "Gömülü uygulama paketi (ScreenshotBoard.Payload) bulunamadı veya bozuk.";
        public const string ErrorGeneric = "İşlem sırasında bir hata oluştu: ";
        public const string ErrorAppRunningQuiet = "Kurulu Fotoğraf Panosu bu oturumda çalışıyor. Lütfen tepsiden çıkıp tekrar deneyin.";
#else
        public const string LangCode = "en";
        public const string ProductName = "Screenshot Board";
        public const string Publisher = "Screenshot Board";
        public const string ShortcutName = "Screenshot Board.lnk";
        public const string OtherShortcutName = "Fotoğraf Panosu.lnk";

        public const string SetupTitle = "Screenshot Board Setup";
        public const string UninstallTitle = "Uninstall Screenshot Board";
        public const string SetupSubtitle = "Per-user installation for quick access to your screenshots (no administrator rights required).";
        public const string UninstallSubtitle = "Removes Screenshot Board application files and shortcuts only. Your photos and settings remain untouched.";
        public const string InstallFolderLabel = "Install location:";
        public const string CheckStartup = "Start in system tray when Windows starts";
        public const string CheckLaunchAfter = "Launch Screenshot Board after installation";
        public const string InstallButton = "Install";
        public const string ReinstallButton = "Update / Install";
        public const string UninstallButton = "Uninstall";
        public const string CloseButton = "Close";
        public const string CancelButton = "Cancel";

        public const string StatusReadyInstall = "Ready to install.";
        public const string StatusReadyUpdate = "Existing installation detected; it will be updated in place.";
        public const string StatusReadyUninstall = "Ready to uninstall Screenshot Board.";
        public const string StatusCheckingRunning = "Checking for running application...";
        public const string StatusExtracting = "Installing application files...";
        public const string StatusShortcuts = "Creating Start Menu shortcut and startup entry...";
        public const string StatusRegistering = "Registering in Windows Installed Apps...";
        public const string StatusRemovingFiles = "Removing application files and shortcuts...";
        public const string StatusRemovingRegistry = "Removing registry entries...";
        public const string StatusInstallDone = "Installation completed successfully.";
        public const string StatusUninstallDone = "Screenshot Board has been uninstalled. Your photos and settings were preserved.";

        public const string PromptAppRunningTitle = "Screenshot Board Is Running";
        public const string PromptAppRunningBody =
            "Screenshot Board is currently running in this Windows user session.\r\n\r\n" +
            "Please exit Screenshot Board from the system tray icon (near the clock), then click Retry.";
        public const string ConfirmUninstallBody =
            "Uninstall Screenshot Board?\r\n\r\n" +
            "Your photos, settings, and other software will not be touched.";
        public const string ErrorPayloadMissing = "Embedded application payload (ScreenshotBoard.Payload) is missing or invalid.";
        public const string ErrorGeneric = "An error occurred: ";
        public const string ErrorAppRunningQuiet = "Installed Screenshot Board is running in this session. Please exit it from the system tray and retry.";
#endif
    }
}

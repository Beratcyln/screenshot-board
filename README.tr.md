<p align="center"><img src="assets/logo.png" width="64" height="64" alt="Fotoğraf Panosu simgesi"></p>

<h1 align="center">Windows için Fotoğraf Panosu</h1>

<p align="center">Dosya Gezgini'ni açmadan son ekran görüntülerini bul ve kopyala.</p>

<p align="center"><a href="https://github.com/sabitberatceylan-cyber/screenshot-board/releases/latest/download/ScreenshotBoard-Setup-tr.exe"><strong>Windows için indir (Türkçe)</strong></a> · <a href="https://github.com/sabitberatceylan-cyber/screenshot-board/releases/latest/download/ScreenshotBoard-Setup-en.exe"><strong>Download for Windows (English)</strong></a></p>

[English guide](README.md) · [Sürüm notları ve doğrulama dosyası](https://github.com/sabitberatceylan-cyber/screenshot-board/releases/latest)

## Ne işe yarar?

**Alt+X** ile son ekran görüntülerini gösteren küçük panoyu aç. İstediğin görseli tek tıkla kopyala ve sohbete, e-postaya ya da belgeye yapıştır. Yeni ekran görüntüsü geldiğinde pano güncellenir ve zaten kullandığın klasörden görüntüleri alır.

## Kurulum ve kullanım

1. Kurulum dosyalarından birini indirip aç. Kurulum kullanıcı hesabına yapılır ve yönetici yetkisi istemez.
2. Panoyu açmak veya gizlemek için **Alt+X** tuşlarına bas. Bildirim alanındaki simgeye de tıklayabilir veya Başlat menüsünde **Fotoğraf Panosu** adını arayabilirsin.
3. Tek tıkla ekran görüntüsünü kopyala, çift tıkla aç veya başka bir uygulamaya sürükle. Raptiyeyle işaretlediklerin **Kaydedilenler** altında görünür.

Kurulum tamamlanınca kurulum penceresi otomatik kapanır. Uygulama varsayılan olarak hem kurulumdan sonra hem Windows oturumu açıldığında tepside başlar ve pano gizli kalır. Bildirim alanı menüsünden başlangıç ayarını ve kısayolu değiştirebilir, klasör seçebilir veya uygulamadan çıkabilirsin.

Önce Windows’un **Ekran Görüntüleri** konumu kontrol edilir. Bu klasör taşınmışsa yeni konumu da kullanılabilir. Resimler altındaki **Screenshots** ve **Ekran Görüntüleri** klasörleri de tanınır. Başka konum için **Klasör Seç**, otomatik algılamaya dönmek için **Varsayılan klasöre dön** seçeneğini kullan.

Kaldırmak için **Ayarlar → Uygulamalar → Yüklü uygulamalar** bölümüne git. Ekran görüntülerin ve ayarların saklanır. Dil değiştirmek için diğer kurulum dosyasını açman yeterli.

Windows 10 veya 11 ve .NET Framework 4.8 gerekir. Kurulumlar dijital imzasızdır. Windows, yayımcıyı tanımadığını belirtebilir. İndirilen dosyayı sürümdeki sağlama toplamıyla doğrulayabilirsin.

## Derleme

Windows’ta PowerShell’den derle. Betikler bilgisayardaki .NET Framework C# derleyicisini kullanır.

~~~powershell
.\scripts\Build-App.ps1
.\scripts\Build-Installers.ps1
~~~

## Lisans

Uygulama [MIT lisansı](LICENSE) ile yayımlanır.

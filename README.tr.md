# Fotoğraf Panosu

[English documentation](README.md)

Fotoğraf Panosu, son ekran görüntülerini bir kısayolla önüne getirir. Windows bildirim alanında çalışır. [Sürümler sayfasından](../../releases/latest) Türkçe veya İngilizce kurulum dosyasını seçebilirsin. İki sürümün özellikleri ve ayarları aynıdır.

## Kurulum ve kullanım

1. Kurulum dosyalarından birini indirip aç. Kurulum kullanıcı hesabına yapılır ve yönetici yetkisi istemez.
2. Panoyu açmak veya gizlemek için **Alt+X** tuşlarına bas. Bildirim alanındaki simgeye de tıklayabilir veya Başlat menüsünde **Fotoğraf Panosu** adını arayabilirsin.
3. Tek tıkla ekran görüntüsünü kopyala, çift tıkla aç veya başka bir uygulamaya sürükle. Raptiyeyle işaretlediklerin **Kaydedilenler** altında görünür.

Kurulum **Windows başlangıcında çalıştır** seçeneğini açar. Oturum açıldığında uygulama arka planda başlar ve pano gizli kalır. Bildirim alanı menüsünden bunu kapatabilir, kullanımda olan bir kısayolu değiştirebilir veya uygulamadan çıkabilirsin.

Önce Windows’un **Ekran Görüntüleri** konumu kontrol edilir. Bu klasör taşınmışsa yeni konumu da kullanılabilir. Resimler altındaki **Screenshots** ve **Ekran Görüntüleri** klasörleri de tanınır. Başka konum için **Klasör Seç**, otomatik algılamaya dönmek için **Varsayılan klasöre dön** seçeneğini kullan.

Kaldırmak için **Ayarlar → Uygulamalar → Yüklü uygulamalar** bölümüne git. Ekran görüntülerin ve ayarların saklanır. Dil değiştirmek için diğer kurulum dosyasını açman yeterli.

Windows 10 veya 11 ve .NET Framework 4.8 gerekir. Kurulumlar dijital imzasızdır. Windows, yayımcıyı tanımadığını belirtebilir. İndirilen dosyayı sürümdeki sağlama toplamıyla doğrulayabilirsin.

## Derleme

Windows’ta PowerShell’den derle. Betikler bilgisayardaki .NET Framework C# derleyicisini kullanır.

~~~powershell
.\scripts\Build-App.ps1
.\scripts\Build-Installers.ps1
~~~

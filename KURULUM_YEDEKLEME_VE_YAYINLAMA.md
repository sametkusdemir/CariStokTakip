# Yayınlama, kurulum ve SQL yedeklemesi

Bu yönergeler uygulamayı Windows x64 bilgisayarda .NET ayrıca kurmadan çalıştırmak, haftalık SQL yedeği almak ve gerektiğinde geri yüklemek içindir.

## 1. SQL yedeği dosyalarını hazırlama

1. `yedek_al.bat` ile `yedek_al.sql` dosyalarını birlikte, aynı klasöre koyun. Örneğin proje içindeki `sql` klasöründen çalıştırabilirsiniz. BAT dosyası SQL betiğini kendi bulunduğu klasörde arar.
2. Yedeklerin yazılacağı klasör varsayılan olarak `D:\SQLYedekler`'dir. Bu yolu SQL Server'ın kurulu olduğu bilgisayarda kullanın. BAT dosyası klasörü oluşturmayı dener; oluşturamazsa kendiniz oluşturun.
3. SQL Server hizmet hesabının `D:\SQLYedekler` klasörüne yazma izni olduğundan emin olun. SQL Server Configuration Manager'da SQL Server hizmetinin **Log On As** hesabını bulun; klasörün Güvenlik özelliklerinden bu hesaba **Modify/Write** izni verin. Yedekleme dosyasını SQL Server hizmeti yazar.
4. SQLCMD komut satırı aracı kurulu ve PATH içinde olmalıdır. Komut İstemi'nde `where sqlcmd` komutuyla kontrol edin. Bulunmuyorsa SQL Server Command Line Utilities kurun.

Yedek klasörünü değiştirmek için `yedek_al.bat` içindeki `BACKUP_FOLDER` ve `yedek_al.sql` içindeki `@BackupDirectory` değerlerini aynı klasörle değiştirin. Uygulamanın Excel yedekleme penceresi için `appsettings.json` içindeki `AppSettings.YedekKlasoru` alanı başlangıç klasörünü belirler.

SQL betiği şu biçimde bir tam yedek oluşturur ve `RESTORE VERIFYONLY` ile kontrol eder:

`D:\SQLYedekler\CariStokTakip_yyyyMMdd_HHmm.bak`

Excel'deki **Tüm verileri yedekle** seçeneği `.xlsx` rapor dosyası üretir; `.bak` ise SQL Server veritabanını geri yüklemek için kullanılan tam yedektir.

## 2. Elle yedek alma

1. CariStokTakip uygulamasını kapatmanız gerekmez.
2. `yedek_al.bat` dosyasına çift tıklayın. `yedek_al.sql` aynı klasörde olmalıdır. Gerekirse SQL Server'a erişimi olan Windows hesabıyla çalıştırın.
3. Komut penceresinde “Yedekleme tamamlandı” mesajını görün. Klasörde yeni tarih-saatli `.bak` dosyası oluştuğunu kontrol edin.
4. `Cannot open backup device` / `Operating system error 3` hatasında `D:\SQLYedekler` klasörünün SQL Server'ın çalıştığı bilgisayarda bulunduğunu kontrol edin. SQL Server başka bilgisayardaysa sizin bilgisayarınızdaki `D:` sürücüsünü göremez; betikteki `@BackupDirectory` değerini SQL Server bilgisayarındaki bir klasöre, gerekirse SQL Server hizmet hesabının erişebildiği UNC paylaşımına göre değiştirin. Ayrıca hizmet hesabının klasöre yazma izni olmalıdır. `VERIFYONLY` hatası, yedek dosyası oluşturulamadığında ardından görülebilir.

## 3. Haftalık Görev Zamanlayıcı görevi

Örnek zamanlama: her Pazar saat 20.00. İsterseniz gün ve saati değiştirebilirsiniz.

1. Başlat menüsünde **Görev Zamanlayıcı**yı açın ve **Temel Görev Oluştur** seçin.
2. Adı `CariStokTakip Haftalık SQL Yedeği` olsun.
3. Tetikleyici olarak **Haftalık** seçin; Pazar gününü ve istediğiniz saati belirleyin.
4. Eylem olarak **Program başlat** seçin.
5. Program/komut alanına `C:\Windows\System32\cmd.exe` yazın.
6. Bağımsız değişkenlere `/c "D:\SQLYedekler\yedek_al.bat"` yazın.
7. Başlangıç konumuna `D:\SQLYedekler` yazın ve görevi kaydedin.
8. Görev özelliklerinde hesabın SQL Server'a Windows kimlik doğrulamasıyla bağlanabildiğini doğrulayın. Oturum kapalıyken de çalışmasını istiyorsanız **Kullanıcı oturum açmış olsun veya olmasın çalıştır** seçeneğini kullanın; Windows hesabı parolası istenebilir.
9. Göreve sağ tıklayıp **Çalıştır** seçin. Yeni `.bak` dosyasının oluştuğunu ve Görev Zamanlayıcı geçmişinde başarılı çalıştığını kontrol edin.

## 4. SQL yedeğini geri yükleme

> **Dikkat:** `WITH REPLACE` mevcut `CariStokTakip` veritabanının üzerine yazar. Üzerine yazılacak veriler kaybolur. Gerekliyse önce mevcut veritabanının ayrı bir yedeğini alın.

1. `.bak` dosyasını SQL Server bilgisayarında SQL Server hizmet hesabının okuyabildiği klasöre koyun.
2. SSMS'te hedef SQL Server örneğine bağlanın.
3. **Databases** üzerinde sağ tıklayın → **Restore Database...** → **Device** seçin ve `.bak` dosyasını ekleyin.
4. Veritabanı hedefini `CariStokTakip` olarak ayarlayın. Dosya yolları bu bilgisayarda geçersiz görünüyorsa **Files** sayfasında yeni MDF/LDF konumlarını seçin.
5. Var olan veritabanının üzerine geri yüklüyorsanız **Options** sayfasında **Overwrite the existing database (WITH REPLACE)** kutusunu işaretleyin. Bu seçenek hedef veriyi değiştirir; dosya adını ve hedef veritabanını tekrar kontrol edin.
6. **OK** ile başlatın ve işlem başarıyla tamamlandıktan sonra uygulamayı açın.

## 5. Windows x64 self-contained yayın

Geliştirme bilgisayarında Visual Studio Developer PowerShell açın ve proje klasöründe şu komutu çalıştırın:

```powershell
dotnet publish .\CariStokTakip.csproj -c Release -r win-x64 --self-contained true
```

Yayın klasörü:

`bin\Release\net8.0-windows\win-x64\publish\`

Bu klasördeki **tüm dosyaları** şirket bilgisayarına kopyalayın. `CariStokTakip.exe` dosyasını tek başına taşımayın; yanındaki DLL'ler ve `appsettings.json` da gerekir. `appsettings.example.json` dosyasını `appsettings.json` adıyla kopyalayıp bağlantı dizesini ve kendi giriş şifrenizi ayarlayın. Self-contained yayın, hedef bilgisayarda .NET Desktop Runtime kurulu olmasını gerektirmez.

## 6. Şirket bilgisayarına kurma

1. SQL Server Express'i kurun/başlatın. Varsayılan bağlantı örneği `localhost\SQLEXPRESS` içindir.
2. Yeni veritabanı kuruyorsanız SSMS'te `sql/kurulum.sql` dosyasını çalıştırın. Yedekten geri yüklediyseniz kurulum betiğini tekrar çalıştırmayın.
3. Yayın klasörünün tamamını örneğin `C:\Program Files\CariStokTakip` veya kurumun uygulama klasörüne kopyalayın.
4. Yayın klasöründeki `appsettings.json` dosyasını açın ve `ConnectionStrings.DefaultConnection` değerini SQL Server bilgisayar/örnek adına göre düzenleyin. Örnek: `Server=OFISPC\SQLEXPRESS;Database=CariStokTakip;Trusted_Connection=True;TrustServerCertificate=True;`.
5. Uygulamayı kullanacak Windows hesabının SQL Server'daki `CariStokTakip` veritabanına okuma/yazma yetkisi olduğundan emin olun. Uygulama içinde ayrıca kullanıcı hesabı yoktur; ortak giriş şifresini `appsettings.json` içindeki `AppSettings.OrtakSifre` alanında siz belirlersiniz.
6. `CariStokTakip.exe` dosyasına sağ tıklayın → **Gönder** → **Masaüstü (kısayol oluştur)**. Kısayolu açıp müşteri/ürün ekranlarını kontrol edin.

Uygulama açılıyor fakat SQL'e bağlanmıyorsa sunucu adını, SQL Server hizmet durumunu ve Windows hesabının veritabanı yetkisini kontrol edin.

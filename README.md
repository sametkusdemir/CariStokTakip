# Cari Hesap + Stok Takip — 1–4. Teslimatlar

Bu teslimatlarda SQL Server veritabanı şeması, WPF giriş/ana pencere, müşteri ve ürün ekranları; satış, ödeme, müşteri detayı, vadeli ödeme, evrak, rapor ve Excel ekranları bulunur.

## Gerekenler

- Windows 10/11
- Visual Studio 2022 ( .NET masaüstü geliştirme iş yükü)
- .NET 8 SDK
- SQL Server Express ve SSMS

## İlk kurulum

1. SSMS'i açıp `sql/kurulum.sql` dosyasını açın. Betiği `F5` ile bir kez çalıştırın. Veritabanı ve tablolar `CariStokTakip` adıyla oluşturulur.
2. `CariStokTakip.csproj` dosyasını Visual Studio'da açın. İlk açılışta EF Core NuGet paketleri geri yüklenir; bilgisayarın NuGet'e internet erişimi olmalıdır.
3. `appsettings.example.json` dosyasını `appsettings.json` adıyla kopyalayın. Bağlantı dizesini kendi SQL Server örneğinize göre düzenleyin ve `AppSettings.OrtakSifre` alanına kendinize ait bir giriş şifresi yazın. Gerçek `appsettings.json` dosyasını GitHub'a yüklemeyin.
4. Projeyi Visual Studio'da başlatın ve belirlediğiniz giriş şifresini kullanın.

## Bu teslimatta bulunanlar

- Giriş/çıkış kapısı ve sol menülü ana pencere
- Müşteri arama ve sayfalama (20 kayıt), yeni müşteri formu, açıklama hücresinde çift tıklayıp düzenleme
- Ürün arama ve sayfalama (20 kayıt), ekleme/düzenleme, stok ekleme veya sayım miktarına ayarlama, ürün silme kontrolü
- Kritik stok seviyesindeki ürünlerin listede renkle vurgulanması
- `MusteriCariOzet` ve `KritikStokUyarilari` SQL görünümleri
- Müşteri detay sayfasında borç/alacak özeti, satışlar, vadeler ve ödemeler
- Ayrı Satışlar sayfası; satış müşterisine, bağlı vade planına ve plan üzerinden alınan ödemelere bağlantı
- Müşteri detayında satış ve ödeme hareketlerini tarih sırasıyla gösteren bakiye akışı
- Stok kontrolüyle satış ekleme/düzenleme/silme; stok düşme ve iade işlemleri SQL transaction içinde
- Ödeme ekleme/düzenleme/silme; ödeme silinince bağlantılı vadenin yeniden açılması
- Yeni ödemeyi açık bir vadesiz satışa bağlama; vade seçildiğinde ödeme hem ilgili satışa hem takside bağlanır
- Taksit planı satışı kaydetme ve ödeme girerek tek bir vadeyi kapatma
- Alınan/verilen evrak listeleri, arama, düzenleme, silme ve müşteri detayına bağlama
- Ana sayfa kartları, kritik stok açılır listesi, vade sayaçları ve en çok borçlu 5 müşteri
- Tarih aralıklı satış/tahsilat raporu ve en çok satan 5 ürün
- Müşteri ve ürün listeleri, müşteri satış geçmişi ve tüm veriler için ClosedXML Excel dışa aktarma
- Müşteriler, Ürünler, Satışlar, Ödemeler, Vadeli Ödemeler ve Evraklar sayfalarını içeren tek Excel yedeği
- Ana renk paleti, butonlar, kartlar ve tablolar için güncellenmiş WPF görünümü
- Tarih ve saat alanları Türkçe `dd.MM.yyyy HH:mm`, vade tarihleri `dd.MM.yyyy` biçiminde
- `sql/yedek_al.sql` ve `sql/yedek_al.bat` ile zaman damgalı, doğrulanan SQL Server tam yedeği
- Self-contained `win-x64` yayın komutu, şirket bilgisayarına kurulum ve SSMS geri yükleme adımları

## Kısa kontrol listesi

1. Giriş ekranında `appsettings.json` içinde belirlediğiniz şifreyle giriş yapın; yanlış şifrede uyarı verildiğini görün.
2. Bir müşteri ekleyin. Müşteri listesindeki açıklama hücresine çift tıklayıp metin girin ve Enter'a basın; ekranı yenileyip metnin saklandığını doğrulayın.
3. Bir ürün ekleyin. Stoğa ekle ve Bu değere ayarla seçeneklerini ayrı ayrı deneyin.
4. Ürünün kritik seviyesiyle aynı veya daha düşük stok girip satırın vurgulandığını kontrol edin.
5. Bir müşteri detayına çift tıklayıp satış ekleyin; stok miktarının azaldığını kontrol edin. Ardından ödenmemiş vadeye ödeme girin.
6. Evraklar sayfasında Alınan ve Verilen türünde birer kayıt ekleyip müşteri detayındaki listeleri kontrol edin.
7. Raporlar sayfasında tarih aralığı seçin; bitiş günündeki hareketlerin rapora dahil edildiğini görün.
8. Müşteriler/Ürünler sayfasından Excel dışa aktarın ve menüden tüm verilerin yedeğini farklı bir klasöre kaydedin.

### Eski veritabanı ürün sütunları için

Eski bir `CariStokTakip` veritabanı kullanıyorsanız ve ürünleri açarken `System.Int32` ile `System.Decimal` arasında tür dönüştürme hatası görürseniz, SSMS'te `sql/urun_fiyat_stok_turlerini_duzelt.sql` betiğini açıp çalıştırın. Bu betik ürün fiyatı ve stok sütunlarını uygulamanın beklediği `decimal(18,2)` biçimine dönüştürür; mevcut değerleri silmez.

Müşteri detayında satış, ödeme veya vade kayıtları okunurken aynı tür dönüştürme hatası çıkarsa `sql/cari_islem_turlerini_duzelt.sql` betiğini çalıştırın. Satış miktarı/fiyatı ile ödeme ve vade tutarlarını `decimal(18,2)` ile eşitler ve hesaplanan satış toplamını yeniden oluşturur. Mevcut sayısal kayıtlar korunur.

Ödemeleri satışlara bağlayabilmek için mevcut veritabanında `sql/odeme_satis_baglantisi.sql` dosyasını SSMS'te bir kez çalıştırın. Bu işlem `Odemeler.SatisID` alanını ekler; eski ödemeler ilişkisiz olarak kalır.

## Mevcut veritabanında ödeme-satış alanı

Önceden oluşturulmuş veritabanına yeni ödeme-satış bağlantı alanını eklemek için `sql/odeme_satis_baglantisi.sql` dosyasını SSMS'te bir kez çalıştırın. Bu adım yeni ödemeleri seçilen satışa bağlar.

Yedekleme, Görev Zamanlayıcı, geri yükleme, yayınlama ve şirket bilgisayarına kurulum yönergeleri için [KURULUM_YEDEKLEME_VE_YAYINLAMA.md](KURULUM_YEDEKLEME_VE_YAYINLAMA.md) dosyasına bakın. SQL yedekleme dosyaları `sql/yedek_al.sql` ve `sql/yedek_al.bat`.

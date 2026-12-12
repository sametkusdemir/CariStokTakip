using ClosedXML.Excel;
using System.IO;
using CariStokTakip.Data;
using Microsoft.EntityFrameworkCore;

namespace CariStokTakip.Services;

public static class ExcelService
{
    private static int tableIndex;
    public static void ExportCustomers(string path)
    {
        using var db = new AppDbContext();
        var data = db.Set<CariOzet>().AsNoTracking().OrderBy(x => x.Ad).ThenBy(x => x.Soyad)
            .Select(x => new { AdSoyad = x.Ad + " " + x.Soyad, ToplamBorc = x.ToplamBorc, ToplamOdeme = x.ToplamOdeme, KalanBakiye = x.KalanBakiye }).ToList();
        using var wb = new XLWorkbook(); AddSheet(wb, "Müşteriler", data); wb.SaveAs(path);
    }

    public static void ExportProducts(string path)
    {
        using var db = new AppDbContext();
        var data = db.Urunler.AsNoTracking().OrderBy(x => x.UrunAdi)
            .Select(x => new { UrunAdi = x.UrunAdi, BirimFiyat = x.BirimFiyat, Stok = x.StokMiktari, KritikSeviye = x.KritikStokSeviyesi }).ToList();
        using var wb = new XLWorkbook(); AddSheet(wb, "Ürünler", data); wb.SaveAs(path);
    }

    public static string CustomerSalesFileName(int customerId)
    {
        using var db = new AppDbContext();
        var name = db.Musteriler.Where(x => x.MusteriID == customerId).Select(x => x.Ad + "_" + x.Soyad).SingleOrDefault() ?? "Musteri";
        foreach (var invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
        return $"satis_gecmisi_{name}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
    }

    public static void ExportCustomerSales(string path, int customerId)
    {
        using var db = new AppDbContext();
        var data = (from d in db.SatisDetaylar.AsNoTracking()
                    join s in db.Satislar.AsNoTracking() on d.SatisID equals s.SatisID
                    join u in db.Urunler.AsNoTracking() on d.UrunID equals u.UrunID
                    where s.MusteriID == customerId
                    orderby s.SatisTarihi descending
                    select new { Tarih = s.SatisTarihi, Urun = u.UrunAdi, Adet = d.Miktar, BirimFiyat = d.BirimFiyat, Toplam = d.ToplamTutar }).ToList();
        using var wb = new XLWorkbook(); AddSheet(wb, "Satış geçmişi", data); wb.SaveAs(path);
    }

    public static void ExportAll(string path)
    {
        using var db = new AppDbContext();
        using var wb = new XLWorkbook();
        var customers = (from m in db.Musteriler.AsNoTracking() join c in db.Set<CariOzet>().AsNoTracking() on m.MusteriID equals c.MusteriID orderby m.Ad,m.Soyad select new { m.Ad, m.Soyad, m.Telefon, m.Adres, m.Aciklama, m.KayitTarihi, c.ToplamBorc, c.ToplamOdeme, c.KalanBakiye }).ToList();
        AddSheet(wb, "Müşteriler", customers);
        var products = db.Urunler.AsNoTracking().OrderBy(x => x.UrunAdi).Select(x => new { x.UrunAdi, x.BirimFiyat, x.StokMiktari, x.KritikStokSeviyesi, x.GuncellemeTarihi }).ToList();
        AddSheet(wb, "Ürünler", products);
        var sales = (from d in db.SatisDetaylar.AsNoTracking() join s in db.Satislar.AsNoTracking() on d.SatisID equals s.SatisID join m in db.Musteriler.AsNoTracking() on s.MusteriID equals m.MusteriID join u in db.Urunler.AsNoTracking() on d.UrunID equals u.UrunID orderby s.SatisTarihi descending select new { s.SatisTarihi, Musteri = m.Ad + " " + m.Soyad, Urun = u.UrunAdi, d.Miktar, d.BirimFiyat, d.ToplamTutar }).ToList();
        AddSheet(wb, "Satışlar", sales);
        var payments = (from o in db.Odemeler.AsNoTracking() join m in db.Musteriler.AsNoTracking() on o.MusteriID equals m.MusteriID orderby o.OdemeTarihi descending select new { o.OdemeTarihi, Musteri = m.Ad + " " + m.Soyad, o.SatisID, o.Tutar, o.OdemeYontemi, o.Aciklama }).ToList();
        AddSheet(wb, "Ödemeler", payments);
        var plans = (from v in db.VadeliOdemePlanlari.AsNoTracking() join s in db.Satislar.AsNoTracking() on v.SatisID equals s.SatisID join m in db.Musteriler.AsNoTracking() on s.MusteriID equals m.MusteriID orderby v.VadeTarihi select new { Musteri = m.Ad + " " + m.Soyad, SatisNo = v.SatisID, v.VadeTarihi, v.Tutar, v.Aciklama, Durum = v.OdendiMi ? "Ödendi" : "Ödenmedi" }).ToList();
        AddSheet(wb, "Vadeli Ödemeler", plans);
        var papers = (from e in db.Evraklar.AsNoTracking() join m in db.Musteriler.AsNoTracking() on e.MusteriID equals m.MusteriID orderby e.VadeTarihi select new { Musteri = m.Ad + " " + m.Soyad, Tur = e.EvrakTuru == "Alinan" ? "Alınan" : "Verilen", e.Tutar, e.EvrakTarihi, e.VadeTarihi, e.Aciklama, Durum = e.OdendiMi ? "Ödendi" : "Ödenmedi" }).ToList();
        AddSheet(wb, "Evraklar", papers);
        wb.SaveAs(path);
    }

    private static void AddSheet<T>(XLWorkbook workbook, string name, IEnumerable<T> rows)
    {
        var sheet = workbook.Worksheets.Add(name);
        var table = sheet.Cell(1, 1).InsertTable(rows, "Tablo" + Interlocked.Increment(ref tableIndex), true);
        table.Theme = XLTableTheme.TableStyleMedium2;
        sheet.SheetView.FreezeRows(1);
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Row(1).Style.Font.FontColor = XLColor.White;
        sheet.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#315EFB");
        var friendlyHeaders = new Dictionary<string,string>{{"AdSoyad","Ad Soyad"},{"ToplamBorc","Toplam Borç"},{"ToplamOdeme","Toplam Ödeme"},{"KalanBakiye","Kalan Bakiye"},{"UrunAdi","Ürün Adı"},{"BirimFiyat","Birim Fiyat"},{"StokMiktari","Stok"},{"KritikStokSeviyesi","Kritik Seviye"},{"SatisTarihi","Satış Tarihi"},{"Musteri","Müşteri"},{"Urun","Ürün"},{"Miktar","Adet"},{"ToplamTutar","Toplam"},{"OdemeTarihi","Ödeme Tarihi"},{"SatisID","Satış No"},{"SatisNo","Satış No"},{"OdemeYontemi","Ödeme Yöntemi"},{"VadeTarihi","Vade Tarihi"},{"EvrakTuru","Evrak Türü"},{"Tur","Evrak Türü"},{"EvrakTarihi","Evrak Tarihi"},{"GuncellemeTarihi","Güncelleme Tarihi"},{"Aciklama","Açıklama"},{"Durum","Durum"}};
        foreach (var column in sheet.ColumnsUsed())
        {
            var header = sheet.Cell(1, column.ColumnNumber()).GetString();
            if (header is "SatisTarihi" or "OdemeTarihi" or "KayitTarihi" or "GuncellemeTarihi" or "Tarih")
                column.Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
            else if (header.EndsWith("Tarihi", StringComparison.Ordinal) || header == "VadeTarihi")
                column.Style.DateFormat.Format = "dd.MM.yyyy";
            else if (header.Contains("Tutar", StringComparison.OrdinalIgnoreCase) || header.Contains("Borc", StringComparison.OrdinalIgnoreCase) || header.Contains("Odeme", StringComparison.OrdinalIgnoreCase) || header.Contains("Bakiye", StringComparison.OrdinalIgnoreCase) || header.Contains("Fiyat", StringComparison.OrdinalIgnoreCase) || header.Contains("Toplam", StringComparison.OrdinalIgnoreCase))
                column.Style.NumberFormat.Format = "#,##0.00";
            if(friendlyHeaders.TryGetValue(header,out var friendly))sheet.Cell(1,column.ColumnNumber()).Value=friendly;
        }
        sheet.Columns().AdjustToContents();
        foreach (var column in sheet.ColumnsUsed())
            if (column.Width > 48) column.Width = 48;
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using CariStokTakip.Data;
using Microsoft.EntityFrameworkCore;

namespace CariStokTakip;

public sealed class ReportsPage : Page
{
    private readonly DatePicker from = CreateDatePicker(DateTime.Today.AddDays(1 - DateTime.Today.Day), "Rapor başlangıç tarihi");
    private readonly DatePicker to = CreateDatePicker(DateTime.Today, "Rapor bitiş tarihi");
    private readonly TextBlock saleCount = new(), saleTotal = new(), paymentsTotal = new();
    private readonly DataGrid best = new() { AutoGenerateColumns = false, IsReadOnly = true };

    public ReportsPage()
    {
        var root = new StackPanel { Margin = new Thickness(28) };
        root.Children.Add(new TextBlock
        {
            Text = "Raporlar", FontSize = 28, FontWeight = FontWeights.Bold,
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Ink"]
        });
        root.Children.Add(new TextBlock
        {
            Text = "İstediğiniz dönemi seçin veya hazır tarih aralıklarından birini kullanın.",
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"],
            Margin = new Thickness(4, 3, 4, 8)
        });

        var dates = new WrapPanel { Margin = new Thickness(0, 4, 0, 8), VerticalAlignment = VerticalAlignment.Center };
        dates.Children.Add(new TextBlock { Text = "Başlangıç", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 3, 0) });
        dates.Children.Add(from);
        dates.Children.Add(new TextBlock { Text = "Bitiş (dahil)", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 3, 0) });
        dates.Children.Add(to);

        var thisMonth = new Button { Content = "Bu ay", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        thisMonth.Click += (_, _) => SetRange(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today);
        dates.Children.Add(thisMonth);
        var lastMonth = new Button { Content = "Geçen ay", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        lastMonth.Click += (_, _) =>
        {
            var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
            SetRange(start, start.AddMonths(1).AddDays(-1));
        };
        dates.Children.Add(lastMonth);
        var today = new Button { Content = "Bugün", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        today.Click += (_, _) => SetRange(DateTime.Today, DateTime.Today);
        dates.Children.Add(today);
        var show = new Button { Content = "Raporu göster" };
        show.Click += (_, _) => Load();
        dates.Children.Add(show);
        root.Children.Add(dates);

        var cards = new UniformGrid { Columns = 3, Margin = new Thickness(0, 8, 0, 12) };
        Card(cards, "Satış sayısı", saleCount);
        Card(cards, "Toplam satış", saleTotal);
        Card(cards, "Toplam tahsilat", paymentsTotal);
        root.Children.Add(cards);
        root.Children.Add(new TextBlock { Text = "En çok satan 5 ürün", FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 12, 4, 0) });
        best.Columns.Add(new DataGridTextColumn { Header = "Ürün", Binding = new Binding(nameof(ProductReport.Urun)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        best.Columns.Add(new DataGridTextColumn { Header = "Adet", Binding = new Binding(nameof(ProductReport.Adet)) { StringFormat = "N2" }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        best.Columns.Add(new DataGridTextColumn { Header = "Satış tutarı (₺)", Binding = new Binding(nameof(ProductReport.Tutar)) { StringFormat = "N2" }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        root.Children.Add(best);
        Content = new ScrollViewer { Content = root };
        Load();
    }

    private static DatePicker CreateDatePicker(DateTime initialDate, string toolTip) => new()
    {
        SelectedDate = initialDate,
        SelectedDateFormat = DatePickerFormat.Short,
        FirstDayOfWeek = DayOfWeek.Monday,
        Language = XmlLanguage.GetLanguage("tr-TR"),
        Width = 168,
        Height = 36,
        Margin = new Thickness(4),
        ToolTip = toolTip
    };

    private void SetRange(DateTime start, DateTime end)
    {
        from.SelectedDate = start.Date;
        to.SelectedDate = end.Date;
        Load();
    }

    private static void Card(Panel panel, string title, TextBlock value)
    {
        var border = new Border
        {
            Background = System.Windows.Media.Brushes.White,
            BorderBrush = (System.Windows.Media.Brush)Application.Current.Resources["Line"],
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
            Padding = new Thickness(18), Margin = new Thickness(5)
        };
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = title, Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"] });
        value.FontSize = 22;
        value.FontWeight = FontWeights.Bold;
        value.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Ink"];
        value.Margin = new Thickness(0, 5, 0, 0);
        content.Children.Add(value);
        border.Child = content;
        panel.Children.Add(border);
    }

    private void Load()
    {
        if (from.SelectedDate is not DateTime begin || to.SelectedDate is not DateTime finish)
        {
            MessageBox.Show("Başlangıç ve bitiş tarihlerini seçin.");
            return;
        }
        if (finish.Date < begin.Date)
        {
            MessageBox.Show("Bitiş tarihi başlangıç tarihinden önce olamaz.");
            return;
        }

        try
        {
            var start = begin.Date;
            var endExclusive = finish.Date.AddDays(1);
            using var db = new AppDbContext();
            var salesQuery = db.Satislar.AsNoTracking().Where(x => x.SatisTarihi >= start && x.SatisTarihi < endExclusive);
            var count = salesQuery.Count();
            var total = (from detail in db.SatisDetaylar.AsNoTracking()
                         join sale in salesQuery on detail.SatisID equals sale.SatisID
                         select (decimal?)detail.ToplamTutar).Sum() ?? 0;
            var payments = db.Odemeler.AsNoTracking()
                .Where(x => x.OdemeTarihi >= start && x.OdemeTarihi < endExclusive)
                .Sum(x => (decimal?)x.Tutar) ?? 0;
            var products = (from detail in db.SatisDetaylar.AsNoTracking()
                            join sale in db.Satislar.AsNoTracking() on detail.SatisID equals sale.SatisID
                            join product in db.Urunler.AsNoTracking() on detail.UrunID equals product.UrunID
                            where sale.SatisTarihi >= start && sale.SatisTarihi < endExclusive
                            group detail by new { product.UrunID, product.UrunAdi } into grouped
                            orderby grouped.Sum(x => x.Miktar) descending
                            select new ProductReport { Urun = grouped.Key.UrunAdi, Adet = grouped.Sum(x => x.Miktar), Tutar = grouped.Sum(x => x.ToplamTutar) })
                .Take(5).ToList();

            saleCount.Text = count.ToString();
            saleTotal.Text = total.ToString("C2");
            paymentsTotal.Text = payments.ToString("C2");
            best.ItemsSource = products;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Rapor oluşturulamadı: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private sealed class ProductReport
    {
        public string Urun { get; set; } = "";
        public decimal Adet { get; set; }
        public decimal Tutar { get; set; }
    }
}

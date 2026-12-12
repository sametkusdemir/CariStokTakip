using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using CariStokTakip.Data;
using Microsoft.EntityFrameworkCore;

namespace CariStokTakip;

public sealed class SalesPage : Page
{
    private const int PageSize = 25;
    private readonly DataGrid grid = new() { AutoGenerateColumns = false, IsReadOnly = true };
    private readonly TextBox searchBox = new() { Width = 220, ToolTip = "Müşteri adına göre ara" };
    private readonly DatePicker fromDate = CreateDatePicker("Başlangıç tarihini seç");
    private readonly DatePicker toDate = CreateDatePicker("Bitiş tarihini seç");
    private readonly TextBlock status = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    private readonly Button previous = new() { Content = "Önceki" };
    private readonly Button next = new() { Content = "Sonraki" };
    private readonly TextBlock totalLabel = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    private readonly TextBlock emptyState = new() { Text = "Satış bulunamadı. Filtreleri değiştirebilir veya temizleyebilirsiniz.", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"], FontSize = 16, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
    private List<SaleRow> rows = [];
    private int page;

    public SalesPage()
    {
        var root = new DockPanel { Margin = new Thickness(26) };
        var header = new StackPanel();
        header.Children.Add(new TextBlock
        {
            Text = "Satışlar", FontSize = 28, FontWeight = FontWeights.Bold,
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Ink"]
        });
        header.Children.Add(new TextBlock
        {
            Text = "Satış, bağlı vade planı ve bu planlardan alınan ödemeler.",
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"],
            Margin = new Thickness(4, 3, 4, 10)
        });

        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 7), VerticalAlignment = VerticalAlignment.Center };
        filters.Children.Add(new TextBlock { Text = "Müşteri", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 5, 0) });
        searchBox.TextChanged += (_, _) => { page = 0; ShowPage(); };
        filters.Children.Add(searchBox);
        filters.Children.Add(new TextBlock { Text = "Başlangıç", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 5, 0) });
        fromDate.SelectedDateChanged += (_, _) => { page = 0; ShowPage(); };
        filters.Children.Add(fromDate);
        filters.Children.Add(new TextBlock { Text = "Bitiş", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 5, 0) });
        toDate.SelectedDateChanged += (_, _) => { page = 0; ShowPage(); };
        filters.Children.Add(toDate);
        var thisMonth = new Button { Content = "Bu ay", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        thisMonth.Click += (_, _) => SetRange(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today);
        filters.Children.Add(thisMonth);
        var last30Days = new Button { Content = "Son 30 gün", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        last30Days.Click += (_, _) => SetRange(DateTime.Today.AddDays(-29), DateTime.Today);
        filters.Children.Add(last30Days);
        var clear = new Button { Content = "Filtreleri temizle", Background = System.Windows.Media.Brushes.White, Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Accent"] };
        clear.Click += (_, _) => { searchBox.Clear(); fromDate.SelectedDate = null; toDate.SelectedDate = null; page = 0; ShowPage(); };
        filters.Children.Add(clear);
        header.Children.Add(filters);

        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        var open = new Button { Content = "Seçili müşterinin detayını aç" };
        open.Click += (_, _) => OpenCustomer();
        actions.Children.Add(open);
        previous.Click += (_, _) => { if (page > 0) { page--; ShowPage(); } };
        actions.Children.Add(previous);
        next.Click += (_, _) => { page++; ShowPage(); };
        actions.Children.Add(next);
        actions.Children.Add(status);
        actions.Children.Add(totalLabel);
        header.Children.Add(actions);
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        AddColumn("Tarih / saat", nameof(SaleRow.Tarih), 1.15, "dd.MM.yyyy HH:mm");
        AddColumn("Müşteri", nameof(SaleRow.Musteri), 1.7);
        AddColumn("Kalem", nameof(SaleRow.Kalem), .65);
        AddColumn("Satış toplamı", nameof(SaleRow.Toplam), 1, "N2");
        AddColumn("Planlanan taksit", nameof(SaleRow.Planlanan), 1, "N2");
        AddColumn("Satışa bağlı ödeme", nameof(SaleRow.Odenen), 1, "N2");
        AddColumn("Kalan satış bakiyesi", nameof(SaleRow.Kalan), 1, "N2");
        grid.MouseDoubleClick += (_, _) => OpenCustomer();
        var tableHost = new Grid();
        tableHost.Children.Add(grid);
        tableHost.Children.Add(emptyState);
        root.Children.Add(tableHost);
        Content = root;
        Load();
    }

    private void AddColumn(string header, string property, double weight, string? format = null)
    {
        var binding = new Binding(property);
        if (format != null) binding.StringFormat = format;
        grid.Columns.Add(new DataGridTextColumn { Header = header, Binding = binding, Width = new DataGridLength(weight, DataGridLengthUnitType.Star) });
    }

    private void Load()
    {
        try
        {
            using var db = new AppDbContext();
            var sales = (from s in db.Satislar.AsNoTracking()
                         join m in db.Musteriler.AsNoTracking() on s.MusteriID equals m.MusteriID
                         orderby s.SatisTarihi descending
                         select new SaleRow { SatisID = s.SatisID, MusteriID = m.MusteriID, Musteri = m.Ad + " " + m.Soyad, Tarih = s.SatisTarihi }).ToList();
            var totals = db.SatisDetaylar.AsNoTracking().GroupBy(x => x.SatisID)
                .Select(g => new { ID = g.Key, Toplam = g.Sum(x => x.ToplamTutar), Kalem = g.Count() }).ToDictionary(x => x.ID);
            var planTotals = db.VadeliOdemePlanlari.AsNoTracking().GroupBy(x => x.SatisID)
                .Select(g => new { ID = g.Key, Planlanan = g.Sum(x => x.Tutar) }).ToDictionary(x => x.ID);
            var direct = db.Odemeler.AsNoTracking().Where(o => o.SatisID != null)
                .Select(o => new { SaleId = o.SatisID!.Value, PaymentId = o.OdemeID, o.Tutar }).ToList();
            var legacy = (from v in db.VadeliOdemePlanlari.AsNoTracking()
                          join o in db.Odemeler.AsNoTracking() on v.OdemeID equals o.OdemeID
                          where v.OdendiMi && o.SatisID == null
                          select new { SaleId = v.SatisID, PaymentId = o.OdemeID, o.Tutar }).ToList();
            var paid = direct.Concat(legacy).GroupBy(x => x.PaymentId).Select(g => g.First())
                .GroupBy(x => x.SaleId).ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            foreach (var row in sales)
            {
                if (totals.TryGetValue(row.SatisID, out var total)) { row.Toplam = total.Toplam; row.Kalem = total.Kalem; }
                if (planTotals.TryGetValue(row.SatisID, out var plan)) row.Planlanan = plan.Planlanan;
                if (paid.TryGetValue(row.SatisID, out var payment)) row.Odenen = payment;
                row.Kalan = row.Toplam - row.Odenen;
            }
            rows = sales;
            ShowPage();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Satışlar yüklenemedi: " + ex.Message, "Veritabanı hatası", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ShowPage()
    {
        if (fromDate.SelectedDate is DateTime start && toDate.SelectedDate is DateTime end && start.Date > end.Date)
        {
            grid.ItemsSource = Array.Empty<SaleRow>();
            emptyState.Visibility = Visibility.Visible;
            emptyState.Text = "Başlangıç tarihi bitiş tarihinden sonra olamaz.";
            emptyState.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Danger"];
            status.Text = "Tarih aralığını kontrol edin";
            status.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Danger"];
            totalLabel.Text = "Filtrelenen toplam: 0,00 ₺";
            previous.IsEnabled = next.IsEnabled = false;
            return;
        }

        var query = rows.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(searchBox.Text))
            query = query.Where(x => x.Musteri.Contains(searchBox.Text.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (fromDate.SelectedDate is DateTime from) query = query.Where(x => x.Tarih.Date >= from.Date);
        if (toDate.SelectedDate is DateTime to) query = query.Where(x => x.Tarih.Date <= to.Date);

        var filtered = query.ToList();
        var pageCount = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
        page = Math.Clamp(page, 0, pageCount - 1);
        grid.ItemsSource = filtered.Skip(page * PageSize).Take(PageSize).ToList();
        emptyState.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        emptyState.Text = "Satış bulunamadı. Filtreleri değiştirebilir veya temizleyebilirsiniz.";
        emptyState.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"];
        previous.IsEnabled = page > 0;
        next.IsEnabled = page < pageCount - 1;
        status.Text = filtered.Count == 0 ? "Sonuç bulunamadı" : $"Sayfa {page + 1}/{pageCount} · {filtered.Count} satış";
        status.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"];
        totalLabel.Text = $"Filtrelenen toplam: {filtered.Sum(x => x.Toplam):C2}";
    }

    private static DatePicker CreateDatePicker(string toolTip) => new()
    {
        Width = 168,
        Height = 36,
        Margin = new Thickness(4),
        ToolTip = toolTip,
        SelectedDateFormat = DatePickerFormat.Short,
        FirstDayOfWeek = DayOfWeek.Monday,
        Language = XmlLanguage.GetLanguage("tr-TR")
    };

    private void SetRange(DateTime start, DateTime end)
    {
        fromDate.SelectedDate = start.Date;
        toDate.SelectedDate = end.Date;
        page = 0;
        ShowPage();
    }

    private void OpenCustomer()
    {
        if (grid.SelectedItem is not SaleRow row) { MessageBox.Show("Önce bir satış seçin."); return; }
        NavigationService?.Navigate(new CustomerDetailPage(row.MusteriID));
    }

    private sealed class SaleRow
    {
        public int SatisID { get; set; }
        public int MusteriID { get; set; }
        public string Musteri { get; set; } = "";
        public DateTime Tarih { get; set; }
        public int Kalem { get; set; }
        public decimal Toplam { get; set; }
        public decimal Planlanan { get; set; }
        public decimal Odenen { get; set; }
        public decimal Kalan { get; set; }
    }
}

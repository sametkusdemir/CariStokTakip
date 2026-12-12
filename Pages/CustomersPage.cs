using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CariStokTakip.Data;
using CariStokTakip.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace CariStokTakip;

public class CustomersPage : Page
{
    private readonly DataGrid grid = new() { AutoGenerateColumns = false, CanUserAddRows = false, IsReadOnly = false };
    private readonly TextBox search = new() { Width = 260 };
    private readonly TextBlock pageText = new();
    private int page;
    private const int Size = 20;
    private List<Row> all = [];

    private sealed class Row
    {
        public int ID { get; set; }
        public string AdSoyad { get; set; } = "";
        public decimal Borc { get; set; }
        public decimal Odeme { get; set; }
        public decimal Bakiye => Borc - Odeme;
        public string Aciklama { get; set; } = "";
    }

    public CustomersPage()
    {
        var root = new DockPanel { Margin = new Thickness(22) };
        var title = new TextBlock { Text = "Müşteriler", FontSize = 27, FontWeight = FontWeights.Bold, Margin = new Thickness(3, 0, 3, 12) };
        DockPanel.SetDock(title, Dock.Top);
        root.Children.Add(title);

        var toolbar = new WrapPanel();
        var add = new Button { Content = "+ Yeni müşteri ekle" };
        add.Click += (_, _) => AddCustomer();
        toolbar.Children.Add(add);
        var export = new Button { Content = "Excel'e aktar", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        export.Click += (_, _) => Export();
        toolbar.Children.Add(export);
        search.Width = 240;
        search.ToolTip = "Ada veya soyada göre ara";
        search.TextChanged += (_, _) => { page = 0; ShowPage(); };
        toolbar.Children.Add(search);
        var previous = new Button { Content = "Önceki", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        previous.Click += (_, _) => { if (page > 0) { page--; ShowPage(); } };
        toolbar.Children.Add(previous);
        var next = new Button { Content = "Sonraki", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        next.Click += (_, _) => { page++; ShowPage(); };
        toolbar.Children.Add(next);
        toolbar.Children.Add(pageText);
        DockPanel.SetDock(toolbar, Dock.Top);
        root.Children.Add(toolbar);

        grid.Columns.Add(new DataGridTextColumn { Header = "Ad soyad", Binding = new Binding(nameof(Row.AdSoyad)), IsReadOnly = true, Width = new DataGridLength(1.5, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Borç", Binding = new Binding(nameof(Row.Borc)) { StringFormat = "N2" }, IsReadOnly = true, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Alacak", Binding = new Binding(nameof(Row.Odeme)) { StringFormat = "N2" }, IsReadOnly = true, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Bakiye", Binding = new Binding(nameof(Row.Bakiye)) { StringFormat = "N2" }, IsReadOnly = true, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Açıklama (düzenlemek için çift tıklayın)", Binding = new Binding(nameof(Row.Aciklama)), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.CellEditEnding += SaveDescription;
        grid.MouseDoubleClick += (_, _) =>
        {
            if (grid.CurrentCell.Column is DataGridColumn column && column.DisplayIndex < 4 && grid.SelectedItem is Row selected)
                NavigationService?.Navigate(new CustomerDetailPage(selected.ID));
        };
        root.Children.Add(grid);
        Content = root;
        Load();
    }

    private void Load()
    {
        try
        {
            using var db = new AppDbContext();
            all = db.Musteriler.AsNoTracking().OrderBy(x => x.Ad).ThenBy(x => x.Soyad)
                .Select(x => new Row { ID = x.MusteriID, AdSoyad = x.Ad + " " + x.Soyad, Aciklama = x.Aciklama ?? "" }).ToList();
            var sums = db.Set<CariOzet>().AsNoTracking().ToDictionary(x => x.MusteriID);
            foreach (var item in all)
                if (sums.TryGetValue(item.ID, out var sum)) { item.Borc = sum.ToplamBorc; item.Odeme = sum.ToplamOdeme; }
            ShowPage();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Müşteriler yüklenemedi. SQL kurulum betiğini çalıştırdığınızdan emin olun.\n" + ex.Message, "Veritabanı hatası", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ShowPage()
    {
        var filtered = all.Where(x => x.AdSoyad.Contains(search.Text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        var pages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)Size));
        page = Math.Clamp(page, 0, pages - 1);
        grid.ItemsSource = filtered.Skip(page * Size).Take(Size).ToList();
        pageText.Text = filtered.Count == 0
            ? (string.IsNullOrWhiteSpace(search.Text) ? "Henüz müşteri kaydı yok." : "Aramayla eşleşen müşteri yok.")
            : $"Sayfa {page + 1}/{pages} ({filtered.Count} kayıt)";
    }

    private void SaveDescription(object? sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.Row.Item is not Row row) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                using var db = new AppDbContext();
                var customer = db.Musteriler.Find(row.ID);
                if (customer != null) { customer.Aciklama = row.Aciklama.Length == 0 ? null : row.Aciklama; db.SaveChanges(); }
            }
            catch (Exception ex) { MessageBox.Show("Açıklama kaydedilemedi: " + ex.Message); Load(); }
        }));
    }

    private void AddCustomer()
    {
        var form = new CustomerForm { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() != true) return;
        try
        {
            using var db = new AppDbContext();
            db.Musteriler.Add(new Musteri { Ad = form.Ad, Soyad = form.Soyad, Telefon = form.Telefon, Adres = form.Adres, KayitTarihi = DateTime.Now });
            db.SaveChanges();
            Load();
        }
        catch (Exception ex) { MessageBox.Show("Müşteri kaydedilemedi: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Export()
    {
        var dialog = new SaveFileDialog { Filter = "Excel çalışma kitabı (*.xlsx)|*.xlsx", FileName = $"musteriler_{DateTime.Now:yyyyMMdd_HHmm}.xlsx", DefaultExt = "xlsx", AddExtension = true };
        if (dialog.ShowDialog() != true) return;
        try { ExcelService.ExportCustomers(dialog.FileName); MessageBox.Show("Müşteri listesi Excel'e aktarıldı."); }
        catch (Exception ex) { MessageBox.Show("Excel dosyası oluşturulamadı: " + ex.Message); }
    }
}

public sealed class CariOzet
{
    public int MusteriID { get; set; }
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string? Aciklama { get; set; }
    public decimal ToplamBorc { get; set; }
    public decimal ToplamOdeme { get; set; }
    public decimal KalanBakiye { get; set; }
}

internal sealed class CustomerForm : Window
{
    private readonly TextBox ad = new(), soyad = new(), telefon = new(), adres = new();
    public string Ad => ad.Text.Trim();
    public string Soyad => soyad.Text.Trim();
    public string? Telefon => telefon.Text.Trim();
    public string? Adres => adres.Text.Trim();

    public CustomerForm()
    {
        Title = "Yeni müşteri"; Width = 390; Height = 340; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(18) };
        Add(panel, "Ad *", ad); Add(panel, "Soyad *", soyad); Add(panel, "Telefon", telefon); Add(panel, "Adres", adres);
        var save = new Button { Content = "Kaydet", HorizontalAlignment = HorizontalAlignment.Right, Style = (Style)Application.Current.Resources["SuccessButton"] };
        save.Click += (_, _) => { if (Ad == "" || Soyad == "") { MessageBox.Show("Ad ve soyad zorunludur."); return; } DialogResult = true; };
        panel.Children.Add(save); Content = panel;
    }

    private static void Add(Panel panel, string label, TextBox input)
    {
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(3, 5, 3, 0) });
        panel.Children.Add(input);
    }
}

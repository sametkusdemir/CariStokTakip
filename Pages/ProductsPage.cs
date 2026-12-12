using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CariStokTakip.Data;
using CariStokTakip.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace CariStokTakip;

public class ProductsPage : Page
{
    private readonly DataGrid grid = new() { AutoGenerateColumns = false, IsReadOnly = true };
    private readonly TextBox search = new() { Width = 230, ToolTip = "Ürün adına göre ara" };
    private List<Urun> rows = [];
    private int page;
    private const int Size = 20;
    private readonly TextBlock state = new();

    public ProductsPage()
    {
        var root = new DockPanel { Margin = new Thickness(22) };
        var title = new TextBlock { Text = "Ürünler / stok", FontSize = 27, FontWeight = FontWeights.Bold, Margin = new Thickness(3, 0, 3, 12) };
        DockPanel.SetDock(title, Dock.Top); root.Children.Add(title);
        var toolbar = new WrapPanel();
        var add = new Button { Content = "+ Yeni ürün ekle" }; add.Click += (_, _) => Edit(null); toolbar.Children.Add(add);
        var edit = new Button { Content = "Düzenle", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        edit.Click += (_, _) => { if (grid.SelectedItem is Urun product) Edit(product); else MessageBox.Show("Önce bir ürün seçin."); };
        toolbar.Children.Add(edit);
        var stock = new Button { Content = "Stok güncelle", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        stock.Click += (_, _) => Stock(); toolbar.Children.Add(stock);
        var delete = new Button { Content = "Sil", Style = (Style)Application.Current.Resources["DangerButton"] };
        delete.Click += (_, _) => Delete(); toolbar.Children.Add(delete);
        var export = new Button { Content = "Excel'e aktar", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        export.Click += (_, _) => Export(); toolbar.Children.Add(export);
        search.TextChanged += (_, _) => { page = 0; ShowPage(); }; toolbar.Children.Add(search);
        var previous = new Button { Content = "Önceki", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        previous.Click += (_, _) => { page = Math.Max(0, page - 1); ShowPage(); }; toolbar.Children.Add(previous);
        var next = new Button { Content = "Sonraki", Style = (Style)Application.Current.Resources["SecondaryButton"] };
        next.Click += (_, _) => { page++; ShowPage(); }; toolbar.Children.Add(next);
        toolbar.Children.Add(state); DockPanel.SetDock(toolbar, Dock.Top); root.Children.Add(toolbar);

        grid.Columns.Add(new DataGridTextColumn { Header = "Ürün", Binding = new Binding(nameof(Urun.UrunAdi)), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Birim fiyat (₺)", Binding = new Binding(nameof(Urun.BirimFiyat)) { StringFormat = "N2" }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Stok", Binding = new Binding(nameof(Urun.StokMiktari)) { StringFormat = "N2" }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Kritik seviye", Binding = new Binding(nameof(Urun.KritikStokSeviyesi)) { StringFormat = "N2" }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.LoadingRow += (_, e) => { if (e.Row.Item is Urun product && product.StokMiktari <= product.KritikStokSeviyesi) e.Row.Background = System.Windows.Media.Brushes.MistyRose; };
        root.Children.Add(grid); Content = root; Load();
    }

    private void Load()
    {
        try { using var db = new AppDbContext(); rows = db.Urunler.AsNoTracking().OrderBy(x => x.UrunAdi).ToList(); ShowPage(); }
        catch (Exception ex) { MessageBox.Show("Ürünler yüklenemedi. SQL kurulum betiğini çalıştırın.\n" + ex.Message, "Veritabanı hatası", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void ShowPage()
    {
        var filtered = rows.Where(x => x.UrunAdi.Contains(search.Text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        var pages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)Size));
        page = Math.Clamp(page, 0, pages - 1);
        grid.ItemsSource = filtered.Skip(page * Size).Take(Size).ToList();
        state.Text = filtered.Count == 0
            ? (string.IsNullOrWhiteSpace(search.Text) ? "Henüz ürün kaydı yok." : "Aramayla eşleşen ürün yok.")
            : $"Sayfa {page + 1}/{pages} ({filtered.Count} ürün)";
    }

    private void Edit(Urun? original)
    {
        var form = new ProductForm(original) { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() != true) return;
        try
        {
            using var db = new AppDbContext();
            if (original == null) db.Urunler.Add(form.Value);
            else
            {
                var product = db.Urunler.Find(original.UrunID); if (product == null) return;
                product.UrunAdi = form.Value.UrunAdi; product.BirimFiyat = form.Value.BirimFiyat; product.KritikStokSeviyesi = form.Value.KritikStokSeviyesi;
            }
            db.SaveChanges(); Load();
        }
        catch (Exception ex) { MessageBox.Show("Ürün kaydedilemedi: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Stock()
    {
        if (grid.SelectedItem is not Urun selected) { MessageBox.Show("Önce bir ürün seçin."); return; }
        var form = new StockForm(selected.StokMiktari) { Owner = Window.GetWindow(this) };
        if (form.ShowDialog() != true) return;
        try { using var db = new AppDbContext(); var product = db.Urunler.Find(selected.UrunID)!; product.StokMiktari = form.Value; product.GuncellemeTarihi = DateTime.Now; db.SaveChanges(); Load(); }
        catch (Exception ex) { MessageBox.Show("Stok güncellenemedi: " + ex.Message); }
    }

    private void Delete()
    {
        if (grid.SelectedItem is not Urun product) { MessageBox.Show("Önce bir ürün seçin."); return; }
        if (MessageBox.Show($"'{product.UrunAdi}' silinsin mi?", "Onay", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            using var db = new AppDbContext();
            if (db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.SatisDetay WHERE UrunID = {product.UrunID}").Single() > 0)
            { MessageBox.Show("Bu ürün satış geçmişinde kullanılmış ve silinemez. Stoğunu 0 yapabilirsiniz."); return; }
            var item = db.Urunler.Find(product.UrunID); if (item != null) { db.Remove(item); db.SaveChanges(); }
            Load();
        }
        catch (Exception ex) { MessageBox.Show("Ürün silinemedi: " + ex.Message); }
    }

    private void Export()
    {
        var dialog = new SaveFileDialog { Filter = "Excel çalışma kitabı (*.xlsx)|*.xlsx", FileName = $"urunler_{DateTime.Now:yyyyMMdd_HHmm}.xlsx", DefaultExt = "xlsx", AddExtension = true };
        if (dialog.ShowDialog() != true) return;
        try { ExcelService.ExportProducts(dialog.FileName); MessageBox.Show("Ürün listesi Excel'e aktarıldı."); }
        catch (Exception ex) { MessageBox.Show("Excel dosyası oluşturulamadı: " + ex.Message); }
    }
}

internal sealed class ProductForm : Window
{
    private readonly TextBox name = new(), price = new(), stock = new(), critical = new();
    public Urun Value { get; } = new();

    public ProductForm(Urun? product)
    {
        Title = product == null ? "Yeni ürün" : "Ürün düzenle"; Width = 400; Height = 400; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(18) };
        Field(panel, "Ürün adı *", name, product?.UrunAdi);
        Field(panel, "Birim fiyat (₺) *", price, product?.BirimFiyat.ToString("0.00"));
        Field(panel, "Stok miktarı *", stock, product?.StokMiktari.ToString("0.##"));
        Field(panel, "Kritik stok seviyesi *", critical, (product?.KritikStokSeviyesi ?? 5).ToString("0.##"));
        if (product != null) stock.IsReadOnly = true;
        var save = new Button { Content = "Kaydet", HorizontalAlignment = HorizontalAlignment.Right, Style = (Style)Application.Current.Resources["SuccessButton"] };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || !decimal.TryParse(price.Text, out var p) || p <= 0 || !decimal.TryParse(stock.Text, out var s) || s < 0 || !decimal.TryParse(critical.Text, out var c) || c < 0)
            { MessageBox.Show("Ürün adı zorunlu; fiyat 0'dan büyük, stok ve kritik seviye 0 veya daha büyük olmalıdır."); return; }
            Value.UrunAdi = name.Text.Trim(); Value.BirimFiyat = p; Value.StokMiktari = s; Value.KritikStokSeviyesi = c; DialogResult = true;
        };
        panel.Children.Add(save); Content = panel;
    }

    private static void Field(Panel panel, string label, TextBox input, string? value)
    {
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(3, 5, 3, 0) });
        input.Text = value ?? ""; panel.Children.Add(input);
    }
}

internal sealed class StockForm : Window
{
    private readonly TextBox input = new();
    private readonly RadioButton add = new() { Content = "Stoğa ekle", IsChecked = true, Margin = new Thickness(3) };
    private readonly RadioButton set = new() { Content = "Bu değere ayarla", Margin = new Thickness(3) };
    public decimal Value { get; private set; }

    public StockForm(decimal current)
    {
        Title = "Stok güncelle"; Width = 350; Height = 220; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = $"Mevcut stok: {current}" }); panel.Children.Add(add); panel.Children.Add(set);
        input.Margin = new Thickness(3); input.ToolTip = "Miktar"; panel.Children.Add(input);
        var apply = new Button { Content = "Uygula", HorizontalAlignment = HorizontalAlignment.Right, Style = (Style)Application.Current.Resources["SuccessButton"] };
        apply.Click += (_, _) =>
        {
            if (!decimal.TryParse(input.Text, out var amount) || amount < 0 || add.IsChecked == true && amount == 0) { MessageBox.Show("Sıfırdan büyük geçerli bir miktar girin."); return; }
            Value = add.IsChecked == true ? current + amount : amount; DialogResult = true;
        };
        panel.Children.Add(apply); Content = panel;
    }
}

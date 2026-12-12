using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using CariStokTakip.Services;
namespace CariStokTakip;
public partial class MainWindow : Window
{
    private readonly List<Button> navigationButtons = [];

    public MainWindow()
    {
        InitializeComponent();
        navigationButtons.AddRange([NavHome, NavCustomers, NavSales, NavProducts, NavInstallments, NavDocuments, NavReports]);
        ContentFrame.Navigated += (_, e) => UpdateActiveNavigation(e.Content as Page);
        ContentFrame.Navigate(new HomePage());
    }

    private void UpdateActiveNavigation(Page? page)
    {
        var active = page switch
        {
            HomePage => NavHome,
            CustomersPage or CustomerDetailPage => NavCustomers,
            SalesPage => NavSales,
            ProductsPage => NavProducts,
            InstallmentsPage => NavInstallments,
            EvraklarPage => NavDocuments,
            ReportsPage => NavReports,
            _ => null
        };

        foreach (var button in navigationButtons)
        {
            var selected = button == active;
            button.Background = selected
                ? (System.Windows.Media.Brush)Application.Current.Resources["Accent"]
                : System.Windows.Media.Brushes.Transparent;
            button.FontWeight = selected ? FontWeights.Bold : FontWeights.SemiBold;
        }
    }

    private void Home_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new HomePage());
    private void Customers_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new CustomersPage());
    private void Sales_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new SalesPage());
    private void Products_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new ProductsPage());
    private void Installments_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new InstallmentsPage());
    private void Documents_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new EvraklarPage());
    private void Reports_Click(object s,RoutedEventArgs e)=>ContentFrame.Navigate(new ReportsPage());
    private void Backup_Click(object s,RoutedEventArgs e){var configuredFolder=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);try{var settingsPath=Path.Combine(AppContext.BaseDirectory,"appsettings.json");using var settings=JsonDocument.Parse(File.ReadAllText(settingsPath));var configured=settings.RootElement.GetProperty("AppSettings").GetProperty("YedekKlasoru").GetString();if(!string.IsNullOrWhiteSpace(configured)&&Directory.Exists(configured))configuredFolder=configured;}catch{}var dialog=new SaveFileDialog{Title="Tüm verileri Excel dosyası olarak yedekle",Filter="Excel çalışma kitabı (*.xlsx)|*.xlsx",FileName=$"tum_veri_yedek_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",InitialDirectory=configuredFolder,AddExtension=true,DefaultExt="xlsx"};if(dialog.ShowDialog()!=true)return;try{ExcelService.ExportAll(dialog.FileName);MessageBox.Show("Tüm veriler Excel dosyasına aktarıldı.","Yedek tamamlandı",MessageBoxButton.OK,MessageBoxImage.Information);}catch(Exception ex){MessageBox.Show("Yedek oluşturulamadı: "+ex.Message,"Hata",MessageBoxButton.OK,MessageBoxImage.Error);}}
    private void Logout_Click(object s,RoutedEventArgs e) { var login=new LoginWindow(); Application.Current.MainWindow=login; login.Show(); Close(); }
}

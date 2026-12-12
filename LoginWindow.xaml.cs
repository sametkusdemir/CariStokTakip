using System.Text.Json;
using System.IO;
using System.Windows;
using System.Windows.Input;
namespace CariStokTakip;
public partial class LoginWindow : Window
{
    public LoginWindow() => InitializeComponent();
    private void PasswordInput_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) Login_Click(sender, e); }
    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (ErrorPanel.Visibility == Visibility.Visible)
        {
            ErrorPanel.Visibility = Visibility.Collapsed;
            ErrorText.Text = "";
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorPanel.Visibility = Visibility.Visible;
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
            var expected = doc.RootElement.GetProperty("AppSettings").GetProperty("OrtakSifre").GetString();
            if (string.IsNullOrWhiteSpace(expected))
            {
                ShowError("appsettings.json dosyasında kendi giriş şifrenizi belirleyin.");
                return;
            }

            if (PasswordInput.Password != expected)
            {
                PasswordInput.Clear();
                ShowError("Şifre hatalı. Lütfen tekrar deneyin.");
                PasswordInput.Focus();
                return;
            }

            var main = new MainWindow();
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            ShowError("Ayar dosyası okunamadı: " + ex.Message);
        }
    }
}

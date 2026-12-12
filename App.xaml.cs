using System.Globalization;
using System.Windows;
namespace CariStokTakip;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e) { CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("tr-TR"); CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("tr-TR"); base.OnStartup(e); }
}

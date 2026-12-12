using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using CariStokTakip.Data;
using Microsoft.EntityFrameworkCore;

namespace CariStokTakip;

internal sealed class PaymentForm : Window
{
    private readonly TextBox amountBox = new();
    private readonly TextBox noteBox = new();
    private readonly ComboBox methodBox = new() { ItemsSource = new[] { "Nakit", "Kredi Kartı", "Havale/EFT" }, SelectedIndex = 0 };
    private readonly ComboBox targetBox = new() { DisplayMemberPath = nameof(PaymentTarget.Display) };
    private readonly CultureInfo turkish = CultureInfo.GetCultureInfo("tr-TR");
    private PaymentTarget? SelectedTarget => targetBox.SelectedItem as PaymentTarget;

    public decimal Amount => decimal.Parse(amountBox.Text, turkish);
    public string Method => methodBox.SelectedItem?.ToString() ?? "Nakit";
    public string? Note => noteBox.Text.Trim();
    public int? SaleId => SelectedTarget?.SaleId;
    public int? PlanId => SelectedTarget?.PlanId;

    public PaymentForm(int customerId, int? planId = null, Odeme? existing = null)
    {
        Title = existing == null ? "Yeni ödeme" : "Ödeme düzenle";
        Width = 500;
        Height = 490;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new StackPanel { Margin = new Thickness(22) };
        root.Children.Add(new TextBlock { Text = Title, FontSize = 23, FontWeight = FontWeights.Bold, Margin = new Thickness(3, 3, 3, 12) });

        if (existing == null)
        {
            decimal balance;
            using (var db = new AppDbContext())
            {
                balance = db.Set<CariOzet>().Where(x => x.MusteriID == customerId).Select(x => x.KalanBakiye).FirstOrDefault();
                var choices = new List<PaymentTarget> { new(null, null, "Genel ödeme (belirli bir satış/taksit değil)", 0) };

                var openPlans = (from p in db.VadeliOdemePlanlari.AsNoTracking()
                                 join s in db.Satislar.AsNoTracking() on p.SatisID equals s.SatisID
                                 where s.MusteriID == customerId && !p.OdendiMi
                                 orderby p.VadeTarihi
                                 select new { p.PlanID, p.SatisID, p.VadeTarihi, p.Tutar, p.Aciklama }).ToList();
                choices.AddRange(openPlans.Select(p => new PaymentTarget(
                    p.SatisID, p.PlanID,
                    $"Satış #{p.SatisID} · Taksit {p.VadeTarihi:dd.MM.yyyy} · {p.Tutar:C2}" + (string.IsNullOrWhiteSpace(p.Aciklama) ? "" : " · " + p.Aciklama),
                    p.Tutar)));

                var noPlanSales = (from s in db.Satislar.AsNoTracking()
                                   where s.MusteriID == customerId && !db.VadeliOdemePlanlari.Any(p => p.SatisID == s.SatisID)
                                   orderby s.SatisTarihi descending
                                   select new { s.SatisID, s.SatisTarihi }).ToList();
                var saleIds = noPlanSales.Select(s => s.SatisID).ToList();
                if (saleIds.Count > 0)
                {
                    var totals = db.SatisDetaylar.AsNoTracking().Where(d => saleIds.Contains(d.SatisID))
                        .GroupBy(d => d.SatisID).Select(g => new { SaleId = g.Key, Total = g.Sum(d => d.ToplamTutar) })
                        .ToDictionary(x => x.SaleId, x => x.Total);
                    var paid = db.Odemeler.AsNoTracking().Where(o => o.SatisID.HasValue && saleIds.Contains(o.SatisID.Value))
                        .GroupBy(o => o.SatisID).Select(g => new { SaleId = g.Key, Total = g.Sum(o => o.Tutar) })
                        .ToDictionary(x => x.SaleId!.Value, x => x.Total);

                    foreach (var sale in noPlanSales)
                    {
                        if (!totals.TryGetValue(sale.SatisID, out var total)) continue;
                        var remaining = total - paid.GetValueOrDefault(sale.SatisID);
                        if (remaining > 0)
                            choices.Add(new PaymentTarget(sale.SatisID, null,
                                $"Satış #{sale.SatisID} · {sale.SatisTarihi:dd.MM.yyyy} · Kalan {remaining:C2}", remaining));
                    }
                }

                targetBox.ItemsSource = choices;
                targetBox.SelectedIndex = 0;
                if (planId.HasValue)
                    targetBox.SelectedItem = choices.FirstOrDefault(x => x.PlanId == planId.Value) ?? choices[0];
            }

            root.Children.Add(new TextBlock { Text = $"Güncel müşteri bakiyesi: {balance:C2}", Foreground = System.Windows.Media.Brushes.SlateBlue, Margin = new Thickness(4, 3, 4, 8) });
            root.Children.Add(new TextBlock { Text = "Ödeme hangi satış veya taksiti kapsıyor?" });
            root.Children.Add(targetBox);
            targetBox.SelectionChanged += (_, _) => SetDefaultAmount();
            SetDefaultAmount();
        }
        else
        {
            targetBox.Visibility = Visibility.Collapsed;
            amountBox.Text = existing.Tutar.ToString("0.00", turkish);
            noteBox.Text = existing.Aciklama;
            methodBox.SelectedItem = existing.OdemeYontemi;
        }

        root.Children.Add(new TextBlock { Text = "Tutar (₺) *" });
        root.Children.Add(amountBox);
        root.Children.Add(new TextBlock { Text = "Yöntem" });
        root.Children.Add(methodBox);
        root.Children.Add(new TextBlock { Text = "Açıklama" });
        root.Children.Add(noteBox);
        var save = new Button { Content = "Kaydet", HorizontalAlignment = HorizontalAlignment.Right, Style = (Style)Application.Current.Resources["SuccessButton"] };
        save.Click += (_, _) =>
        {
            if (!decimal.TryParse(amountBox.Text, NumberStyles.Number, turkish, out var value) || value <= 0)
            {
                MessageBox.Show("Tutar 0'dan büyük olmalıdır.");
                return;
            }
            DialogResult = true;
        };
        root.Children.Add(save);
        Content = root;
    }

    private void SetDefaultAmount()
    {
        amountBox.Text = SelectedTarget is { DefaultAmount: > 0 } target
            ? target.DefaultAmount.ToString("0.00", turkish)
            : "";
    }

    private sealed record PaymentTarget(int? SaleId, int? PlanId, string Display, decimal DefaultAmount);
}

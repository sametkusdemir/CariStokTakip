using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using CariStokTakip;
namespace CariStokTakip.Data;
public class AppDbContext : DbContext
{
    public DbSet<Musteri> Musteriler=>Set<Musteri>(); public DbSet<Urun> Urunler=>Set<Urun>(); public DbSet<Satis> Satislar=>Set<Satis>(); public DbSet<SatisDetay> SatisDetaylar=>Set<SatisDetay>(); public DbSet<Odeme> Odemeler=>Set<Odeme>(); public DbSet<VadeliOdemePlan> VadeliOdemePlanlari=>Set<VadeliOdemePlan>(); public DbSet<Evrak> Evraklar=>Set<Evrak>();
    protected override void OnConfiguring(DbContextOptionsBuilder options) { if(!options.IsConfigured) { var cfg=new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json",false).Build(); options.UseSqlServer(cfg.GetConnectionString("DefaultConnection")); } }
    protected override void OnModelCreating(ModelBuilder b) {
        b.Entity<Musteri>().ToTable("Musteriler").HasKey(x=>x.MusteriID); b.Entity<Musteri>().Property(x=>x.Ad).HasMaxLength(100).IsRequired(); b.Entity<Musteri>().Property(x=>x.Soyad).HasMaxLength(100).IsRequired(); b.Entity<Musteri>().Property(x=>x.Aciklama).HasMaxLength(500);
        b.Entity<Urun>().ToTable("Urunler").HasKey(x=>x.UrunID); b.Entity<Urun>().Property(x=>x.UrunAdi).HasMaxLength(200).IsRequired(); b.Entity<Urun>().Property(x=>x.BirimFiyat).HasPrecision(18,2); b.Entity<Urun>().Property(x=>x.StokMiktari).HasPrecision(18,2); b.Entity<Urun>().Property(x=>x.KritikStokSeviyesi).HasPrecision(18,2);
        b.Entity<Satis>().ToTable("Satislar").HasKey(x=>x.SatisID); b.Entity<Satis>().HasOne<Musteri>().WithMany().HasForeignKey(x=>x.MusteriID); b.Entity<Satis>().HasMany(x=>x.Detaylar).WithOne(x=>x.Satis).HasForeignKey(x=>x.SatisID); b.Entity<Satis>().HasMany(x=>x.Vadeler).WithOne(x=>x.Satis).HasForeignKey(x=>x.SatisID);
        b.Entity<SatisDetay>().ToTable("SatisDetay").HasKey(x=>x.SatisDetayID); b.Entity<SatisDetay>().Property(x=>x.Miktar).HasPrecision(18,2); b.Entity<SatisDetay>().Property(x=>x.BirimFiyat).HasPrecision(18,2); b.Entity<SatisDetay>().Property(x=>x.ToplamTutar).HasComputedColumnSql("CONVERT(decimal(18,2),[Miktar]*[BirimFiyat])",stored:true); b.Entity<SatisDetay>().HasOne(x=>x.Urun).WithMany().HasForeignKey(x=>x.UrunID);
        b.Entity<Odeme>().ToTable("Odemeler").HasKey(x=>x.OdemeID); b.Entity<Odeme>().HasOne<Musteri>().WithMany().HasForeignKey(x=>x.MusteriID); b.Entity<Odeme>().HasOne<Satis>().WithMany().HasForeignKey(x=>x.SatisID).OnDelete(DeleteBehavior.NoAction); b.Entity<Odeme>().Property(x=>x.Tutar).HasPrecision(18,2); b.Entity<VadeliOdemePlan>().ToTable("VadeliOdemePlani").HasKey(x=>x.PlanID); b.Entity<VadeliOdemePlan>().Property(x=>x.Tutar).HasPrecision(18,2); b.Entity<VadeliOdemePlan>().HasOne<Odeme>().WithMany().HasForeignKey(x=>x.OdemeID);
        b.Entity<Evrak>().ToTable("Evraklar").HasKey(x=>x.EvrakID); b.Entity<Evrak>().Property(x=>x.Tutar).HasPrecision(18,2); b.Entity<Evrak>().Property(x=>x.EvrakTuru).HasMaxLength(10).IsRequired(); b.Entity<Evrak>().Property(x=>x.Aciklama).HasMaxLength(500); b.Entity<Evrak>().HasOne<Musteri>().WithMany().HasForeignKey(x=>x.MusteriID);
        b.Entity<CariOzet>().HasNoKey().ToView("MusteriCariOzet");
    }
}

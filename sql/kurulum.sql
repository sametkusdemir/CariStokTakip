/* SSMS'te bu dosyayı açıp F5 ile çalıştırın. İsim çakışıyorsa mevcut DB silinmez. */
IF DB_ID(N'CariStokTakip') IS NULL CREATE DATABASE [CariStokTakip];
GO
USE [CariStokTakip];
GO
CREATE TABLE dbo.Musteriler(
 MusteriID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Musteriler PRIMARY KEY,
 Ad nvarchar(100) NOT NULL, Soyad nvarchar(100) NOT NULL, Telefon nvarchar(30) NULL, Adres nvarchar(300) NULL,
 Aciklama nvarchar(500) NULL, KayitTarihi datetime2 NOT NULL CONSTRAINT DF_Musteriler_KayitTarihi DEFAULT SYSDATETIME());
CREATE TABLE dbo.Urunler(
 UrunID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Urunler PRIMARY KEY, UrunAdi nvarchar(200) NOT NULL,
 BirimFiyat decimal(18,2) NOT NULL CONSTRAINT CK_Urunler_Fiyat CHECK(BirimFiyat>0),
 StokMiktari decimal(18,2) NOT NULL CONSTRAINT CK_Urunler_Stok CHECK(StokMiktari>=0),
 KritikStokSeviyesi decimal(18,2) NOT NULL CONSTRAINT DF_Urunler_Kritik DEFAULT 5 CONSTRAINT CK_Urunler_Kritik CHECK(KritikStokSeviyesi>=0),
 GuncellemeTarihi datetime2 NOT NULL CONSTRAINT DF_Urunler_Guncelleme DEFAULT SYSDATETIME());
CREATE TABLE dbo.Satislar(SatisID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Satislar PRIMARY KEY, MusteriID int NOT NULL, SatisTarihi datetime2 NOT NULL CONSTRAINT DF_Satislar_Tarih DEFAULT SYSDATETIME(), CONSTRAINT FK_Satislar_Musteriler FOREIGN KEY(MusteriID) REFERENCES dbo.Musteriler(MusteriID));
CREATE TABLE dbo.SatisDetay(SatisDetayID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SatisDetay PRIMARY KEY, SatisID int NOT NULL, UrunID int NOT NULL, Miktar decimal(18,2) NOT NULL CONSTRAINT CK_SatisDetay_Miktar CHECK(Miktar>0), BirimFiyat decimal(18,2) NOT NULL CONSTRAINT CK_SatisDetay_Fiyat CHECK(BirimFiyat>0), ToplamTutar AS CONVERT(decimal(18,2),Miktar*BirimFiyat) PERSISTED, CONSTRAINT FK_SatisDetay_Satislar FOREIGN KEY(SatisID) REFERENCES dbo.Satislar(SatisID), CONSTRAINT FK_SatisDetay_Urunler FOREIGN KEY(UrunID) REFERENCES dbo.Urunler(UrunID));
CREATE TABLE dbo.Odemeler(OdemeID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Odemeler PRIMARY KEY, MusteriID int NOT NULL, SatisID int NULL, OdemeTarihi datetime2 NOT NULL CONSTRAINT DF_Odemeler_Tarih DEFAULT SYSDATETIME(), Tutar decimal(18,2) NOT NULL CONSTRAINT CK_Odemeler_Tutar CHECK(Tutar>0), OdemeYontemi nvarchar(30) NOT NULL, Aciklama nvarchar(500) NULL, CONSTRAINT FK_Odemeler_Musteriler FOREIGN KEY(MusteriID) REFERENCES dbo.Musteriler(MusteriID), CONSTRAINT FK_Odemeler_Satislar FOREIGN KEY(SatisID) REFERENCES dbo.Satislar(SatisID));
CREATE TABLE dbo.VadeliOdemePlani(PlanID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_VadeliOdemePlani PRIMARY KEY, SatisID int NOT NULL, VadeTarihi date NOT NULL, Tutar decimal(18,2) NOT NULL CONSTRAINT CK_VadeliOdeme_Tutar CHECK(Tutar>0), OdendiMi bit NOT NULL CONSTRAINT DF_VadeliOdeme_Odendi DEFAULT 0, OdemeID int NULL, Aciklama nvarchar(500) NULL, CONSTRAINT FK_Vadeli_Satislar FOREIGN KEY(SatisID) REFERENCES dbo.Satislar(SatisID), CONSTRAINT FK_Vadeli_Odemeler FOREIGN KEY(OdemeID) REFERENCES dbo.Odemeler(OdemeID));
CREATE TABLE dbo.Evraklar(EvrakID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Evraklar PRIMARY KEY, MusteriID int NOT NULL, EvrakTuru nvarchar(10) NOT NULL CONSTRAINT CK_Evraklar_Tur CHECK(EvrakTuru IN(N'Alinan',N'Verilen')), Tutar decimal(18,2) NOT NULL CONSTRAINT CK_Evraklar_Tutar CHECK(Tutar>0), EvrakTarihi date NOT NULL, VadeTarihi date NOT NULL, Aciklama nvarchar(500) NULL, OdendiMi bit NOT NULL CONSTRAINT DF_Evraklar_Odendi DEFAULT 0, CONSTRAINT FK_Evraklar_Musteriler FOREIGN KEY(MusteriID) REFERENCES dbo.Musteriler(MusteriID));
GO
CREATE VIEW dbo.MusteriCariOzet AS
WITH B AS(SELECT s.MusteriID,SUM(d.ToplamTutar) ToplamBorc FROM dbo.Satislar s JOIN dbo.SatisDetay d ON d.SatisID=s.SatisID GROUP BY s.MusteriID),
O AS(SELECT MusteriID,SUM(Tutar) ToplamOdeme FROM dbo.Odemeler GROUP BY MusteriID)
SELECT m.MusteriID,m.Ad,m.Soyad,m.Aciklama,COALESCE(B.ToplamBorc,0) ToplamBorc,COALESCE(O.ToplamOdeme,0) ToplamOdeme,COALESCE(B.ToplamBorc,0)-COALESCE(O.ToplamOdeme,0) KalanBakiye FROM dbo.Musteriler m LEFT JOIN B ON B.MusteriID=m.MusteriID LEFT JOIN O ON O.MusteriID=m.MusteriID;
GO
CREATE VIEW dbo.KritikStokUyarilari AS SELECT UrunID,UrunAdi,BirimFiyat,StokMiktari,KritikStokSeviyesi FROM dbo.Urunler WHERE StokMiktari<=KritikStokSeviyesi;
GO

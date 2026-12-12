/* Ödemeyi belirli bir satışla ilişkilendirebilmek için mevcut veritabanını günceller.
   Eski ödemeler Genel ödeme olarak kalır; hiçbir kayıt silinmez. */
USE [CariStokTakip];
GO
IF OBJECT_ID(N'dbo.Satislar',N'U') IS NULL OR OBJECT_ID(N'dbo.Odemeler',N'U') IS NULL
    THROW 50003, N'Satış veya ödeme tablosu bulunamadı. Önce sql/kurulum.sql dosyasını çalıştırın.', 1;
GO
IF COL_LENGTH(N'dbo.Odemeler',N'SatisID') IS NULL
    ALTER TABLE dbo.Odemeler ADD SatisID int NULL;
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Odemeler_Satislar' AND parent_object_id=OBJECT_ID(N'dbo.Odemeler'))
    ALTER TABLE dbo.Odemeler ADD CONSTRAINT FK_Odemeler_Satislar FOREIGN KEY(SatisID) REFERENCES dbo.Satislar(SatisID);
GO

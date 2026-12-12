/* Eski veritabanlarındaki satış/ödeme/vade tutarlarını EF modelinin beklediği
   decimal(18,2) türüne getirir. Mevcut sayısal kayıtlar korunur. */
USE [CariStokTakip];
GO
IF OBJECT_ID(N'dbo.SatisDetay',N'U') IS NULL OR OBJECT_ID(N'dbo.Odemeler',N'U') IS NULL OR OBJECT_ID(N'dbo.VadeliOdemePlani',N'U') IS NULL
    THROW 50002, N'Satış ve ödeme tabloları bulunamadı. Önce sql/kurulum.sql dosyasını çalıştırın.', 1;
GO

/* Görünüm hesaplanan satış tutarını kullandığı için dönüşüm boyunca kaldırılır. */
IF OBJECT_ID(N'dbo.MusteriCariOzet',N'V') IS NOT NULL DROP VIEW dbo.MusteriCariOzet;
GO

/* İlgili sütunlara bağlı CHECK kısıtlarını bulup kaldır. */
DECLARE @sql nvarchar(max)=N'';
SELECT @sql += N'ALTER TABLE '+QUOTENAME(OBJECT_SCHEMA_NAME(cc.parent_object_id))+N'.'+QUOTENAME(OBJECT_NAME(cc.parent_object_id))+N' DROP CONSTRAINT '+QUOTENAME(cc.name)+N';'
FROM sys.check_constraints cc
WHERE (cc.parent_object_id=OBJECT_ID(N'dbo.SatisDetay') AND (cc.definition LIKE N'%Miktar%' OR cc.definition LIKE N'%BirimFiyat%'))
   OR (cc.parent_object_id=OBJECT_ID(N'dbo.Odemeler') AND cc.definition LIKE N'%Tutar%')
   OR (cc.parent_object_id=OBJECT_ID(N'dbo.VadeliOdemePlani') AND cc.definition LIKE N'%Tutar%');
IF @sql<>N'' EXEC sys.sp_executesql @sql;

IF COL_LENGTH(N'dbo.SatisDetay',N'ToplamTutar') IS NOT NULL
    ALTER TABLE dbo.SatisDetay DROP COLUMN ToplamTutar;

ALTER TABLE dbo.SatisDetay ALTER COLUMN Miktar decimal(18,2) NOT NULL;
ALTER TABLE dbo.SatisDetay ALTER COLUMN BirimFiyat decimal(18,2) NOT NULL;
ALTER TABLE dbo.Odemeler ALTER COLUMN Tutar decimal(18,2) NOT NULL;
ALTER TABLE dbo.VadeliOdemePlani ALTER COLUMN Tutar decimal(18,2) NOT NULL;

ALTER TABLE dbo.SatisDetay ADD ToplamTutar AS CONVERT(decimal(18,2),Miktar*BirimFiyat) PERSISTED;
ALTER TABLE dbo.SatisDetay ADD CONSTRAINT CK_SatisDetay_Miktar CHECK(Miktar>0);
ALTER TABLE dbo.SatisDetay ADD CONSTRAINT CK_SatisDetay_Fiyat CHECK(BirimFiyat>0);
ALTER TABLE dbo.Odemeler ADD CONSTRAINT CK_Odemeler_Tutar CHECK(Tutar>0);
ALTER TABLE dbo.VadeliOdemePlani ADD CONSTRAINT CK_VadeliOdeme_Tutar CHECK(Tutar>0);
GO

CREATE VIEW dbo.MusteriCariOzet AS
WITH B AS(SELECT s.MusteriID,SUM(d.ToplamTutar) ToplamBorc FROM dbo.Satislar s JOIN dbo.SatisDetay d ON d.SatisID=s.SatisID GROUP BY s.MusteriID),
O AS(SELECT MusteriID,SUM(Tutar) ToplamOdeme FROM dbo.Odemeler GROUP BY MusteriID)
SELECT m.MusteriID,m.Ad,m.Soyad,m.Aciklama,COALESCE(B.ToplamBorc,0) ToplamBorc,COALESCE(O.ToplamOdeme,0) ToplamOdeme,COALESCE(B.ToplamBorc,0)-COALESCE(O.ToplamOdeme,0) KalanBakiye FROM dbo.Musteriler m LEFT JOIN B ON B.MusteriID=m.MusteriID LEFT JOIN O ON O.MusteriID=m.MusteriID;
GO

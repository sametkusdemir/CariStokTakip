/* Eski CariStokTakip veritabanlarındaki int ürün değerlerini uygulamanın
   kullandığı decimal(18,2) tipine dönüştürür. Mevcut sayısal değerler korunur. */
USE [CariStokTakip];
GO
IF OBJECT_ID(N'dbo.Urunler', N'U') IS NULL
    THROW 50001, N'dbo.Urunler tablosu bulunamadı. Önce kurulum.sql dosyasını çalıştırın.', 1;
GO

/* İlgili sütunlara bağlı eski CHECK kısıtlarını dönüşümden önce kaldır. */
DECLARE @komut nvarchar(max) = N'';
SELECT @komut += N'ALTER TABLE dbo.Urunler DROP CONSTRAINT ' + QUOTENAME(cc.name) + N';'
FROM sys.check_constraints cc
WHERE cc.parent_object_id = OBJECT_ID(N'dbo.Urunler')
  AND (cc.definition LIKE N'%BirimFiyat%'
    OR cc.definition LIKE N'%StokMiktari%'
    OR cc.definition LIKE N'%KritikStokSeviyesi%');
IF @komut <> N'' EXEC sys.sp_executesql @komut;

/* Fiyat/stok sütunlarına bağlı eski varsayılanları dönüşüm öncesi kaldır.
   Kritik stok seviyesi varsayılanını işlem sonunda yeniden kuracağız. */
SET @komut = N'';
SELECT @komut += N'ALTER TABLE dbo.Urunler DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
FROM sys.default_constraints dc
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Urunler')
  AND c.name IN (N'BirimFiyat', N'StokMiktari', N'KritikStokSeviyesi');
IF @komut <> N'' EXEC sys.sp_executesql @komut;

ALTER TABLE dbo.Urunler ALTER COLUMN BirimFiyat decimal(18,2) NOT NULL;
ALTER TABLE dbo.Urunler ALTER COLUMN StokMiktari decimal(18,2) NOT NULL;
ALTER TABLE dbo.Urunler ALTER COLUMN KritikStokSeviyesi decimal(18,2) NOT NULL;

ALTER TABLE dbo.Urunler ADD CONSTRAINT CK_Urunler_Fiyat CHECK (BirimFiyat > 0);
ALTER TABLE dbo.Urunler ADD CONSTRAINT CK_Urunler_Stok CHECK (StokMiktari >= 0);
ALTER TABLE dbo.Urunler ADD CONSTRAINT CK_Urunler_Kritik CHECK (KritikStokSeviyesi >= 0);
ALTER TABLE dbo.Urunler ADD CONSTRAINT DF_Urunler_Kritik DEFAULT (5) FOR KritikStokSeviyesi;
GO

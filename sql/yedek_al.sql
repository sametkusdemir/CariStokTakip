/*
  CariStokTakip tam yedeği.
  Yedek klasörünü değiştirmek için @BackupDirectory değerini düzenleyin.
  Bu klasöre SQL Server hizmet hesabının yazma izni olmalıdır.
*/
SET NOCOUNT ON;

DECLARE @DatabaseName sysname = N'CariStokTakip';
DECLARE @BackupDirectory nvarchar(400) = N'D:\SQLYedekler\';
DECLARE @Stamp char(13) = CONVERT(char(8), GETDATE(), 112) + '_' + REPLACE(CONVERT(char(5), GETDATE(), 108), ':', '');
DECLARE @BackupFile nvarchar(1000) = @BackupDirectory + N'CariStokTakip_' + @Stamp + N'.bak';
DECLARE @Command nvarchar(max);

IF DB_ID(@DatabaseName) IS NULL
    THROW 51001, N'CariStokTakip veritabanı bulunamadı.', 1;

/* Hedef klasör yoksa SQL Server hizmet hesabıyla oluşturmayı dene. */
EXEC master.dbo.xp_create_subdir @BackupDirectory;

SET @Command = N'BACKUP DATABASE ' + QUOTENAME(@DatabaseName)
    + N' TO DISK = N''' + REPLACE(@BackupFile, N'''', N'''''')
    + N''' WITH INIT, CHECKSUM, STATS = 10;';
EXEC sys.sp_executesql @Command;

SET @Command = N'RESTORE VERIFYONLY FROM DISK = N''' + REPLACE(@BackupFile, N'''', N'''''') + N''' WITH CHECKSUM;';
EXEC sys.sp_executesql @Command;

PRINT N'Yedek oluşturuldu ve doğrulandı: ' + @BackupFile;
GO

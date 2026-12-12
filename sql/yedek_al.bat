@echo off
setlocal

REM yedek_al.sql dosyasi bu BAT dosyasiyla ayni klasorde bulunmali.
REM Yedek klasorunu degistirirseniz BACKUP_FOLDER ile SQL dosyasindaki yolu eslestirin.
set "BACKUP_FOLDER=D:\SQLYedekler"
set "SQL_SERVER=localhost\SQLEXPRESS"
set "SQL_SCRIPT=%~dp0yedek_al.sql"

if not exist "%BACKUP_FOLDER%" mkdir "%BACKUP_FOLDER%"
if not exist "%BACKUP_FOLDER%" (
    echo HATA: Yedek klasoru olusturulamadi: "%BACKUP_FOLDER%"
    exit /b 4
)

if not exist "%SQL_SCRIPT%" (
    echo HATA: SQL betigi bulunamadi: "%SQL_SCRIPT%"
    exit /b 2
)

where sqlcmd >nul 2>nul
if errorlevel 1 (
    echo HATA: sqlcmd bulunamadi. SQL Server Command Line Utilities kurulu ve PATH icinde olmali.
    exit /b 3
)

sqlcmd -S "%SQL_SERVER%" -E -b -i "%SQL_SCRIPT%"
if errorlevel 1 (
    echo Yedekleme basarisiz. SQL Server izinlerini, klasor yolunu ve sqlcmd kurulumunu kontrol edin.
    exit /b 1
)

echo Yedekleme tamamlandi.
exit /b 0

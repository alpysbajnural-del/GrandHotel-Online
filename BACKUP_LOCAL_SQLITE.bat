@echo off
setlocal
cd /d "%~dp0"
if not exist "App_Data\grandhotel.db" (
 echo No local SQLite database found yet.
 pause
 exit /b 1
)
echo FIRST stop the GRAND HOTEL program, otherwise copying a live SQLite database can corrupt the backup.
choice /C YN /M "Is the site fully stopped"
if errorlevel 2 exit /b 0
if not exist "Backups" mkdir "Backups"
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd-HHmmss"') do set T=%%i
copy /Y "App_Data\grandhotel.db" "Backups\grandhotel-%T%.db"
echo Backup completed. Keep the Backups folder PRIVATE and outside public wwwroot.
pause

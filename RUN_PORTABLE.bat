@echo off
cd /d "%~dp0"
set GRANDHOTEL_PORT=0
set GRANDHOTEL_OPEN_BROWSER=1
set ASPNETCORE_ENVIRONMENT=Production
GrandHotel.exe
pause

@echo off
cd /d "%~dp0"
dotnet publish GrandHotel.csproj -c Release -r win-x64 --self-contained true -o "%~dp0PORTABLE_WIN_X64"
if errorlevel 1 (echo Publish failed & pause & exit /b 1)
copy /Y "%~dp0RUN_PORTABLE.bat" "%~dp0PORTABLE_WIN_X64\RUN_PORTABLE.bat"
echo Copy PORTABLE_WIN_X64 folder to another Windows x64 PC. No SDK required there.
pause

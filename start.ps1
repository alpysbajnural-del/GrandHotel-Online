$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
try {
    Write-Host 'GRAND HOTEL C# V8 | .NET 10 + SQLite local / PostgreSQL online' -ForegroundColor Cyan
    & dotnet --version
    if ($LASTEXITCODE -ne 0) { throw 'Install .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0' }
    Write-Host 'Restoring packages (internet needed on first run)...'
    & dotnet restore
    if ($LASTEXITCODE -ne 0) { throw 'Package restore failed.' }
    & dotnet build --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    # Prefer 5080, but let Kestrel choose a free port if an old site is running.
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 5080)
    try { $listener.Start(); $env:GRANDHOTEL_PORT = '5080' }
    catch { $env:GRANDHOTEL_PORT = '0' }
    finally { $listener.Stop() }
    $env:GRANDHOTEL_OPEN_BROWSER = '1'
    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    Write-Host 'Starting site. The browser opens automatically. Keep this window open.' -ForegroundColor Green
    & dotnet run --no-build --no-launch-profile
    if ($LASTEXITCODE -ne 0) { throw 'Startup failed. Send error text, without private data.' }
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}

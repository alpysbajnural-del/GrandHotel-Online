$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$dir = Join-Path $PSScriptRoot 'wwwroot\images'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$items = Get-Content (Join-Path $PSScriptRoot 'photos.json') -Raw | ConvertFrom-Json
$ok = 0
foreach ($item in $items) {
    $path = Join-Path $dir $item.file
    if (Test-Path $path) { $ok++; continue }
    $temp = "$path.tmp"
    try {
        Write-Host "Downloading $($item.file)..."
        Invoke-WebRequest -Uri $item.url -UseBasicParsing -TimeoutSec 15 -OutFile $temp
        $bytes = [System.IO.File]::ReadAllBytes($temp)
        if ($bytes.Length -lt 1000 -or $bytes[0] -ne 255 -or $bytes[1] -ne 216) { throw 'Not a JPEG image' }
        Move-Item $temp $path -Force
        $ok++
    } catch {
        Write-Host "Skipped $($item.file): $($_.Exception.Message)" -ForegroundColor Yellow
        Remove-Item $temp -ErrorAction SilentlyContinue
    }
}
Write-Host "Photos saved: $ok / $($items.Count). You can rerun DOWNLOAD_PHOTOS.bat to retry missing files." -ForegroundColor Cyan

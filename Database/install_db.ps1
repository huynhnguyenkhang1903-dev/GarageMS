# =============================================================
# GARAGE MS - Script cài đặt Database tự động
# Chạy tất cả script SQL theo thứ tự lên LocalDB / SQL Server
# -------------------------------------------------------------
# Cách dùng:  powershell -ExecutionPolicy Bypass -File .\install_db.ps1
# =============================================================

param(
    [string]$Server = "(localdb)\MSSQLLocalDB",
    [string]$SqlCmd = "sqlcmd",
    [switch]$All
)

$ErrorActionPreference = "Stop"
$scriptDir = $PSScriptRoot

Write-Host "=== Cài đặt Database GarageMS ===" -ForegroundColor Cyan
Write-Host "Server  : $Server"

# Khởi động LocalDB nếu có
try {
    & sqllocaldb start MSSQLLocalDB 2>$null | Out-Null
    Write-Host "LocalDB MSSQLLocalDB đang chạy." -ForegroundColor Green
} catch {}

# Mặc định chỉ chạy 01-07. Dùng -All để chạy cả 08 (backup), 09 (drop)
$files = Get-ChildItem -Path $scriptDir -Filter "*.sql" | Sort-Object Name | Where-Object {
    $_.Name -notmatch "^08_" -or $All
} | Where-Object {
    $_.Name -notmatch "^09_" -or $All
}

foreach ($file in $files) {
    Write-Host "Đang chạy: $($file.Name) ..." -NoNewline
    & $SqlCmd -S $Server -E -b -f 65001 -i $file.FullName | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "  [THẤT BẠI]" -ForegroundColor Red
        Write-Error "Script $($file.Name) lỗi. Dừng cài đặt."
        exit 1
    }
    Write-Host "  [OK]" -ForegroundColor Green
}

Write-Host "=== Hoàn tất cài đặt Database GarageMS ===" -ForegroundColor Green
Write-Host "Tài khoản mặc định: admin / Admin@123"

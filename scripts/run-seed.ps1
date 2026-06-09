param(
  [string]$ContainerName = "backend_tads3_mysql",
  [string]$Database = "backend_tads3",
  [string]$User = "tads3user",
  [string]$Password = "tads3password"
)

$ErrorActionPreference = "Stop"

$ScriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$SeedFile = Join-Path $ScriptDirectory "seed-demo-data.sql"

if (-not (Test-Path -LiteralPath $SeedFile)) {
  throw "Seed file not found: $SeedFile"
}

Get-Content -LiteralPath $SeedFile -Raw |
  docker exec -i $ContainerName mysql "-u$User" "-p$Password" $Database

Write-Host "Demo data inserted successfully."

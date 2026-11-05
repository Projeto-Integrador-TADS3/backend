# Carrega dados de demonstração no MySQL do docker-compose.
# Uso:  .\scripts\run-seed.ps1            # dados de demonstração
#       .\scripts\run-seed.ps1 -Volume    # demonstração + 250 propostas de carga
# Pré-requisitos: API já iniciada (tabelas criadas) e um usuário Admin cadastrado.
param(
  [string]$ContainerName = "backend_tads3_mysql",
  [string]$ApiContainerName = "backend_tads3_api",
  [string]$Database = "backend_tads3",
  [string]$User = "tads3user",
  [string]$Password = "tads3password",
  [switch]$Volume
)

$ErrorActionPreference = "Stop"
$ScriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path

function Invoke-SeedFile([string]$FileName) {
  $SeedFile = Join-Path $ScriptDirectory $FileName
  if (-not (Test-Path -LiteralPath $SeedFile)) { throw "Arquivo não encontrado: $SeedFile" }
  Write-Host "-> $FileName"
  Get-Content -LiteralPath $SeedFile -Raw -Encoding UTF8 |
    docker exec -i $ContainerName mysql --default-character-set=utf8mb4 "-u$User" "-p$Password" $Database
  if ($LASTEXITCODE -ne 0) { throw "Falha ao executar $FileName" }
}

Invoke-SeedFile "seed-demo-data.sql"
if ($Volume) { Invoke-SeedFile "seed-many-proposals.sql" }

# Reiniciar a API gera o histórico inicial de versões dos cadastros inseridos.
if (docker ps --format "{{.Names}}" | Select-String -Pattern "^$ApiContainerName$" -Quiet) {
  docker restart $ApiContainerName | Out-Null
  Write-Host "API reiniciada para gerar o histórico de versões."
}

Write-Host "Dados de demonstração carregados."

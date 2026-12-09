<#
.SYNOPSIS
    Construye y levanta Parque Sur en Docker (PostgreSQL, API, frontend y correo de prueba) listo para una demo.

.DESCRIPTION
    1. Comprueba Docker y, si Docker Desktop no está corriendo, lo arranca y espera al motor.
    2. Si falta deploy/.env, lo crea con contraseñas y clave JWT al azar (y completa las claves que le falten).
    3. Construye las imágenes del backend (API + migrador, Release) y del frontend (build de producción).
    4. Levanta los contenedores: PostgreSQL → base y roles → migraciones → API → frontend (+ mailpit).
    5. Espera a que la API responda a través del frontend y abre el navegador.
    6. Con -AdminEmail, deja a ese usuario como Admin (si no existe, lo registra).

    Sin -ConObservabilidad no se levanta Elastic Stack (Kibana), que pesa ~2 GB de RAM y no hace falta para la demo.

.PARAMETER SinBuild
    No reconstruye las imágenes: usa las ya construidas. Útil sin internet (construir antes, con conexión).

.PARAMETER ConObservabilidad
    Levanta también Elasticsearch, Kibana y APM Server (http://localhost:5601).

.PARAMETER AdminEmail
    Email del usuario al que se le da el rol Admin. Si todavía no existe, se registra con datos de ejemplo.

.PARAMETER AdminPassword
    Contraseña para registrar al Admin si no existe (si falta, se pide). Mínimo 8 caracteres, con mayúscula,
    minúscula, dígito y símbolo.

.PARAMETER SinNavegador
    No abre el navegador al terminar.

.PARAMETER Detener
    Detiene los contenedores (conserva los datos) y termina.

.EXAMPLE
    .\deploy\demo.ps1
.EXAMPLE
    .\deploy\demo.ps1 -AdminEmail admin@parquesur.test
.EXAMPLE
    .\deploy\demo.ps1 -SinBuild
.EXAMPLE
    .\deploy\demo.ps1 -Detener
#>
[CmdletBinding()]
param(
    [switch] $SinBuild,
    [switch] $ConObservabilidad,
    [string] $AdminEmail,
    [string] $AdminPassword,
    [switch] $SinNavegador,
    [switch] $Detener
)

$ErrorActionPreference = 'Stop'
$DeployDir = $PSScriptRoot
$EnvFile = Join-Path $DeployDir '.env'
$StartedAt = Get-Date

# --- Utilidades -----------------------------------------------------------------------------------

function Write-Step([string] $Text) { Write-Host "`n==> $Text" -ForegroundColor Cyan }
function Write-Ok([string] $Text) { Write-Host "    $Text" -ForegroundColor Green }
function Write-Info([string] $Text) { Write-Host "    $Text" -ForegroundColor Gray }

function Stop-WithError([string] $Text) {
    Write-Host "`nERROR: $Text" -ForegroundColor Red
    Pop-Location -ErrorAction SilentlyContinue
    exit 1
}

# Ejecuta un comando nativo sin que su stderr (donde docker escribe el progreso) se tome como error en PowerShell 5.1.
function Invoke-Native([scriptblock] $Command, [switch] $Quiet) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        if ($Quiet) { & $Command *> $null } else { & $Command | Out-Host }
        return $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
}

function Test-DockerEngine { (Invoke-Native { docker info --format '{{.ServerVersion}}' } -Quiet) -eq 0 }

function Read-EnvFile([string] $Path) {
    $values = @{}
    foreach ($line in Get-Content -LiteralPath $Path -Encoding UTF8) {
        if ($line -match '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*?)\s*$') { $values[$Matches[1]] = $Matches[2] }
    }
    return $values
}

# Contraseña al azar (mayúsculas, minúsculas, dígitos y símbolos), sin caracteres que rompan la connection string, el
# .env o el shell.
function New-Secret([int] $Length = 24) {
    $sets = @('ABCDEFGHJKLMNPQRSTUVWXYZ', 'abcdefghijkmnopqrstuvwxyz', '23456789', '-_.')
    $all = -join $sets
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes = New-Object byte[] 4
    $pick = {
        param([string] $from)
        $rng.GetBytes($bytes)
        $from[[BitConverter]::ToUInt32($bytes, 0) % $from.Length]
    }
    $chars = @($sets | ForEach-Object { & $pick $_ })
    while ($chars.Count -lt $Length) { $chars += & $pick $all }
    # Mezclar para que los obligatorios no queden siempre al principio; que empiece con letra (un "-" inicial
    # se tomaría como opción en la línea de comandos de db-init)
    $shuffled = -join ($chars | Sort-Object { $rng.GetBytes($bytes); [BitConverter]::ToUInt32($bytes, 0) })
    return "$(& $pick $sets[0])$shuffled"
}

# Status HTTP de una URL (0 si no responde). PowerShell 5.1 lanza excepción con los 4xx/5xx.
function Get-HttpStatus([string] $Url) {
    try {
        return [int] (Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5).StatusCode
    } catch [System.Net.WebException] {
        if ($_.Exception.Response) { return [int] $_.Exception.Response.StatusCode }
        return 0
    } catch {
        return 0
    }
}

# --- Docker ---------------------------------------------------------------------------------------

Push-Location $DeployDir

$ComposeArgs = @('compose', '-f', 'docker-compose.yml')
if (-not $ConObservabilidad) { $ComposeArgs += @('-f', 'docker-compose.sin-observabilidad.yml') }

Write-Step 'Comprobando Docker'
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Stop-WithError 'No se encontró docker. Instalar Docker Desktop: https://www.docker.com/products/docker-desktop/'
}

if (-not (Test-DockerEngine)) {
    # Instalación para todos (Program Files) o por usuario (AppData\Local\Programs), o junto a docker.exe (…\resources\bin)
    $dockerCli = (Get-Command docker).Source
    $dockerDesktop = @(
        (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\Docker Desktop.exe'),
        (Join-Path (Split-Path (Split-Path (Split-Path $dockerCli))) 'Docker Desktop.exe')
    ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $dockerDesktop) {
        Stop-WithError 'Docker no está corriendo y no se encontró Docker Desktop. Abrirlo a mano y volver a ejecutar.'
    }
    Write-Info 'Arrancando Docker Desktop (puede tardar un minuto)…'
    Start-Process -FilePath $dockerDesktop | Out-Null
    $deadline = (Get-Date).AddMinutes(4)
    while (-not (Test-DockerEngine)) {
        if ((Get-Date) -gt $deadline) { Stop-WithError 'Docker Desktop no terminó de arrancar en 4 minutos.' }
        Start-Sleep -Seconds 3
    }
}
Write-Ok 'Docker listo.'

if ($Detener) {
    Write-Step 'Deteniendo los contenedores (los datos se conservan)'
    # Con los dos archivos y sin servicios: detiene todo el proyecto, también Elastic si estaba levantado
    if ((Invoke-Native { docker compose -f docker-compose.yml stop }) -ne 0) { Stop-WithError 'No se pudieron detener.' }
    Write-Ok 'Listo. Para volver a levantar: .\deploy\demo.ps1 -SinBuild'
    Pop-Location
    exit 0
}

# --- Configuración (deploy/.env) ------------------------------------------------------------------

Write-Step 'Configuración'
$generated = [ordered]@{
    POSTGRES_PASSWORD = New-Secret
    APP_DB_PASSWORD   = New-Secret
    TESTS_DB_PASSWORD = New-Secret
    JWT_KEY           = New-Secret 48
}
# UTF-8 sin BOM: docker compose no espera el BOM en el .env
$utf8 = New-Object System.Text.UTF8Encoding $false
if (-not (Test-Path -LiteralPath $EnvFile)) {
    $template = Get-Content -LiteralPath (Join-Path $DeployDir '.env.example') -Encoding UTF8
    $content = foreach ($line in $template) {
        if ($line -match '^([A-Z_]+)=\s*$' -and $generated.Contains($Matches[1])) { "$($Matches[1])=$($generated[$Matches[1]])" }
        else { $line }
    }
    [System.IO.File]::WriteAllLines($EnvFile, [string[]] $content, $utf8)
    Write-Ok 'Creado deploy/.env con contraseñas al azar (no se versiona).'
} else {
    # Un .env anterior (p. ej. de cuando la base era SQL Server) puede no tener las claves nuevas: se agregan al azar
    $existing = Read-EnvFile $EnvFile
    $added = @($generated.Keys | Where-Object { [string]::IsNullOrWhiteSpace($existing[$_]) })
    if ($added) {
        $lines = @(Get-Content -LiteralPath $EnvFile -Encoding UTF8 | Where-Object { $_ -notmatch "^($($added -join '|'))=\s*$" })
        $lines += $added | ForEach-Object { "$_=$($generated[$_])" }
        [System.IO.File]::WriteAllLines($EnvFile, [string[]] $lines, $utf8)
        Write-Ok "Usando deploy/.env existente; se agregaron: $($added -join ', ')."
    } else {
        Write-Ok 'Usando deploy/.env existente.'
    }
}

$envValues = Read-EnvFile $EnvFile
$missing = @('POSTGRES_PASSWORD', 'APP_DB_PASSWORD', 'TESTS_DB_PASSWORD', 'JWT_KEY') |
    Where-Object { [string]::IsNullOrWhiteSpace($envValues[$_]) }
if ($missing) { Stop-WithError "Faltan valores en deploy/.env: $($missing -join ', ')." }
if ($envValues['JWT_KEY'].Length -lt 32) { Stop-WithError 'JWT_KEY de deploy/.env debe tener al menos 32 caracteres.' }

$FrontendPort = if ($envValues['FRONTEND_PORT']) { $envValues['FRONTEND_PORT'] } else { '8080' }
$MailpitPort = if ($envValues['MAILPIT_PORT']) { $envValues['MAILPIT_PORT'] } else { '8025' }
$FrontendUrl = "http://localhost:$FrontendPort"

# --- Build ----------------------------------------------------------------------------------------

if ($SinBuild) {
    Write-Step 'Sin build: se usan las imágenes ya construidas'
} else {
    Write-Step 'Construyendo backend y frontend (la primera vez tarda varios minutos)'
    if ((Invoke-Native { docker @ComposeArgs build migrator api frontend }) -ne 0) {
        Stop-WithError 'Falló el build. Revisar la salida de arriba (sin internet: usar -SinBuild con imágenes ya construidas).'
    }
    Write-Ok 'Imágenes construidas.'
}

# --- Contenedores ---------------------------------------------------------------------------------

Write-Step 'Levantando los contenedores (PostgreSQL → migraciones → API → frontend)'
$services = if ($ConObservabilidad) { @() } else { @('frontend', 'mailpit') }
# Sin --build: el build ya se hizo (o se pidió no hacerlo). up espera a que db-init y migrator terminen bien.
if ((Invoke-Native { docker @ComposeArgs up -d --remove-orphans @services }) -ne 0) {
    Write-Info 'Últimas líneas del migrador y de la API:'
    $null = Invoke-Native { docker @ComposeArgs logs --tail 30 migrator api }
    Stop-WithError 'No se pudieron levantar los contenedores.'
}
if (-not $ConObservabilidad) {
    # Docker Desktop vuelve a arrancar los contenedores que quedaron corriendo (restart: unless-stopped), también
    # Elastic si se usó -ConObservabilidad antes: pararlo para liberar la RAM
    $null = Invoke-Native { docker @ComposeArgs stop kibana apm-server elasticsearch } -Quiet
}

Write-Step 'Esperando a que la API responda'
# Sin sesión, /api/Auth/me responde 401: eso confirma que nginx y la API están arriba (502/504 = la API aún no).
$deadline = (Get-Date).AddMinutes(3)
while ((Get-HttpStatus "$FrontendUrl/api/Auth/me") -ne 401) {
    if ((Get-Date) -gt $deadline) {
        $null = Invoke-Native { docker @ComposeArgs logs --tail 40 api }
        Stop-WithError "La API no respondió en 3 minutos ($FrontendUrl)."
    }
    Start-Sleep -Seconds 2
}
Write-Ok 'API y frontend respondiendo.'

# --- Admin ----------------------------------------------------------------------------------------

function Invoke-Sql([string] $Query) {
    $output = & {
        $ErrorActionPreference = 'Continue'
        # La consulta por stdin (no como argumento: las comillas dobles de los identificadores no sobreviven al
        # paso por docker en Windows). Dentro del contenedor, postgres entra sin contraseña (socket local).
        $Query | docker @ComposeArgs exec -T postgres psql -U postgres -d parquesur -v ON_ERROR_STOP=1 -q -tA 2>&1
    }
    if ($LASTEXITCODE -ne 0) { Stop-WithError "Falló la consulta a PostgreSQL: $output" }
    return ($output | ForEach-Object { "$_".Trim() } | Where-Object { $_ }) -join "`n"
}

if ($AdminEmail) {
    Write-Step "Admin: $AdminEmail"
    # El email va dentro del SQL: no admitir comillas ni nada que no sea un email simple
    if ($AdminEmail -notmatch '^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$') { Stop-WithError 'Email inválido.' }
    $normalized = $AdminEmail.ToUpperInvariant()

    $exists = Invoke-Sql "SELECT COUNT(*) FROM ""Users"".""AspNetUsers"" WHERE ""NormalizedEmail"" = '$normalized' AND ""DeletedAt"" IS NULL;"
    if ($exists -eq '0') {
        if (-not $AdminPassword) {
            $secure = Read-Host 'Contraseña para el Admin nuevo (8+ caracteres, mayúscula, minúscula, dígito y símbolo)' -AsSecureString
            $AdminPassword = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
                [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
        }
        $body = @{
            firstName   = 'Administración'
            lastName    = 'Parque Sur'
            street      = 'Sede del club'
            streetNumber = 'S/N'
            city        = 'Buenos Aires'
            birthDate   = '1980-01-01'
            gender      = 'Male'
            email       = $AdminEmail
            phoneNumber = '+5491100000000'
            password    = $AdminPassword
            acceptPrivacyPolicy = $true
        } | ConvertTo-Json
        try {
            Invoke-RestMethod -Method Post -Uri "$FrontendUrl/api/Auth/register" -ContentType 'application/json; charset=utf-8' `
                -Body ([System.Text.Encoding]::UTF8.GetBytes($body)) | Out-Null
        } catch {
            $detail = $_.ErrorDetails.Message
            # PowerShell 5.1 no siempre completa ErrorDetails: leer el ProblemDetails de la respuesta
            if (-not $detail -and $_.Exception.Response) {
                try {
                    $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                    $detail = $reader.ReadToEnd()
                } catch { }
            }
            Stop-WithError "No se pudo registrar al Admin: $(if ($detail) { $detail } else { $_.Exception.Message })"
        }
        Write-Ok 'Usuario registrado (nombre "Administración Parque Sur"; se puede cambiar en Mi perfil).'
    } else {
        Write-Ok 'El usuario ya existe.'
    }

    # IdentitySeeder crea los roles al arrancar la API: ya respondió, así que el rol existe
    $assigned = Invoke-Sql @"
INSERT INTO "Users"."AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id"
FROM "Users"."AspNetUsers" u, "Users"."AspNetRoles" r
WHERE u."NormalizedEmail" = '$normalized' AND u."DeletedAt" IS NULL AND r."NormalizedName" = 'ADMIN'
ON CONFLICT DO NOTHING;
SELECT COUNT(*)
FROM "Users"."AspNetUserRoles" ur
JOIN "Users"."AspNetUsers" u ON u."Id" = ur."UserId"
JOIN "Users"."AspNetRoles" r ON r."Id" = ur."RoleId"
WHERE u."NormalizedEmail" = '$normalized' AND u."DeletedAt" IS NULL AND r."NormalizedName" = 'ADMIN';
"@
    if ($assigned -ne '1') { Stop-WithError 'No se pudo asignar el rol Admin.' }
    Write-Ok 'Tiene el rol Admin (si ya tenía la sesión abierta, cerrarla y volver a entrar).'
}

# --- Listo ----------------------------------------------------------------------------------------

Pop-Location
$elapsed = [int] ((Get-Date) - $StartedAt).TotalSeconds
Write-Host "`nParque Sur listo en $([math]::Floor($elapsed / 60)) min $($elapsed % 60) s." -ForegroundColor Green
Write-Host "  Aplicación:          $FrontendUrl"
Write-Host "  Emails (mailpit):    http://localhost:$MailpitPort"
if ($ConObservabilidad) { Write-Host '  Kibana:              http://localhost:5601 (tarda un poco más en arrancar)' }
Write-Host '  Detener:             .\deploy\demo.ps1 -Detener'

if (-not $SinNavegador) { Start-Process $FrontendUrl }

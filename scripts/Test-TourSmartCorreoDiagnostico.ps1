#requires -Version 5.1
<#
.SYNOPSIS
 Diagnostica API, Web y conectividad SMTP de TourSmart RD, solo lectura.
.DESCRIPTION
 No pide ni imprime credenciales ni envía correos. Deben estar iniciadas API y Web.
 El puerto SMTP accesible no prueba que Gmail haya aceptado credenciales o entregado mensajes.
#>
[CmdletBinding()]
param(
  [string]$ApiUrl = 'http://localhost:5290',
  [string]$WebUrl = 'http://localhost:5291',
  [string]$SmtpHost = 'smtp.gmail.com',
  [int]$SmtpPort = 587
)
$ErrorActionPreference = 'Stop'
$fallos = 0

function Revisar-Http([string]$nombre,[string]$url) {
  try {
    $r = Invoke-WebRequest -Uri $url -UseBasicParsing -Method Get -TimeoutSec 8 -MaximumRedirection 0
    if ([int]$r.StatusCode -eq 200) {
      Write-Host "[OK] $nombre HTTP 200" -ForegroundColor Green
    } else {
      Write-Host "[AVISO] $nombre responde HTTP $([int]$r.StatusCode)" -ForegroundColor Yellow
    }
  } catch {
    $script:fallos++
    Write-Host "[ERROR] No responde $nombre. Comprueba si el proceso esta levantado y su puerto." -ForegroundColor Red
  }
}
Write-Host 'TourSmart RD - diagnostico de correo (sin secretos)'
Revisar-Http 'API /api/Tours' ($ApiUrl.TrimEnd('/') + '/api/Tours')
Revisar-Http 'Web /' $WebUrl
try {
  $cliente = [System.Net.Sockets.TcpClient]::new()
  try {
    $tarea = $cliente.ConnectAsync($SmtpHost, $SmtpPort)
    if (-not $tarea.Wait(6000) -or -not $cliente.Connected) {
      Write-Host "[AVISO] No se pudo establecer conexion TCP con SMTP. Revisa red, DNS, firewall o puerto." -ForegroundColor Yellow
    } else {
      Write-Host "[OK] Puerto SMTP accesible (esto no verifica el envio ni la cuenta)." -ForegroundColor Green
    }
  } finally { $cliente.Dispose() }
} catch {
  Write-Host "[AVISO] No se pudo comprobar SMTP. Revisa red, DNS, firewall o puerto." -ForegroundColor Yellow
}
# Diagnostico de configuracion local SIN mostrar datos de usuario ni passwords.
# La configuracion de entorno puede sobrescribir User Secrets: resultado orientativo.
Write-Host ''
Write-Host 'Configuracion local de .NET User Secrets (solo estado de claves)'
try {
  $salida = @(dotnet user-secrets list --project .\AgenciaToursAPI.csproj 2>$null)
  if ($LASTEXITCODE -ne 0) {
    Write-Host '[AVISO] No se pudo consultar User Secrets; revisa el proyecto y el SDK .NET.' -ForegroundColor Yellow
  } else {
    $secretos = @{}
    foreach ($linea in $salida) {
      $pos = $linea.IndexOf('=')
      if ($pos -lt 1) { continue }
      $clave = $linea.Substring(0,$pos).Trim()
      $valor = $linea.Substring($pos+1).Trim()
      $secretos[$clave] = $valor
    }
    foreach ($key in @(
      'Notifications:SmtpHost','Notifications:SmtpPort','Notifications:SmtpUser',
      'Notifications:SmtpPassword','Notifications:FromEmail',
      'EmailVerification:Enabled','EmailVerification:PublicBaseUrl',
      'Recovery:PublicBaseUrl'
    )) {
      $presente = $secretos.ContainsKey($key) -and -not [string]::IsNullOrWhiteSpace($secretos[$key])
      if ($presente) {
        Write-Host "[OK] $key configurado (valor oculto)." -ForegroundColor Green
      } else {
        Write-Host "[AVISO] $key no aparece en User Secrets." -ForegroundColor Yellow
      }
    }
    $recuperacionPropia = @('Recovery:SmtpHost','Recovery:SmtpUser','Recovery:SmtpPassword','Recovery:FromEmail')
    $n = @($recuperacionPropia | Where-Object { $secretos.ContainsKey($_) -and -not [string]::IsNullOrWhiteSpace($secretos[$_]) }).Count
    if ($n -gt 0 -and $n -lt 4) {
      Write-Host '[AVISO] Recovery SMTP esta incompleto: el codigo recurre a Notifications si esta completo.' -ForegroundColor Yellow
    }
    if ($secretos.ContainsKey('Notifications:SmtpUser') -and $secretos.ContainsKey('Notifications:FromEmail') -and
      $secretos['Notifications:SmtpUser'] -ne $secretos['Notifications:FromEmail']) {
      Write-Host '[AVISO] SmtpUser y FromEmail son distintos: confirma que Gmail autorice ese remitente.' -ForegroundColor Yellow
    }
    if ($secretos.ContainsKey('EmailVerification:Enabled') -and $secretos['EmailVerification:Enabled'] -ne 'true') {
      Write-Host '[AVISO] EmailVerification:Enabled no esta en true.' -ForegroundColor Yellow
    }
  }
} catch {
  Write-Host '[AVISO] No se pudo analizar la configuracion local.' -ForegroundColor Yellow
}
Write-Host 'Revisa la terminal API para mensajes de SMTP/SQL sin compartir contrasenas o tokens.'
if ($fallos -gt 0) { exit 1 }
exit 0

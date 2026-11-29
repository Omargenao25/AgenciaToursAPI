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
Write-Host 'Revisa la terminal API para mensajes de SMTP/SQL sin compartir contrasenas o tokens.'
if ($fallos -gt 0) { exit 1 }
exit 0

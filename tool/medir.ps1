# Medición de rendimiento (docs/specs/rendimiento.md §3).
# Compila release, vuela el recorrido fijo con --medir mientras muestrea
# nvidia-smi, y escribe docs/perf/AAAA-MM-DD-<calidad>.md.
#
#   powershell -File tool/medir.ps1 [-Calidad alta|media|baja] [-SinCompilar]
#
# Abre el juego en pantalla ~2,5 min: preguntar antes al dueño.
param(
  [ValidateSet('alta', 'media', 'baja')] [string]$Calidad = 'alta',
  [switch]$SinCompilar
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$flutter = 'C:\tools\flutter\bin\flutter.bat'

if (-not $SinCompilar) {
  & $flutter build windows --release
  if ($LASTEXITCODE -ne 0) { throw 'Falló el build' }
}
$exe = Join-Path $root 'build\windows\x64\runner\Release\alas_del_reino.exe'
$work = Join-Path $env:TEMP 'alas_medir'
New-Item -ItemType Directory -Force $work | Out-Null
$json = Join-Path $work 'perf_medicion.json'
$csv = Join-Path $work 'gpu.csv'
Remove-Item $json, $csv -ErrorAction SilentlyContinue

$smi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
$sampler = $null
if ($smi) {
  $sampler = Start-Process -FilePath $smi.Source -PassThru -WindowStyle Hidden `
    -RedirectStandardOutput $csv -ArgumentList @(
      '--query-gpu=timestamp,utilization.gpu,clocks.gr,clocks.max.gr,memory.used,power.draw',
      '--format=csv,noheader,nounits', '-lms', '100')
} else {
  Write-Warning 'Sin nvidia-smi: el reporte no tendrá estimación de GPU.'
}

Write-Host "Midiendo (calidad $Calidad, ~2,5 min)..."
$game = Start-Process -FilePath $exe -WorkingDirectory $work -PassThru `
  -ArgumentList @('--medir', '--calidad', $Calidad)
$game.WaitForExit(300000) | Out-Null
if (-not $game.HasExited) { $game.Kill(); Write-Warning 'El juego no terminó en 5 min' }
if ($sampler -and -not $sampler.HasExited) { $sampler.Kill() }
if (-not (Test-Path $json)) { throw 'El juego no escribió perf_medicion.json' }

$fecha = Get-Date -Format 'yyyy-MM-dd'
$out = Join-Path $root "docs\perf\$fecha-$Calidad.md"
& 'C:\tools\flutter\bin\dart.bat' run tool/perf_report.dart $json $csv $out
Copy-Item $json (Join-Path $root "docs\perf\$fecha-$Calidad.json")

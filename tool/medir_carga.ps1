# Mide la carga del juego (rendimiento.md §3): cuánto tarda cada etapa y
# cuánto tiempo seguido Windows lo marca «No responde».
#
#   powershell -File tool/medir_carga.ps1 [-Precalentar 12] [-Veces 1] [-Calidad media]
#
# Abre el juego en pantalla hasta que carga: preguntar antes al dueño.
param([int]$Precalentar = 1, [int]$Veces = 1, [string]$Calidad = '')  # µs por tanda; -1 = de un golpe
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'build\windows\x64\runner\Release\alas_del_reino.exe'
$work = Join-Path $env:TEMP 'alas_medir'
New-Item -ItemType Directory -Force $work | Out-Null
for ($i = 0; $i -lt $Veces; $i++) {
  $json = Join-Path $work 'perf_carga.json'
  Remove-Item $json -ErrorAction SilentlyContinue
  $sw = [Diagnostics.Stopwatch]::StartNew()
  $p = Start-Process -FilePath $exe -WorkingDirectory $work -PassThru `
    -ArgumentList (@('--solo-carga', '--precalentar', "$Precalentar") +
      $(if ($Calidad) { @('--calidad', $Calidad) } else { @() }))
  $hung = 0.0; $worst = 0.0
  while (-not $p.HasExited -and $sw.Elapsed.TotalSeconds -lt 180) {
    Start-Sleep -Milliseconds 250
    $p.Refresh()
    if (-not $p.HasExited -and -not $p.Responding) {
      $hung += 0.25; if ($hung -gt $worst) { $worst = $hung }
    } else { $hung = 0 }
  }
  if (-not $p.HasExited) { $p.Kill() }
  $etapas = if (Test-Path $json) { Get-Content $json -Raw } else { '(sin datos)' }
  "calidad=$Calidad precalentar=$Precalentar total=$([math]::Round($sw.Elapsed.TotalSeconds,1))s " +
    "no_responde_max=${worst}s etapas=$etapas"
}

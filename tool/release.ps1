<#
.SYNOPSIS
  Arma y publica una versión de Worldloom para Windows (instalador +
  actualización desde el juego). Ver docs/specs/distribution.md §7.
  Copiado de Ecos del Tiempo (tool/release.ps1), sin Travesía.

.DESCRIPTION
  1. (sin -DryRun) Revisa: rama main, árbol git limpio (salvo
     density_field.dart, que nunca se sube), al día con origin/main, `gh`
     autenticado y que la etiqueta vX.Y.Z no exista.
  2. Escribe la versión en pubspec.yaml (`version: X.Y.Z+N`) y en
     lib/app/app_version.dart.
  3. flutter analyze + flutter test (salvo -SkipChecks).
  4. flutter build windows --release, y el caché de shaders: abre el
     juego recién armado una vez (`--solo-carga`, ~1 min) para que los
     shaders compilados vayan en data\shaders (rendimiento.md §7.0.2).
     Con -PantallaLock <archivo>, espera a que no exista y lo toma.
  5. Copia las DLL de Visual C++ a dist\runtime y compila
     installer\alas_del_reino.iss con Inno Setup 6.
  6. Escribe dist\AlasDelReino-Setup-X.Y.Z.exe.sha256.
  7. (sin -DryRun) Commit "chore(release): vX.Y.Z", push a origin main y
     `gh release create vX.Y.Z` con el instalador, el .sha256, las
     capturas (docs\release_shots\vX.Y.Z\*.png) y las notas.

  Las notas salen de docs\release_notes\vX.Y.Z.md (o de -NotesFile).

.EXAMPLE
  .\tool\release.ps1 -Version 0.1.0 -DryRun
  .\tool\release.ps1 -Version 0.1.0
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)]
  [string]$Version,
  [string]$NotesFile = '',
  [switch]$DryRun,
  [switch]$SkipChecks,
  [switch]$SkipShaderCache,
  [string]$PantallaLock = '',
  [string]$FlutterBin = 'C:\tools\flutter\bin'
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root
$Utf8NoBom = New-Object System.Text.UTF8Encoding $false
$Repo = 'KarmaBlank/alas-del-reino'
$GameTitle = 'Worldloom'
$SetupPrefix = 'AlasDelReino-Setup-'
# Nunca se sube (decisión del dueño): no cuenta como árbol sucio.
$NeverCommitted = 'lib/features/planet/domain/density_field.dart'

function Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Fail($msg) { Write-Host "ERROR: $msg" -ForegroundColor Red; exit 1 }
function Run($exe, [string[]]$argv) {
  & $exe @argv
  if ($LASTEXITCODE -ne 0) { Fail "$exe $($argv -join ' ') salió con código $LASTEXITCODE" }
}

# --- Versión ---------------------------------------------------------------
$semver = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$'
if ($Version.StartsWith('v')) { $Version = $Version.Substring(1) }
if ($Version -notmatch $semver) { Fail "Versión inválida '$Version' (formato X.Y.Z)" }
$Tag = "v$Version"
if (-not $NotesFile) { $NotesFile = "docs\release_notes\$Tag.md" }
if (-not (Test-Path $NotesFile)) { Fail "Faltan las notas del parche: $NotesFile (distribution.md §6)" }
$Notes = [IO.File]::ReadAllText((Resolve-Path $NotesFile), [Text.Encoding]::UTF8)

$env:Path = "$FlutterBin;$env:Path"
$Flutter = Join-Path $FlutterBin 'flutter.bat'
if (-not (Test-Path $Flutter)) { Fail "No encuentro Flutter en $FlutterBin" }

# --- Chequeos de publicación ----------------------------------------------
if (-not $DryRun) {
  Step 'Revisando git y gh'
  $branch = (git rev-parse --abbrev-ref HEAD).Trim()
  if ($branch -ne 'main') { Fail "Hay que publicar desde main (estás en '$branch')." }
  $dirty = git status --porcelain | Where-Object { $_ -notmatch [regex]::Escape($NeverCommitted) }
  if ($dirty) { Fail "El árbol git tiene cambios sin commit:`n$($dirty -join "`n")" }
  Run git @('fetch', 'origin', 'main', '--tags')
  $head = (git rev-parse HEAD).Trim()
  $remote = (git rev-parse origin/main).Trim()
  if ($head -ne $remote) { Fail 'main local no coincide con origin/main (haz push primero).' }
  # En PowerShell 5.1 el stderr de un comando nativo con Stop es fatal
  # (p. ej. el "release not found" esperado de gh): solo importa el código.
  $prevEap = $ErrorActionPreference
  $ErrorActionPreference = 'Continue'
  & gh auth status *> $null
  $authCode = $LASTEXITCODE
  & gh release view $Tag --repo $Repo *> $null
  $viewCode = $LASTEXITCODE
  $ErrorActionPreference = $prevEap
  if ($authCode -ne 0) { Fail 'gh no está autenticado: corre "gh auth login".' }
  if ($viewCode -eq 0) { Fail "El release $Tag ya existe en GitHub." }
  if (git tag --list $Tag) { Fail "La etiqueta $Tag ya existe." }
} else {
  Write-Host 'DRY RUN: se arma todo pero NO se hace commit, push ni release.' -ForegroundColor Yellow
}

# --- 1. Versión en pubspec y app_version.dart -----------------------------
Step "Versión $Version"
$pubspecPath = Join-Path $Root 'pubspec.yaml'
$pubspec = [IO.File]::ReadAllText($pubspecPath, [Text.Encoding]::UTF8)
$m = [regex]::Match($pubspec, '(?m)^version:[ \t]*([^\s+]+)(?:\+(\d+))?[ \t]*(?=\r?$)')
if (-not $m.Success) { Fail 'No encuentro la línea version: en pubspec.yaml' }
$oldVersion = $m.Groups[1].Value
$oldBuild = if ($m.Groups[2].Success) { [int]$m.Groups[2].Value } else { 0 }
$build = if ($oldVersion -eq $Version) { [math]::Max($oldBuild, 1) } else { $oldBuild + 1 }
$pubspec = $pubspec.Substring(0, $m.Index) + "version: $Version+$build" +
  $pubspec.Substring($m.Index + $m.Length)
[IO.File]::WriteAllText($pubspecPath, $pubspec, $Utf8NoBom)
$versionDart = @"
// GENERADO por tool/release.ps1: no editar a mano (``distribution.md`` §3).
// Tiene que coincidir con ``version:`` de pubspec.yaml (lo revisa una prueba).

/// Versión instalada del juego (``X.Y.Z``).
const String appVersion = '$Version';

"@
[IO.File]::WriteAllText((Join-Path $Root 'lib\app\app_version.dart'), $versionDart.Replace("`r`n", "`n"), $Utf8NoBom)
Write-Host "pubspec: $oldVersion+$oldBuild -> $Version+$build"

# --- 2. Análisis y pruebas -------------------------------------------------
if (-not $SkipChecks) {
  Step 'flutter analyze'
  Run $Flutter @('analyze')
  Step 'flutter test'
  Run $Flutter @('test')
}

# --- 3. Build release -------------------------------------------------------
Step 'flutter build windows --release'
# Solo la copia de la carpeta del build (la que bloquea el exe); el juego
# instalado puede estar abierto jugando.
$buildExe = Join-Path $Root 'build\windows\x64\runner\Release\alas_del_reino.exe'
Get-Process alas_del_reino -ErrorAction SilentlyContinue |
  Where-Object { $_.Path -eq $buildExe } |
  Stop-Process -Force
Run $Flutter @('build', 'windows', '--release',
  '--build-name', $Version, '--build-number', "$build")
$bundle = Join-Path $Root 'build\windows\x64\runner\Release'
if (-not (Test-Path (Join-Path $bundle 'alas_del_reino.exe'))) { Fail "No está el exe en $bundle" }

# --- 3b. Caché de shaders -----------------------------------------------------
# El juego compila ~50 s de shaders (D3DCompile) en cada PC; el caché
# armado acá hace que el primer arranque no compile en GPU que generen el
# mismo HLSL (rendimiento.md §7.0.2). Sin aciertos, compila como siempre.
$shaders = Join-Path $bundle 'data\shaders'
Remove-Item -Recurse -Force $shaders -ErrorAction SilentlyContinue
if (-not $SkipShaderCache) {
  Step 'Caché de shaders (abre el juego una vez, ~1 min)'
  if ($PantallaLock) {
    while ((Test-Path $PantallaLock) -or (Get-Process alas_del_reino -ErrorAction SilentlyContinue)) {
      Write-Host 'Espero: hay otro juego abierto o pantalla.lock tomado...'
      Start-Sleep -Seconds 10
    }
    "release.ps1 (caché de shaders) $(Get-Date -Format s)" | Set-Content $PantallaLock -Encoding utf8
  }
  try {
    $work = Join-Path $env:TEMP 'alas_release_shaders'
    New-Item -ItemType Directory -Force $work, $shaders | Out-Null
    Start-Process -FilePath $buildExe -WorkingDirectory $work -ArgumentList @(
      '--prueba', '--jugador', '9', '--solo-carga', '--cache-shaders-en', $shaders) | Out-Null
    # `--prueba` se relanza en un sandbox: espera al hijo (mismo exe).
    $deadline = (Get-Date).AddMinutes(10)
    $quiet = 0
    while ($quiet -lt 3) {
      Start-Sleep -Seconds 1
      $alive = Get-Process alas_del_reino -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $buildExe }
      if ($alive) { $quiet = 0 } else { $quiet++ }
      if ((Get-Date) -gt $deadline) {
        $alive | Stop-Process -Force
        Fail 'El juego no terminó de cargar en 10 min (caché de shaders).'
      }
    }
  } finally {
    if ($PantallaLock) { Remove-Item $PantallaLock -ErrorAction SilentlyContinue }
  }
  $n = @(Get-ChildItem $shaders -Filter *.bin).Count
  if ($n -lt 20) { Fail "El caché de shaders quedó con $n archivos (¿el juego no cargó?)." }
  Write-Host "$n shaders en $shaders"
}

# --- 4. DLL de Visual C++ ---------------------------------------------------
Step 'DLL de Visual C++ (junto al juego)'
$dist = Join-Path $Root 'dist'
$runtime = Join-Path $dist 'runtime'
New-Item -ItemType Directory -Force $runtime | Out-Null
Get-ChildItem $runtime -Filter *.dll -ErrorAction SilentlyContinue | Remove-Item -Force
$crt = Get-ChildItem -Directory -ErrorAction SilentlyContinue -Path @(
  "${env:ProgramFiles(x86)}\Microsoft Visual Studio\*\*\VC\Redist\MSVC\*\x64\Microsoft.VC14*.CRT",
  "$env:ProgramFiles\Microsoft Visual Studio\*\*\VC\Redist\MSVC\*\x64\Microsoft.VC14*.CRT"
) | Sort-Object { [version]($_.Parent.Parent.Name -replace '[^\d.]', '') } -Descending | Select-Object -First 1
if (-not $crt) { Fail 'No encuentro el redist de MSVC (VS 2022 Build Tools, VC\Redist\MSVC\...\x64\Microsoft.VC143.CRT).' }
foreach ($dll in 'msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll') {
  Copy-Item (Join-Path $crt.FullName $dll) $runtime -Force
}
Write-Host "Desde $($crt.FullName)"

# --- 5. Instalador ------------------------------------------------------------
Step 'Inno Setup'
$iscc = @(
  "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
  "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
  "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { Fail 'No encuentro ISCC.exe (Inno Setup 6).' }
Run $iscc @('/Q', "/DAppVersion=$Version", "/DAppVersionNumeric=$Version",
  "/DSourceDir=$bundle", "/DRuntimeDir=$runtime", "/DOutputDir=$dist",
  (Join-Path $Root 'installer\alas_del_reino.iss'))
$setupName = "$SetupPrefix$Version.exe"
$setup = Join-Path $dist $setupName
if (-not (Test-Path $setup)) { Fail "ISCC no generó $setup" }

# --- 6. SHA-256 ---------------------------------------------------------------
$hash = (Get-FileHash -Algorithm SHA256 $setup).Hash.ToLower()
$shaFile = "$setup.sha256"
[IO.File]::WriteAllText($shaFile, "$hash  $setupName`n", (New-Object System.Text.ASCIIEncoding))
$size = (Get-Item $setup).Length
Step 'Listo'
Write-Host ("Instalador: {0} ({1:N1} MB, {2:N0} bytes)" -f $setup, ($size / 1MB), $size)
Write-Host "SHA-256:    $hash"

if ($DryRun) {
  Write-Host "`nDRY RUN: no se publicó nada. Para publicar (desde main, árbol limpio):" -ForegroundColor Yellow
  Write-Host "  .\tool\release.ps1 -Version $Version"
  exit 0
}

# --- 7. Commit + push + release ---------------------------------------------
Step "Publicando $Tag"
Run git @('add', 'pubspec.yaml', 'lib/app/app_version.dart')
& git diff --cached --quiet
if ($LASTEXITCODE -ne 0) {
  Run git @('commit', '-m', "chore(release): $Tag`n`nCo-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>")
}
Run git @('push', 'origin', 'main')

# Capturas: docs\release_shots\vX.Y.Z\*.png, al final de las notas después
# de la marca que el juego recorta (<!-- capturas -->).
$shotAssets = @()
$shotMd = ''
$baseUrl = "https://github.com/$Repo/releases/download/$Tag"
$shotsDir = Join-Path $Root "docs\release_shots\$Tag"
if (Test-Path $shotsDir) {
  foreach ($p in (Get-ChildItem $shotsDir -Filter *.png | Sort-Object Name)) {
    $assetName = "captura-$($p.Name)"
    $copy = Join-Path $dist $assetName
    Copy-Item $p.FullName $copy -Force
    $shotAssets += $copy
    $label = ($p.BaseName -replace '^\d+[a-z]?_', '') -replace '_', ' '
    $shotMd += "![$label]($baseUrl/$assetName)`n"
  }
}
if ($shotMd) { $Notes = $Notes.TrimEnd() + "`n`n<!-- capturas -->`n## Capturas`n`n$shotMd" }
# Las notas van por archivo: PowerShell 5.1 rompe los argumentos con
# comillas dobles al pasarlos a un ejecutable.
$notesTmp = Join-Path ([IO.Path]::GetTempPath()) "alas-release-notes-$Tag.md"
[IO.File]::WriteAllText($notesTmp, $Notes, $Utf8NoBom)
Run gh (@('release', 'create', $Tag, $setup, $shaFile) + $shotAssets + @(
  '--repo', $Repo, '--target', 'main', '--title', "$GameTitle $Tag",
  '--notes-file', $notesTmp))
Remove-Item $notesTmp -ErrorAction SilentlyContinue
Write-Host "`nPublicado: https://github.com/$Repo/releases/tag/$Tag" -ForegroundColor Green

# ============================================================
# build-mac.ps1
# Compila RadioMaker + RMVoice + RMWave + RMCast para macOS (self-contained)
# desde macOS o Windows y empaqueta como .tar.gz.
#
# IMPORTANTE:
#   - Elegí el RID según el Mac de prueba:
#       osx-arm64  → Mac con Apple Silicon (M1/M2/M3/M4)
#       osx-x64    → Mac Intel
#   - Las librerías nativas de BASS para macOS (.dylib) deben
#     estar en: RadioMaker\src\RadioMaker.UI\runtimes\<rid>\native\
#     Descargalas de: https://www.un4seen.com
#   - Los binarios NO quedan firmados desde Windows. En el Mac
#     hay que correr "first-run.sh" una vez antes de ejecutar.
#
# Uso:
#   1. Copiá este archivo al directorio que contiene RadioMaker, RMVoice, RMWave y RMCast
#   2. Abrí PowerShell en ese directorio
#   3. Ejecutá:  .\build-mac.ps1
# ============================================================

param(
    [string]$Vst3BridgeDirectory,
    [ValidateSet('osx-arm64', 'osx-x64')]
    [string]$RuntimeIdentifier
)

$ErrorActionPreference = "Stop"

# --- Configuración ---
$rid = if ($RuntimeIdentifier) { $RuntimeIdentifier }
    elseif ($IsMacOS -and [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'X64') { 'osx-x64' }
    else { 'osx-arm64' }

$root          = $PSScriptRoot
$rmDeep        = Join-Path $root "RadioMaker"
$rmVoice       = Join-Path $root "RMVoice"
$rmWave        = Join-Path $root "RMWave"
$publishRoot   = Join-Path $root "publish"
$outputFolder  = "RadioMaker-mac-$($rid -replace 'osx-','')"
$radioMakerOut = Join-Path $publishRoot $outputFolder
$rmVoiceTemp   = Join-Path $publishRoot "RMVoice-temp-$rid"
$rmWaveTemp    = Join-Path $publishRoot "RMWave-temp-$rid"

$config = "Release"

# --- Intro y Validaciones previas ---
Write-Host "*************************************************" -ForegroundColor Yellow
Write-Host "***     RADIOMAKER + Addons Compiler SHELL    ***" -ForegroundColor Yellow
Write-Host "*** Copyright (c) 2026 Christian A. Del Monte ***" -ForegroundColor Yellow
Write-Host "***  creadig@gmail.com / creadig@hotmail.com  ***" -ForegroundColor Yellow
Write-Host "*************************************************" -ForegroundColor Yellow
Write-Host "============= Validación de entorno =============" -ForegroundColor Cyan
Write-Host "Runtime Identifier: $rid"

$csprojRadioMaker = Join-Path $rmDeep "src\RadioMaker.UI\RadioMaker.UI.csproj"
$csprojRmVoice    = Join-Path $rmVoice "src\RMVoice.UI\RMVoice.UI.csproj"
$csprojRmWave     = Join-Path $rmWave "src\RMWave.UI\RMWave.UI.csproj"
$csprojRmCast     = Join-Path $root "RMCast/src/RMCast.UI/RMCast.UI.csproj"

if (-not (Test-Path $csprojRadioMaker)) { throw "No se encuentra: $csprojRadioMaker" }
if (-not (Test-Path $csprojRmVoice))    { throw "No se encuentra: $csprojRmVoice" }
if (-not (Test-Path $csprojRmWave))     { throw "No se encuentra: $csprojRmWave" }
if (-not (Test-Path $csprojRmCast))     { throw "No se encuentra: $csprojRmCast" }

# Verificar BASS macOS
$bassDir = Join-Path $rmDeep "src\RadioMaker.UI\runtimes\$rid\native"
if (-not (Test-Path $bassDir) -or -not (Test-Path (Join-Path $bassDir "libbass.dylib"))) {
    Write-Host "`nADVERTENCIA: no encontré '$bassDir\libbass.dylib'" -ForegroundColor Yellow
    Write-Host "Sin librerías nativas de BASS para macOS, el build compila pero falla al ejecutarse." -ForegroundColor Yellow
    Write-Host "Descargá el zip de macOS de https://www.un4seen.com y copiá los .dylib a:" -ForegroundColor Yellow
    Write-Host "  $bassDir" -ForegroundColor Yellow
    $continue = Read-Host "`n¿Continuar de todos modos? (s/n)"
    if ($continue -ne "s") { exit 1 }
}

. (Join-Path $rmDeep 'native/vst3/publish-bridge.ps1')
. (Join-Path $root 'distribution/verify-rmcast.ps1')
$rmCastRequiredFiles = Get-RMCastPackageFiles -RuntimeIdentifier $rid
$vst3Bridge = Resolve-RadioMakerVst3Bridge -RuntimeIdentifier $rid -Directory $Vst3BridgeDirectory -Optional
$vst3PublishDirectory = if ($vst3Bridge) {
    Write-Host "Puente VST3: $($vst3Bridge.Directory)"
    $vst3Bridge.Directory
} else { '' }

# --- Limpieza de publicaciones previas para este RID ---
if (Test-Path $radioMakerOut) { Remove-Item -Recurse -Force $radioMakerOut }
if (Test-Path $rmVoiceTemp)   { Remove-Item -Recurse -Force $rmVoiceTemp }
if (Test-Path $rmWaveTemp)    { Remove-Item -Recurse -Force $rmWaveTemp }
New-Item -ItemType Directory -Force -Path $publishRoot | Out-Null

# --- Helper: restore + publish con RID ---
function Publish-Project {
    param(
        [string]$Csproj,
        [string]$OutputDir,
        [string]$Label,
        [string[]]$AdditionalProperties = @()
    )

    # Limpiar obj/ y bin/ del proyecto para forzar regeneración de project.assets.json
    $projDir = Split-Path $Csproj -Parent
    $objDir  = Join-Path $projDir "obj"
    $binDir  = Join-Path $projDir "bin"

    if (Test-Path $objDir) {
        Write-Host "  [clean] borrando $objDir" -ForegroundColor DarkGray
        Remove-Item -Recurse -Force $objDir
    }
    if (Test-Path $binDir) {
        Remove-Item -Recurse -Force $binDir
    }

    Write-Host "`n  [restore] $Label -r $rid --force" -ForegroundColor DarkGray
    dotnet restore $Csproj -r $rid --force
    if ($LASTEXITCODE -ne 0) { throw "Fallo el restore de $Label" }

    Write-Host "  [publish] $Label -c $config -r $rid --self-contained" -ForegroundColor DarkGray
    dotnet publish $Csproj `
        -c $config -r $rid --self-contained true `
        -p:PublishSingleFile=false `
        --no-restore `
        -o $OutputDir @AdditionalProperties

    if ($LASTEXITCODE -ne 0) { throw "Fallo el publish de $Label" }
}

# --- 1. Publicar RadioMaker ---
Write-Host "`n[1/8] Publicando RadioMaker ($rid, self-contained)..." -ForegroundColor Cyan
Publish-Project -Csproj $csprojRadioMaker -OutputDir $radioMakerOut -Label "RadioMaker" -AdditionalProperties @("-p:Vst3BridgeDirectory=$vst3PublishDirectory")
if ($vst3Bridge) { Assert-RadioMakerVst3Published -Bridge $vst3Bridge -OutputDirectory $radioMakerOut }

# --- 2. Publicar RMVoice ---
Write-Host "`n[2/8] Publicando RMVoice ($rid, self-contained)..." -ForegroundColor Cyan
Publish-Project -Csproj $csprojRmVoice -OutputDir $rmVoiceTemp -Label "RMVoice"

# --- 3. Publicar RMWave ---
Write-Host "`n[3/8] Publicando RMWave ($rid, self-contained)..." -ForegroundColor Cyan
Publish-Project -Csproj $csprojRmWave -OutputDir $rmWaveTemp -Label "RMWave"

# --- 4. Publicar RMCast ---
Write-Host "`n[4/8] Publicando RMCast ($rid, self-contained)..." -ForegroundColor Cyan
$addonsRmCast = Join-Path $radioMakerOut "Addons/RMCast"
Publish-Project -Csproj $csprojRmCast -OutputDir $addonsRmCast -Label "RMCast"
Assert-RMCastPublish -OutputDirectory $radioMakerOut -RequiredFiles $rmCastRequiredFiles

# --- 5. Reemplazar los Addons ---
Write-Host "`n[5/8] Reemplazando Addons con builds nativas para macOS..." -ForegroundColor Yellow

$addonsRmVoice = Join-Path $radioMakerOut "Addons\RMVoice"
$addonsRmWave  = Join-Path $radioMakerOut "Addons\RMWave"

if (Test-Path $addonsRmVoice) { Remove-Item -Recurse -Force $addonsRmVoice }
if (Test-Path $addonsRmWave)  { Remove-Item -Recurse -Force $addonsRmWave }

Copy-Item -Recurse -Force $rmVoiceTemp $addonsRmVoice
Copy-Item -Recurse -Force $rmWaveTemp  $addonsRmWave

Remove-Item -Recurse -Force $rmVoiceTemp
Remove-Item -Recurse -Force $rmWaveTemp

# --- 6. Verificación de binarios ---
Write-Host "`n[6/8] Verificando binarios..." -ForegroundColor Cyan

$exes = @(
    @{ Name = "RadioMaker"; Path = (Join-Path $radioMakerOut "RadioMaker") },
    @{ Name = "RMVoice";    Path = (Join-Path $addonsRmVoice "RMVoice") },
    @{ Name = "RMWave";     Path = (Join-Path $addonsRmWave "RMWave") },
    @{ Name = "RMCast";     Path = (Join-Path $addonsRmCast "RMCast") }
)

$allOk = $true
foreach ($exe in $exes) {
    if (Test-Path $exe.Path) {
        $size = [math]::Round((Get-Item $exe.Path).Length / 1MB, 2)
        Write-Host ("  OK    {0,-12} {1,7} MB" -f $exe.Name, $size) -ForegroundColor Green
    } else {
        Write-Host ("  FALTA {0,-12}" -f $exe.Name) -ForegroundColor Red
        $allOk = $false
    }
}

$libbassPath = Join-Path $radioMakerOut "runtimes\$rid\native\libbass.dylib"
if (Test-Path $libbassPath) {
    Write-Host "  OK    libbass.dylib presente en runtimes/" -ForegroundColor Green
} else {
    Write-Host "  FALTA libbass.dylib en runtimes/$rid/native/" -ForegroundColor Red
    $allOk = $false
}

# --- 7. Generar first-run.sh y run.sh ---
Write-Host "`n[7/8] Generando scripts de lanzamiento..." -ForegroundColor Cyan

# first-run.sh: chmod + codesign (ad-hoc). Ejecutar UNA VEZ en el Mac.
$firstRunPath = Join-Path $radioMakerOut "first-run.sh"
$firstRunLines = @(
    '#!/bin/bash'
    '# first-run.sh - Configuracion inicial en macOS'
    '#'
    '# Ejecutar UNA SOLA VEZ despues de extraer el tar.gz.'
    '# Hace:'
    '#   1. chmod +x sobre los 4 ejecutables'
    '#   2. codesign ad-hoc (obligatorio en Apple Silicon;'
    '#      recomendado en Intel para evitar advertencias de Gatekeeper)'
    '#   3. Limpia el atributo de cuarentena por las dudas'
    '#'
    '# Despues de correr esto, usar ./run.sh para lanzar la app.'
    'set -e'
    'DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"'
    'cd "$DIR"'
    ''
    'echo "== 1/3 Permisos de ejecucion =="'
    'chmod +x RadioMaker run.sh'
    '[ -f "Addons/RMVoice/RMVoice" ] && chmod +x Addons/RMVoice/RMVoice || true'
    '[ -f "Addons/RMWave/RMWave" ]   && chmod +x Addons/RMWave/RMWave   || true'
    '[ -f "Addons/RMCast/RMCast" ]   && chmod +x Addons/RMCast/RMCast   || true'
    ''
    'echo "== 2/3 Firma ad-hoc (codesign) =="'
    'if ! command -v codesign >/dev/null 2>&1; then'
    '    echo "  ERROR: codesign no disponible. Esto no es macOS?"'
    '    exit 1'
    'fi'
    'codesign --force --sign - RadioMaker'
    'if [ -f "libRadioMakerVst3.dylib" ]; then'
    '    codesign --force --sign - libRadioMakerVst3.dylib'
    'fi'
    '[ -f "Addons/RMVoice/RMVoice" ] && codesign --force --sign - Addons/RMVoice/RMVoice || true'
    '[ -f "Addons/RMWave/RMWave" ]   && codesign --force --sign - Addons/RMWave/RMWave   || true'
    '[ -f "Addons/RMCast/RMCast" ]   && codesign --force --sign - Addons/RMCast/RMCast   || true'
    'find runtimes -name "*.dylib" -exec codesign --force --sign - {} \; 2>/dev/null || true'
    'find Addons/RMCast/runtimes -name "*.dylib" -exec codesign --force --sign - {} \; 2>/dev/null || true'
    ''
    'echo "== 3/3 Limpieza de cuarentena =="'
    'xattr -d com.apple.quarantine RadioMaker 2>/dev/null || true'
    '[ -f "Addons/RMVoice/RMVoice" ] && xattr -d com.apple.quarantine Addons/RMVoice/RMVoice 2>/dev/null || true'
    '[ -f "Addons/RMWave/RMWave" ]   && xattr -d com.apple.quarantine Addons/RMWave/RMWave 2>/dev/null || true'
    '[ -f "Addons/RMCast/RMCast" ]   && xattr -d com.apple.quarantine Addons/RMCast/RMCast 2>/dev/null || true'
    ''
    'echo ""'
    'echo "=========================================="'
    'echo "  Configuracion completada."'
    'echo "  Ahora podes ejecutar:  ./run.sh"'
    'echo "=========================================="'
)
$firstRunContent = ($firstRunLines -join "`n") + "`n"
[System.IO.File]::WriteAllText($firstRunPath, $firstRunContent, (New-Object System.Text.UTF8Encoding $false))

# run.sh: lanzador normal (sin codesign).
$runShPath = Join-Path $radioMakerOut "run.sh"
$runShLines = @(
    '#!/bin/bash'
    '# Lanzador de RadioMaker para macOS.'
    'set -e'
    'DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"'
    'cd "$DIR"'
    './RadioMaker "$@"'
)
$runShContent = ($runShLines -join "`n") + "`n"
[System.IO.File]::WriteAllText($runShPath, $runShContent, (New-Object System.Text.UTF8Encoding $false))

Write-Host "  first-run.sh creado (ejecutar una vez en el Mac)" -ForegroundColor Green
Write-Host "  run.sh creado (lanzador normal)" -ForegroundColor Green

# 6b. Copiar README al publish
$readmeCandidates = @(
    (Join-Path $root "distribution\README-MAC.md"),
    (Join-Path $root "README-MAC.md")
)
$readmeCopied = $false
foreach ($candidate in $readmeCandidates) {
    if (Test-Path $candidate) {
        Copy-Item $candidate (Join-Path $radioMakerOut "README-MAC.md") -Force
        $readmeCopied = $true
        Write-Host "  README-MAC.md copiado" -ForegroundColor Green
        break
    }
}
if (-not $readmeCopied) {
    Write-Host "  ADVERTENCIA: no se encontró README-MAC.md (se omite)" -ForegroundColor Yellow
}
$englishReadme = Join-Path $root "distribution\README-MAC.en.md"
if (Test-Path $englishReadme) {
    Copy-Item $englishReadme (Join-Path $radioMakerOut "README-MAC.en.md") -Force
    Write-Host "  README-MAC.en.md copied" -ForegroundColor Green
}
$manualOut = Join-Path $radioMakerOut "docs"
New-Item -ItemType Directory -Path $manualOut -Force | Out-Null
Copy-Item (Join-Path $root "RadioMaker\docs\manual-usuario.md") (Join-Path $manualOut "manual-usuario.md") -Force
Copy-Item (Join-Path $root "RadioMaker\docs\user-manual.en.md") (Join-Path $manualOut "user-manual.en.md") -Force
$productVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $radioMakerOut 'RadioMaker.dll')).ProductVersion
if ($productVersion -notmatch '^\d+(\.\d+){3}$') { throw "No se pudo leer la versión de RadioMaker.dll para $rid." }
Set-Content -LiteralPath (Join-Path $radioMakerOut 'radiomaker-version.txt') -Value $productVersion -Encoding ascii -NoNewline

# --- 8. Empaquetar como .tar.gz ---
Write-Host "`n[8/8] Empaquetando como .tar.gz..." -ForegroundColor Cyan

$tarName = "RadioMaker-$productVersion-mac-$($rid.Substring(4)).tar.gz"
$tarPath = Join-Path $publishRoot $tarName
$tarSuccess = $false

$tarCommand = (Get-Command tar -CommandType Application | Select-Object -First 1).Source
if ($IsMacOS) {
    & chmod +x (Join-Path $radioMakerOut 'RadioMaker') (Join-Path $addonsRmVoice 'RMVoice') (Join-Path $addonsRmWave 'RMWave') (Join-Path $addonsRmCast 'RMCast') $firstRunPath $runShPath
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron preparar los permisos del paquete macOS.' }
} else {
    try {
        & $tarCommand --mode=0755 -czf $tarPath -C $publishRoot $outputFolder 2>$null
        $tarSuccess = $LASTEXITCODE -eq 0 -and (Test-Path -LiteralPath $tarPath -PathType Leaf)
    } catch { }
}

if (-not $tarSuccess) {
    & $tarCommand -czf $tarPath -C $publishRoot $outputFolder
    if ($LASTEXITCODE -eq 0) { $tarSuccess = $true }
}

if ($tarSuccess) {
    Assert-RMCastArchive -ArchivePath $tarPath -OutputFolder $outputFolder -RequiredFiles $rmCastRequiredFiles -TarCommand $tarCommand
    $tarSize = [math]::Round((Get-Item $tarPath).Length / 1MB, 1)
    Write-Host ("  Tamaño del tar.gz: {0} MB" -f $tarSize) -ForegroundColor Cyan
}

# --- Resumen final ---
Write-Host "`n=== Build completado ($rid) ===" -ForegroundColor Green
Write-Host "Carpeta: $radioMakerOut"
Write-Host "Tar.gz : $tarPath`n"

$totalSize = (Get-ChildItem -Recurse $radioMakerOut | Measure-Object -Property Length -Sum).Sum
Write-Host ("Tamaño descomprimido: {0:N0} MB" -f ($totalSize / 1MB)) -ForegroundColor Cyan

if ($allOk -and $tarSuccess) {
    Write-Host "`nTodo listo. Copiá el .tar.gz al pendrive." -ForegroundColor Green
    Write-Host ""
    Write-Host "Flujo en el Mac:" -ForegroundColor Green
    Write-Host "  tar -xzf $tarName" -ForegroundColor White
    Write-Host "  cd $outputFolder" -ForegroundColor White
    Write-Host "  bash first-run.sh      # SOLO LA PRIMERA VEZ" -ForegroundColor White
    Write-Host "  ./run.sh               # lanzar la app" -ForegroundColor White
} else {
    Write-Host "`nRevisá los errores de arriba." -ForegroundColor Red
    exit 1
}

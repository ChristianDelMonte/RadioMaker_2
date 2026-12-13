#Requires -Version 7.0

[CmdletBinding()]
param(
    [string]$Vst3BridgeDirectory,
    [string]$MakeNsisPath,
    [string]$PublishedDirectory
)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'Ejecutá este script en Windows.' }

$publishRoot = Join-Path $PSScriptRoot 'publish'
if (-not $MakeNsisPath) {
    $MakeNsisPath = (Get-Command makensis.exe -CommandType Application -ErrorAction SilentlyContinue |
        Select-Object -First 1).Source
    if (-not $MakeNsisPath) {
        $MakeNsisPath = @(${env:ProgramFiles(x86)}, $env:ProgramFiles) |
            ForEach-Object { Join-Path $_ 'NSIS/makensis.exe' } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
            Select-Object -First 1
    }
}
if ($MakeNsisPath -and (Test-Path -LiteralPath $MakeNsisPath -PathType Container)) {
    $MakeNsisPath = @('makensis.exe', 'Bin/makensis.exe') |
        ForEach-Object { Join-Path $MakeNsisPath $_ } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
}
if (-not $MakeNsisPath -or -not (Test-Path -LiteralPath $MakeNsisPath -PathType Leaf)) {
    throw 'Instalá NSIS (https://nsis.sourceforge.io/Download) o indicá su carpeta o makensis.exe con -MakeNsisPath.'
}
$MakeNsisPath = (Resolve-Path -LiteralPath $MakeNsisPath).Path

if (-not $PublishedDirectory) {
    & (Join-Path $PSScriptRoot 'build-windows.ps1') -Vst3BridgeDirectory $Vst3BridgeDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación de RadioMaker para Windows.' }
    $PublishedDirectory = Join-Path $publishRoot 'RadioMaker-windows-x64'
} elseif ($Vst3BridgeDirectory) {
    throw '-Vst3BridgeDirectory se usa al publicar. El instalador toma los archivos de la publicación ya generada.'
}
$PublishedDirectory = (Resolve-Path -LiteralPath $PublishedDirectory).Path

. (Join-Path $PSScriptRoot 'distribution/verify-rmcast.ps1')
Assert-RMCastPublish -OutputDirectory $PublishedDirectory -RequiredFiles (Get-RMCastPackageFiles win-x64)
foreach ($path in @('RadioMaker.exe', 'RadioMaker.dll', 'RadioMaker.deps.json', 'RadioMaker.runtimeconfig.json',
        'coreclr.dll', 'runtimes/win-x64/native/bass.dll', 'runtimes/win-x64/native/bassmix.dll',
        'runtimes/win-x64/native/bass_fx.dll', 'Addons/RMVoice/RMVoice.exe', 'Addons/RMVoice/RMVoice.Core.dll',
        'Addons/RMWave/RMWave.exe', 'Addons/RMWave/RMWave.Core.dll')) {
    $file = Get-Item -LiteralPath (Join-Path $PublishedDirectory $path) -ErrorAction SilentlyContinue
    if (-not $file -or $file.PSIsContainer -or $file.Length -eq 0) {
        throw "La publicación de Windows está incompleta. Falta un archivo válido: $path"
    }
}
if (Test-Path -LiteralPath (Join-Path $PublishedDirectory 'RadioMakerVst3.dll') -PathType Leaf) {
    $license = Get-Item -LiteralPath (Join-Path $PublishedDirectory 'VST3-SDK-LICENSE.txt') -ErrorAction SilentlyContinue
    if (-not $license -or $license.PSIsContainer -or $license.Length -eq 0) {
        throw 'La publicación incluye el puente VST3. Falta su archivo VST3-SDK-LICENSE.txt.'
    }
}

$version = (Get-Item -LiteralPath (Join-Path $PublishedDirectory 'RadioMaker.dll')).VersionInfo
if ($version.ProductVersion -notmatch '^\d+(\.\d+){3}$' -or $version.FileVersion -notmatch '^\d+(\.\d+){3}$') {
    throw 'No se pudo leer una versión de Windows válida de RadioMaker.dll.'
}

# Generate exact removal commands so upgrades preserve files added by the operator.
$staging = New-Item -ItemType Directory -Path (Join-Path $publishRoot ".installer-$([guid]::NewGuid())") -Force
$uninstallList = Join-Path $staging.FullName 'uninstall.nsh'
$setupName = "RadioMaker-Setup-$($version.ProductVersion)-win-x64.exe"
$temporarySetup = Join-Path $staging.FullName $setupName
$setup = Join-Path $publishRoot $setupName
try {
    $entries = Get-ChildItem -LiteralPath $PublishedDirectory -Recurse -Force
    $removals = foreach ($entry in ($entries | Sort-Object { $_.FullName.Length } -Descending)) {
        $relative = [IO.Path]::GetRelativePath($PublishedDirectory, $entry.FullName).Replace('$', '$$')
        $command = if ($entry.PSIsContainer) { 'RMDir' } else { 'Delete' }
        '{0} "$INSTDIR\app\{1}"' -f $command, $relative
    }
    Set-Content -LiteralPath $uninstallList -Value $removals -Encoding utf8BOM

    & $MakeNsisPath /V3 /INPUTCHARSET UTF8 "/DPUBLISH_DIR=$PublishedDirectory" "/DSETUP_FILE=$temporarySetup" `
        "/DPRODUCT_VERSION=$($version.ProductVersion)" "/DFILE_VERSION=$($version.FileVersion)" `
        "/DUNINSTALL_LIST=$uninstallList" "/DPROJECT_LICENSE=$(Join-Path $PSScriptRoot 'LICENSE')" `
        "/DAPP_ICON=$(Join-Path $PSScriptRoot 'RadioMaker/src/RadioMaker.UI/Assets/app.ico')" `
        (Join-Path $PSScriptRoot 'distribution/windows/RadioMaker.nsi')
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $temporarySetup -PathType Leaf)) {
        throw 'NSIS no pudo generar el instalador.'
    }
    [IO.File]::Move($temporarySetup, $setup, $true)
    Write-Host "Instalador listo: $setup" -ForegroundColor Green
} finally {
    foreach ($path in $uninstallList, $temporarySetup) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path }
    }
    [IO.Directory]::Delete($staging.FullName)
}

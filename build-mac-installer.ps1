#Requires -Version 7.0

[CmdletBinding()]
param(
    [ValidateSet('osx-x64', 'osx-arm64')]
    [string]$RuntimeIdentifier,
    [string]$Vst3BridgeDirectory,
    [string]$PublishedDirectory,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'publish')
)

$ErrorActionPreference = 'Stop'

if ($PublishedDirectory -and $Vst3BridgeDirectory) {
    throw '-Vst3BridgeDirectory se usa al publicar. El DMG toma el puente de la publicación ya generada.'
}
if (-not $RuntimeIdentifier -and ($PublishedDirectory -or $Vst3BridgeDirectory)) {
    throw 'Indicá -RuntimeIdentifier al pasar una carpeta de publicación o de puente VST3 para una arquitectura.'
}

$targets = if ($RuntimeIdentifier) { $RuntimeIdentifier } else { @('osx-x64', 'osx-arm64') }
$publisher = Join-Path $PSScriptRoot 'build-mac.ps1'
$packager = Join-Path $PSScriptRoot 'distribution/macos/create-dmg.sh'
foreach ($rid in $targets) {
    $source = $PublishedDirectory
    if (-not $source) {
        & $publisher -RuntimeIdentifier $rid -Vst3BridgeDirectory $Vst3BridgeDirectory
        if ($LASTEXITCODE -ne 0) { throw "Falló la publicación de RadioMaker para $rid." }
        $source = Join-Path $PSScriptRoot "publish/RadioMaker-mac-$($rid.Substring(4))"
    }

    $source = (Resolve-Path -LiteralPath $source).Path
    $productVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $source 'RadioMaker.dll')).ProductVersion
    if (-not $productVersion) { throw "No se pudo leer la versión de RadioMaker.dll para $rid." }

    if (-not $IsMacOS) {
        Write-Host "Publicación lista para generar el DMG de $rid ($productVersion): $source" -ForegroundColor Green
        Write-Host 'En macOS, ejecutá distribution/macos/create-dmg.sh con esta publicación.'
        continue
    }

    & /bin/bash $packager $rid $source $productVersion $OutputDirectory
    if ($LASTEXITCODE -ne 0) { throw "No se pudo generar el DMG para $rid." }
}

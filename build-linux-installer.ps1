#Requires -Version 7.0

[CmdletBinding()]
param(
    [string]$Vst3BridgeDirectory,
    [string]$PublishedDirectory,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'publish')
)

$ErrorActionPreference = 'Stop'
$pythonCommands = if ($IsWindows) { @('python', 'python3') } else { @('python3', 'python') }
$python = Get-Command -Name $pythonCommands -CommandType Application -ErrorAction SilentlyContinue |
    Select-Object -First 1
if (-not $python) { throw 'Instalá Python 3 para generar el paquete DEB.' }

if (-not $PublishedDirectory) {
    & (Join-Path $PSScriptRoot 'build-linux.ps1') -Vst3BridgeDirectory $Vst3BridgeDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación de RadioMaker para Linux x64.' }
    $PublishedDirectory = Join-Path $PSScriptRoot 'publish/RadioMaker-linux'
} elseif ($Vst3BridgeDirectory) {
    throw '-Vst3BridgeDirectory se usa al publicar. El DEB toma el puente de la publicación ya generada.'
}
$PublishedDirectory = (Resolve-Path -LiteralPath $PublishedDirectory).Path
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $PublishedDirectory 'RadioMaker.dll')).ProductVersion
if (-not $version) { throw 'No se pudo leer la versión de RadioMaker.dll.' }

& $python.Source (Join-Path $PSScriptRoot 'distribution/linux/create-deb.py') $PublishedDirectory $version $OutputDirectory
if ($LASTEXITCODE -ne 0) { throw 'No se pudo generar el paquete para Debian.' }

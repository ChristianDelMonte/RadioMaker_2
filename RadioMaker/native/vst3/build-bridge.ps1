#Requires -Version 7.0

[CmdletBinding()]
param(
    [string]$Vst3SdkRoot = $env:VST3_SDK_ROOT,
    [ValidateSet('win-x64', 'linux-x64', 'osx-x64', 'osx-arm64')]
    [string]$RuntimeIdentifier,
    [switch]$Publish
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'publish-bridge.ps1')

$architecture = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture
if ($IsWindows) {
    $supportedRids = @('win-x64')
    $publisher = 'build-windows.ps1'
} elseif ($IsLinux -and $architecture -eq 'X64') {
    $supportedRids = @('linux-x64')
    $publisher = 'build-linux.ps1'
} elseif ($IsMacOS) {
    $hostRid = if ($architecture -eq 'Arm64') { 'osx-arm64' } else { 'osx-x64' }
    $supportedRids = @($hostRid, $(if ($hostRid -eq 'osx-arm64') { 'osx-x64' } else { 'osx-arm64' }))
    $publisher = 'build-mac.ps1'
} else {
    throw "Este sistema ($architecture) no tiene un destino configurado para el puente VST3."
}

if (-not $RuntimeIdentifier) { $RuntimeIdentifier = $supportedRids[0] }
if ($RuntimeIdentifier -notin $supportedRids) {
    throw "El puente $RuntimeIdentifier se compila en su plataforma de destino. En este equipo se puede compilar: $($supportedRids -join ', ')."
}

if (-not $Vst3SdkRoot -or -not (Test-Path -LiteralPath $Vst3SdkRoot -PathType Container)) {
    throw 'Indicá con -Vst3SdkRoot la carpeta del SDK de Steinberg clonado con sus submódulos.'
}
$sdk = (Resolve-Path -LiteralPath $Vst3SdkRoot).Path
foreach ($file in 'CMakeLists.txt', 'LICENSE.txt', 'pluginterfaces/vst/ivstaudioprocessor.h',
    'public.sdk/source/vst/hosting/module.h', 'base/source/fobject.h') {
    if (-not (Test-Path -LiteralPath (Join-Path $sdk $file) -PathType Leaf)) {
        throw "El SDK VST3 está incompleto: falta $file. Revisá que sus submódulos estén inicializados."
    }
}

$cmakePath = (Get-Command cmake -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
$platformArgs = @()
if ($IsWindows) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    if (-not (Test-Path -LiteralPath $vswhere -PathType Leaf)) {
        throw 'Instalá Visual Studio o Build Tools con el desarrollo de escritorio con C++.'
    }
    $instances = & $vswhere -latest -products '*' -version '[17.0,19.0)' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -format json
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo consultar la instalación de Visual Studio.' }
    $visualStudio = ($instances | ConvertFrom-Json) | Select-Object -First 1
    if (-not $visualStudio) { throw 'Se requiere Visual Studio 2022 o 2026 con las herramientas C++ para x64.' }

    $bundledCMake = Join-Path $visualStudio.installationPath 'Common7/IDE/CommonExtensions/Microsoft/CMake/CMake/bin/cmake.exe'
    if (-not $cmakePath -and (Test-Path -LiteralPath $bundledCMake -PathType Leaf)) { $cmakePath = $bundledCMake }
    $ninjaPath = Join-Path $visualStudio.installationPath 'Common7/IDE/CommonExtensions/Microsoft/CMake/Ninja/ninja.exe'
    if (-not (Test-Path -LiteralPath $ninjaPath -PathType Leaf)) {
        $ninjaPath = (Get-Command ninja -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    }
    if (-not $ninjaPath) { throw 'Se requiere Ninja en PATH o el componente de CMake de Visual Studio.' }

    $devShell = Join-Path $visualStudio.installationPath 'Common7/Tools/Microsoft.VisualStudio.DevShell.dll'
    Import-Module $devShell
    Enter-VsDevShell -VsInstallPath $visualStudio.installationPath -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64' | Out-Null
    $platformArgs = @('-G', 'Ninja', "-DCMAKE_MAKE_PROGRAM=$ninjaPath")
} elseif ($IsMacOS) {
    $targetArchitecture = if ($RuntimeIdentifier -eq 'osx-arm64') { 'arm64' } else { 'x86_64' }
    $platformArgs = @("-DCMAKE_OSX_ARCHITECTURES=$targetArchitecture", '-DCMAKE_OSX_DEPLOYMENT_TARGET=11.0')
}
if (-not $cmakePath) { throw 'Se requiere CMake 3.25 o posterior disponible en PATH.' }

$targetDirectory = Join-Path $PSScriptRoot "obj/bridge-$RuntimeIdentifier"
$buildDirectory = Join-Path $targetDirectory 'build'
$installDirectory = Join-Path $targetDirectory 'installed'
Write-Host "Compilando puente VST3 para $RuntimeIdentifier"
& $cmakePath -S $PSScriptRoot -B $buildDirectory "-DVST3_SDK_ROOT=$sdk" -DCMAKE_BUILD_TYPE=Release @platformArgs
if ($LASTEXITCODE -ne 0) { throw 'Falló la configuración de CMake.' }
& $cmakePath --build $buildDirectory --config Release --target RadioMakerVst3 --parallel
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del puente VST3.' }
& $cmakePath --install $buildDirectory --config Release --prefix $installDirectory
if ($LASTEXITCODE -ne 0) { throw 'Falló la instalación del puente VST3.' }

$bridge = Resolve-RadioMakerVst3Bridge -RuntimeIdentifier $RuntimeIdentifier -Directory $installDirectory
Write-Host "Puente y aviso de licencia instalados en $($bridge.Directory)"
if ($Publish) {
    $root = Join-Path $PSScriptRoot '../../..'
    $publishParameters = @{ Vst3BridgeDirectory = $bridge.Directory }
    if ($IsMacOS) { $publishParameters.RuntimeIdentifier = $RuntimeIdentifier }
    & (Join-Path $root $publisher) @publishParameters
    if ($LASTEXITCODE -ne 0) { throw "Falló la publicación de RadioMaker para $RuntimeIdentifier." }
}

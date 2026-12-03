function Resolve-RadioMakerVst3Bridge {
    param(
        [Parameter(Mandatory)][string]$RuntimeIdentifier,
        [string]$Directory,
        [switch]$Optional
    )

    $library = switch -Wildcard ($RuntimeIdentifier) {
        'win-*'   { 'RadioMakerVst3.dll' }
        'linux-*' { 'libRadioMakerVst3.so' }
        'osx-*'   { 'libRadioMakerVst3.dylib' }
        default   { throw "Plataforma VST3 no implementada: $RuntimeIdentifier" }
    }
    $files = @($library, 'VST3-SDK-LICENSE.txt')
    $candidates = if ($Directory) {
        @($Directory)
    } else {
        @(Join-Path $PSScriptRoot "obj/bridge-$RuntimeIdentifier/installed")
        if ($RuntimeIdentifier -eq 'win-x64') {
            Join-Path $PSScriptRoot 'obj/windows-ninja/installed'
        }
    }

    foreach ($candidate in $candidates) {
        $missing = @($files | Where-Object { -not (Test-Path -LiteralPath (Join-Path $candidate $_) -PathType Leaf) })
        if ($missing.Count -eq 0) {
            return [pscustomobject]@{
                Directory = (Resolve-Path -LiteralPath $candidate).Path
                Files = $files
            }
        }
    }
    $message = "Faltan $library o VST3-SDK-LICENSE.txt para $RuntimeIdentifier."
    if ($Optional) {
        Write-Warning "$message Se publicará RadioMaker sin VST3."
        return
    }
    throw "$message Instalá el puente de esa plataforma con CMake o indicá su ubicación con -Vst3BridgeDirectory."
}

function Assert-RadioMakerVst3Published {
    param(
        [Parameter(Mandatory)]$Bridge,
        [Parameter(Mandatory)][string]$OutputDirectory
    )

    foreach ($file in $Bridge.Files) {
        $expected = Get-FileHash -LiteralPath (Join-Path $Bridge.Directory $file)
        $publishedPath = Join-Path $OutputDirectory $file
        if (-not (Test-Path -LiteralPath $publishedPath -PathType Leaf) -or
            (Get-FileHash -LiteralPath $publishedPath).Hash -ne $expected.Hash) {
            throw "El Release no contiene el archivo VST3 esperado: $publishedPath"
        }
        Write-Host "  OK    $file incluido" -ForegroundColor Green
    }
}

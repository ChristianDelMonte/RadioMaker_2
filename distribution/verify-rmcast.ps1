function Get-RMCastPackageFiles {
    param([Parameter(Mandatory)][string]$RuntimeIdentifier)

    switch -Wildcard ($RuntimeIdentifier) {
        'win-*' {
            $executable = 'RMCast.exe'
            $nativeNames = @('bass.dll', 'bassenc.dll', 'bassenc_mp3.dll')
        }
        'linux-*' {
            $executable = 'RMCast'
            $nativeNames = @('libbass.so', 'libbassenc.so', 'libbassenc_mp3.so')
        }
        'osx-*' {
            $executable = 'RMCast'
            $nativeNames = @('libbass.dylib', 'libbassenc.dylib', 'libbassenc_mp3.dylib')
        }
        default { throw "Plataforma de RMCast no reconocida: $RuntimeIdentifier" }
    }

    "Addons/RMCast/$executable"
    foreach ($file in @('RMCast.dll', 'RMCast.deps.json', 'RMCast.runtimeconfig.json',
            'RMCast.Core.dll', 'ManagedBass.dll', 'ManagedBass.Enc.dll')) {
        "Addons/RMCast/$file"
    }
    foreach ($file in $nativeNames) {
        "Addons/RMCast/runtimes/$RuntimeIdentifier/native/$file"
    }
}

function Assert-RMCastPublish {
    param(
        [Parameter(Mandatory)][string]$OutputDirectory,
        [Parameter(Mandatory)][string[]]$RequiredFiles
    )

    foreach ($file in $RequiredFiles) {
        $item = Get-Item -LiteralPath (Join-Path $OutputDirectory $file) -ErrorAction SilentlyContinue
        if ($null -eq $item -or $item.PSIsContainer -or $item.Length -eq 0) {
            throw "La publicación de RMCast está incompleta. Falta un archivo válido: $file"
        }
    }
}

function Assert-RMCastArchive {
    param(
        [Parameter(Mandatory)][string]$ArchivePath,
        [Parameter(Mandatory)][string]$OutputFolder,
        [Parameter(Mandatory)][string[]]$RequiredFiles,
        [string]$TarCommand
    )

    if ($TarCommand) {
        $entries = & $TarCommand -tzf $ArchivePath
        if ($LASTEXITCODE -ne 0) { throw "No se pudo leer el paquete: $ArchivePath" }
    } else {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead($ArchivePath)
        try { $entries = $zip.Entries.FullName }
        finally { $zip.Dispose() }
    }

    $paths = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($entry in $entries) { [void]$paths.Add($entry.Replace('\', '/')) }
    foreach ($file in $RequiredFiles) {
        if (-not $paths.Contains("$OutputFolder/$file")) {
            throw "El paquete quedó incompleto. Falta $file en $ArchivePath"
        }
    }
    Write-Host "  RMCast y sus bibliotecas verificadas dentro del paquete." -ForegroundColor Green
}

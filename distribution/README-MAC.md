# RadioMaker — Instalación en macOS

[English version](README-MAC.en.md)

Compatible con macOS 12 o superior. El paquete incluye .NET, RMVoice, RMWave y RMCast.
Las bibliotecas de exportación de logs a PDF requieren macOS 14 o superior.

## Instalar desde el DMG

1. Elegí `RadioMaker-<versión>-mac-arm64.dmg` para Apple Silicon o `RadioMaker-<versión>-mac-x64.dmg` para Intel. Podés identificar tu equipo en **Apple → Acerca de esta Mac**.
2. Abrí el DMG, arrastrá **RadioMaker.app** a **Aplicaciones** y expulsá la imagen.
3. Abrí **RadioMaker** desde **Aplicaciones**. Los complementos están en el menú **Complementos** de RadioMaker.

El paquete lleva firma ad hoc. Si macOS impide el primer arranque porque no puede verificar al desarrollador, usá **Configuración del Sistema → Privacidad y seguridad → Abrir de todos modos** para autorizar esa copia. En macOS 12, buscá la opción en **Preferencias del Sistema → Seguridad y privacidad → General**. [Ayuda de Apple](https://support.apple.com/es-es/102445)

Para actualizar, cerrá RadioMaker y sus complementos antes de reemplazar `RadioMaker.app` en Aplicaciones. Para desinstalar, enviá esa app a la Papelera. Tus ajustes guardados y proyectos fuera de la app se conservan.

## Generar los DMG

Ejecutá estos comandos en macOS desde la raíz del repositorio, con PowerShell 7, las herramientas de línea de comandos de Xcode y el SDK de .NET.

```powershell
pwsh -File ./build-mac-installer.ps1
```

El comando genera un TAR.GZ y un DMG por arquitectura en `publish/`. Usá `-RuntimeIdentifier osx-x64` o `-RuntimeIdentifier osx-arm64` para limitarlo a un destino. Si ya tenés una publicación, combiná ese parámetro con `-PublishedDirectory` para generar solo el DMG. Ese modo precisa las herramientas de empaquetado. Podés usar `-OutputDirectory` para guardar los DMG en otra carpeta. El puente VST3 se incluye cuando la publicación también contiene su aviso de licencia.

Si la publicación ya está lista, también podés armar el DMG desde Terminal con las herramientas de macOS, sin PowerShell. Pasá la versión real de esa publicación:

```bash
bash ./distribution/macos/create-dmg.sh osx-arm64 ./publish/RadioMaker-mac-arm64 2.01.261209.2330 "$HOME/Downloads"
```

## Paquete portable

Si elegiste el `.tar.gz`, extraelo en una carpeta local. Desde esa carpeta, ejecutá `bash first-run.sh` una vez y luego `./run.sh` para iniciar RadioMaker.

## Si algo no funciona

- Para problemas de audio, verificá el dispositivo de salida en **Configuración del Sistema → Sonido**.
- Los logs se pueden consultar en `~/Library/Application Support/RadioMaker/log/` o `~/.config/RadioMaker/log/`, según el entorno.
- Para informar un problema, indicá la arquitectura, la versión de macOS y los mensajes del log. [Problemas en GitHub](https://github.com/ChristianDelMonte/RadioMaker_2/issues)

BASS es gratis para uso no comercial. Para uso comercial se aplican las condiciones de [Un4seen](https://www.un4seen.com/).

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

Ejecutá este comando desde la raíz del repositorio, con PowerShell 7 y el SDK de .NET:

```powershell
pwsh -File ./build-mac-installer.ps1
```

En Windows, el comando deja las dos carpetas publicadas y sus TAR.GZ en `publish/`. En macOS, también genera los dos DMG con las herramientas de línea de comandos de Xcode y macOS. Usá `-RuntimeIdentifier osx-x64` o `-RuntimeIdentifier osx-arm64` para elegir un solo destino. En macOS, podés combinar ese parámetro con `-PublishedDirectory` para empaquetar una publicación existente. El puente VST3 se incluye si está presente junto a su aviso de licencia.

Para terminar en la Mac una publicación preparada en Windows, abrí una Terminal en la raíz del repositorio y ejecutá lo siguiente. El empaquetador lee la versión de cada carpeta y escribe los DMG en Descargas:

```bash
bash ./distribution/macos/create-dmg.sh osx-x64 ./publish/RadioMaker-mac-x64 "" "$HOME/Downloads"
bash ./distribution/macos/create-dmg.sh osx-arm64 ./publish/RadioMaker-mac-arm64 "" "$HOME/Downloads"
```

## Paquete portable

Si elegiste el `.tar.gz`, extraelo en una carpeta local. Desde esa carpeta, ejecutá `bash first-run.sh` una vez y luego `./run.sh` para iniciar RadioMaker.

## Idioma y controles de reproducción

En el primer inicio, elegí **Español**, **English** o **Português (Brasil)**. Si cerrás el selector, RadioMaker usa el idioma del sistema cuando está disponible y, en los demás casos, inicia en inglés. Podés cambiarlo en **Configuración → Idioma de la interfaz**. RMVoice, RMWave y RMCast guardan su propia preferencia. Con la interfaz en portugués, la presentación y las locuciones predeterminadas de RMVoice se escuchan en español.

- En **Carts**, los botones se numeran desde el 1, empezando arriba a la izquierda. Arrastrá un audio sobre el **+** para asignarlo. La duración se muestra con letra más grande y al pasar el puntero aparece la ruta. Para quitar la asignación, pulsá la **X** de arriba a la derecha o hacé clic derecho y elegí **Limpiar botón**. Los botones vacíos no muestran ayuda emergente.
- Hacé clic derecho sobre el **VU Meter** del panel superior y elegí **Vista clásica** o **Vista centrada**. En la centrada, los canales parten del medio y crecen hacia la izquierda y la derecha, respectivamente. RadioMaker recuerda la vista elegida.

## Si algo no funciona

- Para problemas de audio, verificá el dispositivo de salida en **Configuración del Sistema → Sonido**.
- Los logs se pueden consultar en `~/Library/Application Support/RadioMaker/log/` o `~/.config/RadioMaker/log/`, según el entorno.
- Para informar un problema, indicá la arquitectura, la versión de macOS y los mensajes del log. [Problemas en GitHub](https://github.com/ChristianDelMonte/RadioMaker_2/issues)

BASS es gratis para uso no comercial. Para uso comercial se aplican las condiciones de [Un4seen](https://www.un4seen.com/).

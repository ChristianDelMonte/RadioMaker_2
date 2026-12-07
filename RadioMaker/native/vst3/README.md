# Plugins VST3 en RadioMaker

## VST3 de aire

Abrí **Configuración → Plugins → VST3 de aire**. La carpeta que muestra el panel es `RadioMaker/Plugins/VST3` dentro de los datos de usuario de la aplicación. Copiá allí los archivos o paquetes `.vst3` de tu plataforma. RadioMaker los verifica en segundo plano al arrancar. También podés usar **Volver a escanear** después de copiar un plugin.

Armá una cadena de hasta ocho efectos y elegí **Guardar y aplicar**. RadioMaker restaura esa selección al arrancar. La cadena se aplica a toda la mezcla estéreo que RadioMaker envía al dispositivo físico de Aire, incluidos otros buses que usen ese dispositivo.

Para editar un efecto que ya está en Aire, abrí **VST3** en la barra principal y elegilo en el menú. Si el plugin tiene editor propio, se abre directamente. Los plugins sin editor se ajustan desde la ventana de parámetros de RadioMaker. Los cambios llegan a Aire durante la reproducción y se guardan al cerrar el editor.

En Configuración, **Guardar y aplicar** se usa para cargar y ordenar la cadena. El botón **Parámetros…** abre el editor en vivo para un efecto aplicado o permite preparar los ajustes de un efecto que todavía no está en Aire.

El editor propio usa Windows, macOS o X11 en Linux según el plugin. En una sesión Wayland, un editor X11 requiere XWayland disponible. Si un editor existente falla al abrirse, la aplicación informa el error. Los efectos requieren una entrada y una salida estéreo.


Para compartir el procesamiento entre buses, seleccioná la misma salida física por nombre en todos ellos. La salida «Sistema predeterminado» puede tener una mezcla independiente aunque Windows o macOS la redirijan al mismo dispositivo.

El procesamiento añade aproximadamente 100 ms al audio del dispositivo, además de la latencia propia de los efectos. Si el proceso se detiene o no entrega un bloque a tiempo, RadioMaker usa el audio original alineado con ese retardo. El bypass también conserva ese retardo mientras la cadena está cargada. Para retirar la cadena del dispositivo, quitá todos los efectos y guardá.

## Compilar el puente

Ejecutá [build-bridge.ps1](build-bridge.ps1) en el sistema de destino, desde la raíz del repositorio. Necesitás PowerShell 7, CMake 3.25 o posterior y el SDK de Steinberg con sus submódulos.

- **Windows x64.** Instalá Visual Studio 2022 o 2026 o sus Build Tools con las herramientas de escritorio de C++. Usá el componente de CMake para C++ de Visual Studio o tené CMake y Ninja en `PATH`. El script prepara el entorno de compilación x64.
- **macOS.** Instalá las herramientas de línea de comandos de Xcode y tené CMake en `PATH`. Podés elegir Apple Silicon o Intel. El puente se compila con macOS 11 como destino mínimo.
- **Linux x64.** Instalá un compilador C++, Make, CMake y los paquetes de desarrollo de X11. En Debian y Ubuntu, estos incluyen `build-essential` y `libx11-dev`.

### Obtener el SDK

Desde la carpeta donde quieras guardarlo, cloná el SDK y guardá la ruta al checkout. También podés definir `VST3_SDK_ROOT` en el entorno y omitir el parámetro `-Vst3SdkRoot`. [SDK de Steinberg](https://github.com/steinbergmedia/vst3sdk/tree/v3.8.0_build_66)

```shell
git clone --branch v3.8.0_build_66 --recurse-submodules https://github.com/steinbergmedia/vst3sdk.git
```

### Compilar y publicar

```powershell
# Windows x64
pwsh -File ./RadioMaker/native/vst3/build-bridge.ps1 -Vst3SdkRoot "C:/SDK/vst3sdk" -RuntimeIdentifier win-x64 -Publish

# macOS Apple Silicon
pwsh -File ./RadioMaker/native/vst3/build-bridge.ps1 -Vst3SdkRoot "/ruta/vst3sdk" -RuntimeIdentifier osx-arm64 -Publish

# macOS Intel
pwsh -File ./RadioMaker/native/vst3/build-bridge.ps1 -Vst3SdkRoot "/ruta/vst3sdk" -RuntimeIdentifier osx-x64 -Publish

# Linux x64
pwsh -File ./RadioMaker/native/vst3/build-bridge.ps1 -Vst3SdkRoot "/ruta/vst3sdk" -RuntimeIdentifier linux-x64 -Publish
```

Si omitís `-RuntimeIdentifier`, el script elige un destino para el equipo actual. Si omitís `-Publish`, solo compila y coloca el puente y `VST3-SDK-LICENSE.txt` en `RadioMaker/native/vst3/obj/bridge-<rid>/installed`.

Con `-Publish`, también necesitás el SDK .NET y las bibliotecas BASS del destino. El script llama al empaquetador de RadioMaker, incluye RMVoice y RMWave y genera un ZIP en Windows o un `.tar.gz` en macOS y Linux dentro de `publish/`.

Para publicar RadioMaker cuando no tenés el puente, ejecutá directamente `build-windows.ps1`, `build-linux.ps1` o `build-mac.ps1`. Si falta el puente de ese destino o su aviso de licencia, el empaquetador avisa y genera el paquete completo de RadioMaker y sus complementos sin VST3.

Si ya compilaste el puente en el equipo de destino, podés copiar su carpeta `installed` al equipo de empaquetado y pasarla a `build-windows.ps1`, `build-linux.ps1` o `build-mac.ps1` con `-Vst3BridgeDirectory`. Para empaquetar para Intel usá `build-mac.ps1 -RuntimeIdentifier osx-x64` y pasale el puente de esa arquitectura.

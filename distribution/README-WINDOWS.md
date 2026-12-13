
# RadioMaker — Guía de ejecución en Windows

[English version](README-WINDOWS.en.md)

Versión: 2.01 · Plataformas: Windows 10 (build 1809+) / Windows 11
Arquitectura del paquete: x64

## Requisitos

- Windows 10 build 1809 o superior, o Windows 11
- No requiere .NET instalado (viene incluido)
- Espacio libre para el instalador y el paquete completo
- Dispositivo de audio configurado en Windows

## Instalación

1. Ejecutá `RadioMaker-Setup-<versión>-win-x64.exe` y elegí español o inglés para el instalador.
2. Al terminar, abrí **RadioMaker** desde el menú Inicio. RMVoice, RMWave y RMCast vienen incluidos.

Se instala para tu usuario en `%LOCALAPPDATA%\Programs\RadioMaker`. Para actualizar,
cerrá RadioMaker y los complementos y ejecutá el instalador nuevo. Para desinstalar,
usá **Configuración → Aplicaciones → RadioMaker → Desinstalar**. Tus ajustes y
proyectos se conservan.

**Versión portable.** Extraé el `.zip` completo a una carpeta local y abrí
`RadioMaker.exe` desde allí. Para quitarla, eliminá la carpeta que extrajiste.

### Generar el instalador desde el repositorio

Instalá [NSIS](https://nsis.sourceforge.io/Download) y ejecutá desde la raíz del repositorio:

```powershell
pwsh -File ./build-windows-installer.ps1
```

El comando compila una vez y deja el ZIP y el Setup en `publish/`. Para generar
solo el Setup desde una publicación existente, pasá su carpeta con `-PublishedDirectory`. Si usás una
copia portable de NSIS, pasá su carpeta o la ruta a `makensis.exe` con `-MakeNsisPath`.

## Sobre el primer arranque

Windows puede mostrar un aviso de **Windows SmartScreen**:

> "Windows protegió su PC — Microsoft Defender SmartScreen impidió que se
> iniciara una aplicación no reconocida."

Esto es esperado porque el ejecutable no está firmado con un certificado
comercial. Solución:

1. Click en **"Más información"**
2. Click en **"Ejecutar de todas formas"**

En futuras versiones firmadas con un certificado EV, este aviso desaparece.

## Idioma y controles de reproducción

En el primer inicio, elegí **Español**, **English** o **Português (Brasil)**. Si cerrás el selector, RadioMaker usa el idioma del sistema cuando está disponible y, en los demás casos, inicia en inglés. Podés cambiarlo en **Configuración → Idioma de la interfaz**. RMVoice, RMWave y RMCast guardan su propia preferencia. Con la interfaz en portugués, la presentación y las locuciones predeterminadas de RMVoice se escuchan en español.

- En **Carts**, los botones se numeran desde el 1, empezando arriba a la izquierda. Arrastrá un audio sobre el **+** para asignarlo. La duración se muestra con letra más grande y al pasar el puntero aparece la ruta. Para quitar la asignación, pulsá la **X** de arriba a la derecha o hacé clic derecho y elegí **Limpiar botón**. Los botones vacíos no muestran ayuda emergente.
- Hacé clic derecho sobre el **VU Meter** del panel superior y elegí **Vista clásica** o **Vista centrada**. En la centrada, los canales parten del medio y crecen hacia la izquierda y la derecha, respectivamente. RadioMaker recuerda la vista elegida.

## Estructura esperada del paquete

RadioMaker-windows-x64/
├── RadioMaker.exe ← ejecutable principal
├── runtimes/
│ └── win-x64/
│ └── native/
│ ├── bass.dll
│ ├── bassmix.dll
│ └── bass_fx.dll
├── Addons/
│ ├── RMVoice/RMVoice.exe
│ ├── RMWave/RMWave.exe
│ └── RMCast/RMCast.exe
└── README-WINDOWS.md ← este archivo

## Si algo no funciona

### La app no arranca o se cierra al inicio

Revisá el log en:
`%APPDATA%\RadioMaker\log\`

Ahí hay archivos `rms-log-YYYY-MM-DD.log`. Buscá líneas con `[ERROR]`.

### No se pudo inicializar BASS

Falta un dispositivo de audio, o Windows no tiene tarjeta de sonido
habilitada. Verificá en **Configuración → Sistema → Sonido**.

### DllNotFoundException: bass

Falta `runtimes\win-x64\native\bass.dll`. Verificá que la carpeta
`runtimes/` esté completa al extraer el paquete.

### La app abre pero no hay sonido

1. Verificá el volumen del sistema (ícono de parlante en la bandeja)
2. Dentro de la app: **Configuración → Buses de salida**
3. Click en **Probar tono** en el bus activo
4. Si no suena, revisá el dispositivo seleccionado

### Antivirus bloquea el .exe

Algunos antivirus (Avast, Kaspersky, Windows Defender con heurística
agresiva) bloquean ejecutables no firmados. Agregá una exclusión para la
carpeta `RadioMaker\` en tu antivirus.

## Complementos (RMVoice / RMWave / RMCast)

Se abren desde el menú **Complementos** de RadioMaker, o directamente ejecutando los `.exe` de la carpeta `Addons/`.

Si SmartScreen también bloquea los addons, aplicar el mismo paso de
"Más información → Ejecutar de todas formas".

## Firma de código

Los binarios **no están firmados**. Para distribución a terceros se
requiere un certificado de firma de código (no incluido).

## Soporte

- Documentación técnica completa: ver `README.md` en el repositorio
- [github.com/ChristianDelMonte/RadioMaker_2/](https://github.com/ChristianDelMonte/RadioMaker_2/)
- Reportar problemas: [github.com/ChristianDelMonte/RadioMaker_2/issues](https://github.com/ChristianDelMonte/RadioMaker_2/issues)

## Para Donaciones monetarias y apoyar el proyecto comunicarse via correo electronico:
<strong>creadig@gmail.com / creadig@hotmail.com</strong>

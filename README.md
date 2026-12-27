<p align="center">
	<img alt="RadioMaker" height="150" src="imagenes/RM100_ICON.png"/>
</p>
<p align="center">
	<img alt="RadioMaker" height="50" src="imagenes/RM_SMALL.bmp"/>
</p>

> 🎙️ **Forever FREE Radio Automation Software!**

[English version](README.en.md)

Suite completa de automatización de radio multiplataforma, compuesta por
**RadioMaker** como aplicación principal y los complementos **RMVoice** para
locuciones, **RMWave** para edición multipista y **RMCast** para transmisión. Se
distribuyen juntos en un mismo paquete. Escrita en **C# / .NET 8** con
**Avalonia UI** para Windows, Linux y macOS.

<!-- Badges opcionales (descomentar cuando exista CI/CD) -->

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-blue)
![UI](https://img.shields.io/badge/UI-Avalonia%2012.1.5-8B44AC)
![Audio](https://img.shields.io/badge/audio-BASS%202.4-FF6B00)

---

## 📑 Índice

- [Características](#-características)
  - [RadioMaker (motor principal)](#radiomaker-motor-principal)
  - [RMVoice (addon de locuciones)](#rmvoice-addon-de-locuciones)
  - [RMWave (addon de edición multipista)](#rmwave-addon-de-edición-multipista)
  - [RMCast (addon de transmisión)](#rmcast-addon-de-transmisión)
- [Manual de usuario](RadioMaker/docs/manual-usuario.md)
- [Arquitectura del proyecto](#-arquitectura-del-proyecto)
- [Requisitos del sistema](#-requisitos-del-sistema)
- [Compilación](#-compilación)
- [Uso](#-uso)
- [Librerías y licencias](#-librerías-y-licencias)
- [Roadmap](#-roadmap)
- [Créditos](#-créditos)
- [Licencia](#-licencia)

---

<p align="center">
	<img alt="RadioMaker" height="850" src="imagenes/Radiomaker_UI.jpg"/>
</p>

## ✨ Características

### RadioMaker (motor principal)

Automatizador de radio profesional con **múltiples módulos** integrados en una
interfaz de pestañas multi-zona (izquierda / centro / derecha) con workspace
persistente.

#### 🎵 Reproducción y mezcla

- **Reproductor multipista con buses independientes**: cada módulo (Programados,
  Playlists, Botonera, Explorador) puede salir por un bus de audio distinto
  (útil para preescucha en auriculares mientras el aire sigue sonando).
- **Coordinador de exclusividad de buses**: arbitra qué módulo suena en cada
  bus con políticas configurables por rol (Cart, Playlist, Scheduler,
  Emergency, Manual, FileManager, FavoriteFolder), prioridades (Low / Normal /
  High / Air) y comportamientos de interrupción (Stop / Pause / AutoResume).
- **Crossfade entre pistas** configurable (0 a 5 segundos).
- **Auto-fade** (fade-in al inicio + fade-out antes del final) configurable.
- **Ducking automático por micrófono**: baja el volumen del programa cuando el
  locutor habla, con umbral, reducción, hold, attack y release ajustables.
- **Control de volumen global** en cascada (usuario × bus × normalización ×
  ducking) con límite de seguridad para evitar saturaciones.

#### 📅 Programación (Scheduler)

- **Programación semanal por días y horarios** con múltiples entradas por ítem.
- **4 tipos de contenido programable**:
  - Archivo suelto (`.mp3`, `.flac`, `.wav`, `.rmw`, etc.).
  - Tanda (`.tnd`) — grupo de archivos de audio reproducidos en secuencia.
  - Playlist (`.rmf`) — lista ordenada con modo Once / Loop / Shuffle.
  - Bloque — secuencia ordenada de playlists, tandas y archivos.
- **Sistema de prioridades ALTA/BAJA**: los ítems ALTA suspenden lo que está
  sonando y, al terminar, reanudan el ítem suspendido desde el punto exacto
  (pista + segundo).
- **Cola de reproducción** con límite de 500 ítems pendientes.
- **Watchdog de emergencia**:
  - Detecta silencio prolongado en el bus del Aire (sin canales activos o
    niveles por debajo del umbral).
  - Dispara automáticamente una playlist de emergencia (pre-armada o carpeta
    con shuffle) hasta que el operador la detenga.
  - Beep de alerta configurable (frecuencia, duración, cada N tracks).
- **Log del scheduler en vivo** con contadores y niveles de severidad.

#### 🔗 Encadenadores

- Listas de audios que se insertan automáticamente entre las pistas de una
  playlist o una secuencia del Scheduler.
- Cada pestaña mantiene su propia configuración y se guarda como **`.rme`**.
- El operador puede activar una lista (solo una puede estar activa a la vez),
  elegir orden secuencial o aleatorio y definir cada cuántos audios insertar
  un Encadenador.
- El contador puede continuar entre fuentes o reiniciarse cuando cambia la
  fuente, según la configuración elegida.
- No interrumpen Carts ni Tandas. Se reproducen sin fades propios, respetan el
  volumen global y heredan el bus de salida de la playlist o programación que
  los está reproduciendo.
- Con los fades habilitados, se acoplan a las transiciones de las pistas de la
  playlist o del Scheduler.

#### 🎛️ Procesamiento de audio

- **Ecualizador gráfico de 10 bandas** (31 Hz a 16 kHz, ±12 dB por banda).
  - Presets de fábrica: Flat, Rock, Pop, Jazz, Classical, Vocal, Bass Boost,
    Treble Boost, Loudness, Podcast.
  - Presets personalizados guardables por el usuario.
  - Aplicación en vivo a todos los canales activos de todos los módulos.
- **Analizador de silencios** con auto-trim:
  - Detección de silencio inicial, final e interno por bloques de N ms.
  - Umbral configurable (dB), duración mínima de silencio.
  - Recorte automático al reproducir.
- **Normalización de niveles** (Peak o RMS):
  - Análisis offline de peak y RMS por archivo.
  - Target configurable (por defecto -1 dBFS Peak o -16 dBFS RMS).
  - Ganancia calculada para evitar clipping.
- **Cache persistente de análisis** (`.rmt` por archivo) para que el análisis
  de trim + normalización sea instantáneo en la segunda reproducción.
- **VST3 en Aire**. RadioMaker detecta plugins en una carpeta común al arrancar
  y restaura la cadena seleccionada, de hasta ocho efectos estéreo. La cadena
  procesa la mezcla del dispositivo de Aire y vuelve al audio original si falla
  el procesamiento.
- **Edición VST3 en vivo** desde el botón **VST3** junto al indicador **Aire**.
  Los ajustes se escuchan durante la reproducción y se guardan al cerrar el
  editor. [Configurar y usar VST3](RadioMaker/docs/manual-usuario.md#efectos-vst3-en-aire)

#### 🎚️ Visualización

- **VU meter estereofónico** con 3 estilos visuales:
  - **Console**: barra continua con degradé verde/ámbar/rojo.
  - **LED Segments**: LEDs discretos, estilo hardware de radio.
  - **Minimal**: barra redondeada compacta.
  - Haga clic derecho sobre el VU del panel superior para elegir **Vista clásica** o **Vista centrada**. La clásica muestra dos barras, una encima de la otra. En la centrada, el canal izquierdo crece desde el centro hacia la izquierda y el derecho hacia la derecha. RadioMaker recuerda la vista elegida.
  - Pruebe la orientación con cualquiera de los tres estilos en **Configuración → VU Meter → Orientación**.
- **Analizador de espectro** con 4 modos:
  - **FFT**: espectro de frecuencia clásico.
  - **Log Bands**: 28 bandas logarítmicas estilo ecualizador.
  - **Waterfall**: mapa de calor 3D desplazándose horizontalmente.
  - **Waveform**: osciloscopio en el dominio del tiempo.
- **Mini waveform** en el panel superior (osciloscopio compacto).
- **Barra de progreso animada** estilo onda de audio.
- **Display LED de 7 segmentos** para tiempo transcurrido y restante.
- **Indicador "AL AIRE"** con LED rojo cuando hay audio en el bus del aire.

#### 📂 Gestión de contenido

- **Explorador de archivos integrado**:
  - Árbol de directorios del sistema con carga lazy.
  - Filtros por extensión (todos los formatos soportados por BASS + plugins).
  - Búsqueda por nombre.
  - Drag & drop de archivos hacia pestañas.
  - Reproducción en bus propio con panel de info/tags.
- **Carpetas favoritas** con nombre personalizado y bus de salida propio por
  cada favorito.
- **Botonera (Cart Board)** con grilla configurable:
  - Botones con audio, label, color, hotkey, volumen, loop y notas.
  - Reproducción independiente y simultánea de varios botones.
  - Modo crossfade entre botones (fade-out del actual + fade-in del nuevo).
  - Cada botón tiene su número arriba a la izquierda. La numeración empieza en 1 y avanza de izquierda a derecha por fila. Los botones vacíos muestran **+** y no tienen ayuda emergente.
  - Arrastre un archivo a un botón para asignar o reemplazar el audio. La duración aparece con letra más grande y, al pasar el puntero, se muestra la ruta del archivo.
  - Pulse la **X** de arriba a la derecha o use el clic derecho y elija **Limpiar botón**. Se quita la asignación y se conserva el archivo original.
  - Persistencia en `.rcb` (JSON).
- **Editor de TAGs de audio** integrado:
  - Lectura y escritura de metadatos (ID3v1, ID3v2, Vorbis, FLAC, MP4, APE).
  - Campos: título, artistas, álbum, album artists, géneros, año, track, disc,
    comentario.
  - Vista previa de la carátula embebida.

#### 📝 Notas y workspace

- **Editor de notas** con autosave a draft (`%APPDATA%/RadioMaker/notes/`).
- **Workspace persistente** con 3 zonas de pestañas (izquierda, centro,
  derecha) y tipos de pestaña:
  - **Programados** (`.rms`).
  - **Tandas** (`.tnd`).
  - **Playlists** (`.rmf`).
  - **Encadenadores** (`.rme`).
  - **Carts** (`.rcb`).
  - **Notas** (`.txt` con borrador autosave).
  - **Carpetas favoritas**.
- **Restauración automática** del estado al reabrir la app.

#### 🎨 Interfaz y experiencia

- **Tema claro / oscuro / sistema** con cambio en vivo.
- **Custom chrome** en Windows/macOS (barra de título propia); chrome nativo en
  Linux.
- **Splash screen** con imágenes rotativas al azar por sesión.
- **Barra de estado** con tips rotativos cada 30 segundos.
- **Sistema de logs centralizado**:
  - Persistencia a `%APPDATA%/RadioMaker/log/rms-log-YYYY-MM-DD.log`.
  - Panel de log en vivo con filtros por nivel y categoría.
  - Exportación a **TXT, CSV, HTML, XLSX y PDF**.
- **Single instance** con Named Pipe (evita abrir 2 ventanas; enfoca la
  existente).

#### 🌐 Integraciones

- **Generador automático de playlists**:
  - Modo por cantidad de tracks o por duración total.
  - Filtros por género, artista, álbum, año, duración.
  - Reglas de variedad: evitar mismo artista consecutivo, ventana mínima entre
    canciones del mismo artista, balance round-robin por artista.
  - Presets guardables (`.rpg`).
  - Previsualización antes de aplicar.
- **Import/Export de playlists**:
  - Import: M3U, M3U8, PLS.
  - Export: M3U, M3U8, PLS.
  - Formato nativo: `.rmf` (JSON).

---

### RMVoice (addon de locuciones)

Reloj parlante con anuncio de hora, temperatura y humedad, integrable con
RadioMaker o standalone.

#### 🗣️ Locuciones

- **4 pistas de audio** por perfil de voz (una por cada categoría):
  - **Hora** con 24 regiones (00..23).
  - **Minuto** con 60 regiones (00..59).
  - **Temperatura** con 81 regiones (00..50 + -1..-30).
  - **Humedad** con 96 regiones (05..100).
- **Sistema de regiones** basado en tablas `.txt` editables:
  - Formato: `HH:MM:SS.mmm HH:MM:SS.mmm índice` (inicio, fin, ID).
  - Parser tolerante (comentarios con `#` o `//`).
- **3 modos de anuncio**:
  - `HourMinute`: solo hora + minutos.
  - `ClimateOnly`: solo clima (temperatura + humedad).
  - `HourMinuteAndClimate`: todo.
- **Anuncio automático cada minuto** configurable.

#### 🌤️ Clima en tiempo real

- **Open-Meteo API** (sin clave):
  - Geocodificación de ciudades.
  - Temperatura 2m y humedad relativa.
- **Búsqueda de ciudades** con lista de resultados.
- **Refresco automático** cada N minutos.
- **Anuncio por voz después de cada refresco** (opcional).
- **Recorte automático** de valores fuera de rango:
  - Temperatura: `[-30, 50]` °C.
  - Humedad: `[5, 100]` %.

#### 🎤 Perfiles de voz

- **Múltiples perfiles** con nombre, idioma y género.
- **Assets empaquetados** con búsqueda en dos ubicaciones
  (`AppContext.BaseDirectory/Assets/` y `Addons/RMVoice/Assets/`).
- **Duplicar / eliminar** perfiles.
- **Persistencia** en `%APPDATA%/RMVoice/profiles.json`.

#### 🧩 Integración con RadioMaker

- **Modo `OwnsBass = false`**: reutiliza el BASS que ya inicializó RadioMaker.
- **Locuciones desde playlists**: como pista suelta o mixado intermedio.
- **Reproducción en el device del bus activo**.
- **UI standalone** lanzable desde el menú **Complementos** de RadioMaker.

---

### RMWave (addon de edición multipista)

Editor de audio multipista para armar proyectos (`.rmw`) que luego se
reproducen como archivos comunes en RadioMaker.

#### 🎛️ Editor multipista

- **Pistas ilimitadas** con nombre, volumen, pan, mute y solo.
- **Múltiples clips por pista** con drag & drop en la línea de tiempo.
- **Reproductor con mixer BASS** (crea un mixer propio por proyecto).
- **Timeline visual** con:
  - Waveforms calculadas por peaks (cache en memoria).
  - Regla de tiempo con zoom (10x a 300x).
  - Snap magnético a otros clips, al cero y al cursor.
  - Loop independiente por pista con inicio/fin.
  - Marcadores de tiempo.

#### ✂️ Edición de clips

- **Cortar / split** por posición del cursor.
- **Duplicar** clips.
- **Trim** (offset + duración).
- **Gain** por clip.
- **Fades** in/out por clip con visualización triangular.
- **Normalización** automática por peak.

#### 🎙️ Grabación

- **Grabación de audio** por micrófono / dispositivo de entrada.
- **Selección de formato**: 44.1 / 48 kHz, mono / estéreo.
- **VU meter en vivo** durante la grabación.
- **Escritura directa a WAV PCM 16-bit**.

#### 💾 Exportación

- **Exportar mix completo** a WAV (PCM 16-bit) o MP3 (via `bassenc`).
- **Exportar selección** por rango de tiempo.
- **Renderizado offline** con `BassMix` + `bassenc`.
- **Importar marcadores de regiones** desde tabla `.txt` (mismo formato que
  RMVoice) para armar cortes.

#### 🎨 Interfaz

- **4 temas visuales**: Oscuro, Claro, Azul Medianoche, Estudio Cálido.
- **Controles custom**:
  - `AudioKnob` (perillas de audio con arco de valor).
  - `VuMeter` (3 estilos: Console, LED, Minimal).
- **Drag & drop** de archivos desde el explorador.

#### 🧩 Integración con RadioMaker

- **Formato `.rmw`** (JSON) reproducido como archivo de audio normal.
- **TimelinePlayer** con `ownsBass = false` cuando corre bajo RadioMaker.
- **Menú Complementos** en RadioMaker para abrir proyectos `.rmw`.
- **Drag & drop** de un `.rmw` a una pestaña de playlist.

---

### RMCast (addon de transmisión)

- Transmite en MP3 a un servidor Icecast o SHOUTcast 2 con reconexión automática.
- Desde **Complementos > RMCast** transmite la mezcla del dispositivo de Aire después de los efectos. Como aplicación independiente usa una entrada de audio del sistema.
- Interfaz en español, inglés y portugués de Brasil con temas claro y oscuro. [Configuración y uso de RMCast](RadioMaker/docs/manual-usuario.md#12-rmcast-transmisión).

## 🏗️ Arquitectura y estructura del repositorio

Los cuatro proyectos viven en **un único repositorio**. RMVoice y RMWave tienen motores Core referenciados por RadioMaker. RMCast recibe la mezcla de Aire a través de una conexión local entre procesos.

```text
RadioMaker_2/                              ← raíz del repositorio
├── RadioMaker/                            ← aplicación principal
│   ├── docs/
│   │   ├── manual-usuario.md              ← manual en español y Wiki
│   │   └── user-manual.en.md              ← manual en inglés
│   ├── native/vst3/                       ← puente VST3 y ayuda de compilación
│   ├── src/
│   │   ├── RadioMaker.Core/
│   │   │   ├── Abstractions/               ← interfaces de audio
│   │   │   ├── Configuration/              ← configuración y workspace
│   │   │   ├── Engine/                     ← motor BASS, buses y canales
│   │   │   ├── Logging/                    ← registro de eventos
│   │   │   ├── Playback/                   ← players y servicio de locución
│   │   │   ├── Scheduling/                 ← Scheduler y formatos nativos
│   │   │   │   ├── Encadenadores.cs
│   │   │   │   ├── EncadenadoresRegistry.cs
│   │   │   │   └── EncadenadoresStore.cs
│   │   │   │   ├── Tags/                       ← lectura y edición de metadatos
│   │   │   └── RadioMaker.Core.csproj
│   │   └── RadioMaker.UI/
│   │       ├── Configuration/
│   │       ├── Controls/                   ← Spectrum, VU y controles UI
│   │       ├── Services/
│   │       ├── Themes/
│   │       ├── ViewModels/
│   │       │   └── EncadenadoresEditorViewModel.cs
│   │       ├── Views/
│   │       │   ├── EncadenadoresEditorView.axaml
│   │       │   └── EncadenadoresEditorView.axaml.cs
│   │       ├── runtimes/                   ← bibliotecas nativas por plataforma
│   │       └── RadioMaker.UI.csproj
│   ├── RadioMaker.sln
│   └── README.md
├── RMVoice/                                ← addon de locuciones
│   ├── src/
│   │   ├── RMVoice.Core/                   ← motor, audio, clima y perfiles
│   │   └── RMVoice.UI/                     ← aplicación standalone y Assets
│   └── RMVoice.sln
├── RMWave/                                 ← addon de edición multipista
│   ├── src/
│   │   ├── RMWave.Core/                    ← timeline, mezcla y grabación
│   │   └── RMWave.UI/                      ← editor y controles visuales
│   └── RMWave.slnx
├── RMCast/                                 ← addon de transmisión
│   ├── src/
│   │   ├── RMCast.Core/                    ← entrada, codificación y envío
│   │   └── RMCast.UI/                      ← aplicación independiente
│   └── RMCast.slnx
├── distribution/                           ← guías por plataforma
├── imagenes/                               ← imágenes del README y marca
├── build-windows.ps1                       ← empaquetado Windows
├── build-linux.ps1                         ← empaquetado Linux
├── build-mac.ps1                           ← empaquetado macOS
├── publish/                                ← salida generada por los scripts
├── LICENSE
└── README.md                               ← este archivo
```

### Organización de Encadenadores

La función está separada entre el modelo y la persistencia del motor, el
registro que garantiza que solo una lista esté activa y la interfaz de
edición. Los archivos `.rme` guardan la lista de audio y sus opciones (orden,
frecuencia de inserción y reinicio del contador). Las pestañas pueden estar
en la zona izquierda o central; cada una conserva su propio archivo y
configuración.

### Formatos nativos principales

| Extensión | Contenido |
| --- | --- |
| `.rmf` | Playlist |
| `.rms` | Lista de Programados |
| `.tnd` | Tanda |
| `.rme` | Lista/configuración de Encadenadores |
| `.rcb` | Botonera Cart |
| `.rmw` | Proyecto multipista de RMWave |

### AssemblyNames de salida

| Proyecto | AssemblyName | Tipo | Salida |
|---|---|---|---|
| `RadioMaker.Core` | `RadioMaker.Core` | Biblioteca | `RadioMaker.Core.dll` |
| `RadioMaker.UI` | `RadioMaker` | Ejecutable | `RadioMaker.exe` (Win) / `RadioMaker` (Linux/Mac) |
| `RMVoice.Core` | `RMVoice.Core` | Biblioteca | `RMVoice.Core.dll` |
| `RMVoice.UI` | `RMVoice` | Ejecutable | `RMVoice.exe` (Win) / `RMVoice` (Linux/Mac) |
| `RMWave.Core` | `RMWave.Core` | Biblioteca | `RMWave.Core.dll` |
| `RMWave.UI` | `RMWave` | Ejecutable | `RMWave.exe` (Win) / `RMWave` (Linux/Mac) |
| `RMCast.Core` | `RMCast.Core` | Biblioteca | `RMCast.Core.dll` |
| `RMCast.UI` | `RMCast` | Ejecutable | `RMCast.exe` (Win) / `RMCast` (Linux/Mac) |

### Integración entre proyectos

- **RadioMaker.Core** referencia a **RMVoice.Core** y **RMWave.Core**.
- El engine de RMVoice se usa desde `LocutionService` para disparar locuciones.
- El engine de RMWave se usa desde `RmwChannel` para reproducir archivos
  `.rmw` como si fueran audios comunes.
- Los motores Core se incluyen como dependencias de RadioMaker. Las
  aplicaciones UI (`RMVoice.exe`, `RMWave.exe`) se publican en
  `Addons/RMVoice/` y `Addons/RMWave/` dentro del paquete distribuible.
- RMCast se publica en `Addons/RMCast/` con BASS, BASSenc y BASSenc MP3.
- El paquete mantiene los tres componentes juntos y agrega bibliotecas BASS
  nativas según la plataforma de destino.

---

## 💻 Requisitos del sistema

### Para ejecutar (usuario final)

- **Windows**: Windows 10 build 1809+ o Windows 11 (x64 / ARM64).
- **Linux**: cualquier distro moderna x64 con PulseAudio / PipeWire / ALSA.
- **macOS**: macOS 12 (Monterey) o superior (Apple Silicon o Intel). La exportación de logs a PDF requiere macOS 14.
- **No requiere .NET instalado** en los paquetes self-contained.
- ~500 MB de espacio libre en disco.
- Dispositivo de audio configurado.

### Para compilar (desarrollador)

- **.NET 8 SDK** o superior.
- Librerías nativas de BASS correspondientes a la plataforma:
  - Windows: `bass.dll`, `bassmix.dll`, `bass_fx.dll`.
  - Linux: `libbass.so`, `libbassmix.so`, `libbass_fx.so`.
  - macOS: `libbass.dylib`, `libbassmix.dylib`, `libbass_fx.dylib`.
- Opcional: plugins de formato BASS para FLAC, AAC, Opus, WavPack, etc.

Descargar las librerías nativas desde [un4seen.com](https://www.un4seen.com) y
colocarlas en `RadioMaker/src/RadioMaker.UI/runtimes/{rid}/native/`.

Cada complemento guarda sus propias bibliotecas nativas en
`<addon>/src/<addon>.UI/runtimes/{rid}/native/`. Las publicaciones por RID
copian las bibliotecas del destino elegido. RMCast usa BASS, BASSenc y
BASSenc MP3. RMVoice usa BASS y BASSFLAC. RMWave usa BASS, BASSmix, BASS_FX,
BASSenc y BASSenc MP3.

---

## 🔧 Compilación

### Clonar el repositorio

```bash
git clone https://github.com/ChristianDelMonte/RadioMaker_2.git
cd RadioMaker_2
```

El repositorio incluye los cuatro proyectos como carpetas hermanas:

```
RadioMaker_2/
├── RadioMaker/
├── RMVoice/
├── RMWave/
└── RMCast/
```

Las referencias de proyecto y los scripts de empaquetado usan esta estructura;
mantenga los tres directorios en esas ubicaciones relativas.

### Compilación rápida (una plataforma)

```
# Windows
dotnet build RadioMaker/src/RadioMaker.UI/RadioMaker.UI.csproj -c Release

# Linux
dotnet build RadioMaker/src/RadioMaker.UI/RadioMaker.UI.csproj -c Release -r linux-x64

# macOS (Apple Silicon)
dotnet build RadioMaker/src/RadioMaker.UI/RadioMaker.UI.csproj -c Release -r osx-arm64
```

### Compilación distribuible (self-contained, con addons)

Para incluir VST3, compile e instale el puente para el RID de destino. Si
falta el binario o `VST3-SDK-LICENSE.txt`, los scripts muestran un aviso y
generan el paquete de RadioMaker con sus complementos, sin VST3.

| Destino | Puente VST3 |
|---|---|
| Windows x64 (`win-x64`) | `RadioMakerVst3.dll` |
| Linux x64 (`linux-x64`) | `libRadioMakerVst3.so` |
| macOS Intel o Apple Silicon (`osx-x64` / `osx-arm64`) | `libRadioMakerVst3.dylib` de la arquitectura elegida |

Los scripts buscan el puente en `RadioMaker/native/vst3/obj/bridge-<rid>/installed`.
Windows también reconoce `RadioMaker/native/vst3/obj/windows-ninja/installed`.
Use `-Vst3BridgeDirectory "ruta-al-puente"` si lo instaló en otra carpeta.
Para compilar y empaquetar en un solo paso desde el sistema de destino, use
`pwsh -File ./RadioMaker/native/vst3/build-bridge.ps1 -Vst3SdkRoot "ruta-al-sdk" -Publish`.
Para agregar el puente a una compilación directa con `dotnet build`, pase
`-p:Vst3BridgeDirectory="ruta-al-puente"`.
[Guía de compilación del puente](RadioMaker/native/vst3/README.md#compilar-el-puente)

Ejecute un comando por plataforma desde la raíz del repositorio (`RadioMaker_2`):

```powershell
# Windows → ZIP y Setup x64 (NSIS)
pwsh -File ./build-windows-installer.ps1

# Linux → TAR.GZ y DEB x64 (Python 3)
pwsh -File ./build-linux-installer.ps1

# macOS → TAR.GZ para Intel y Apple Silicon desde Windows o macOS
# En macOS, el mismo comando genera también los DMG
pwsh -File ./build-mac-installer.ps1
```

Cada script:

1. Compila `RadioMaker.UI`, `RMVoice.UI`, `RMWave.UI` y `RMCast.UI` para el RID
correspondiente (self-contained).
2. Empaqueta los addons en `Addons/RMVoice/`, `Addons/RMWave/` y `Addons/RMCast/`.
3. Si el puente VST3 y su aviso de licencia están disponibles, los copia junto al ejecutable y verifica ambos archivos.
4. Incluye el `README-{PLATAFORMA}.md` correspondiente.
5. Genera el portable y usa esa misma publicación para armar el instalador. Si publica para macOS desde Windows, termina los DMG en la Mac con el empaquetador de la guía.

Los archivos portables se guardan en `publish/` con la versión, por ejemplo `RadioMaker-<versión>-windows-x64.zip`, `RadioMaker-<versión>-mac-arm64.tar.gz` y `RadioMaker-<versión>-linux.tar.gz`.

El instalador de Windows se guarda como `publish/RadioMaker-Setup-<versión>-win-x64.exe`.
[Instalación y compilación del Setup](distribution/README-WINDOWS.md#instalación)

Los DMG se guardan como `publish/RadioMaker-<versión>-mac-<arquitectura>.dmg`.
[Instalación y compilación del DMG](distribution/README-MAC.md#generar-los-dmg)

El paquete para Debian se guarda como `publish/radiomaker_<versión>_amd64.deb`.
[Instalación y compilación del DEB](distribution/README-LINUX.md#instalar-el-paquete-deb-en-debian)

Se verificaron la edición VST3 en vivo con MP3 y la publicación del puente en
Windows x64. Las pruebas de ejecución en macOS y Linux siguen pendientes.

---

## Accesibilidad y navegación por teclado

Consulte los nuevos accesos de teclado en el [manual de usuario](RadioMaker/docs/manual-usuario.md) y la [guía VoiceOver en portugués](RadioMaker/docs/guia-acessibilidade.pt-BR.md).

El volumen global admite flechas, Page Up/Down e Inicio/Fin. Los controles de acción y el dial exponen sus roles a Avalonia. Los mensajes de estado solicitan anuncios de prioridad moderada. Para ejecutar la comprobación básica, use `dotnet run --project tests/RadioMaker.AccessibilityChecks`.

Las playlists permiten agregar varios archivos desde la barra. RMWave permite enfocar clips y ajustar perillas con el teclado.

La configuración identifica controles de idioma, comportamiento y buses. RMVoice etiqueta los campos de rutas y búsqueda de archivos. RMWave identifica los controles de transporte, posición y edición de clips.

File Manager incluye nombres accesibles para carpetas, archivos y navegación. El editor de tags y los botones de Eventos también incorporan etiquetas. Enter permite navegar a la carpeta seleccionada.

RadioMaker está incorporando mejoras de accesibilidad para lectores de pantalla. La biblioteca, las playlists, los programados y los encadenadores exponen nombres de pistas y duración. Los controles de las barras revisadas incluyen nombres accesibles. RMCast identifica sus campos de conexión en el idioma seleccionado.

Usá Tab y Mayús+Tab para recorrer controles, las flechas para seleccionar filas y Enter para editar una pista de playlist, programados o encadenadores. En la biblioteca, Enter inicia la preescucha. En las pestañas enfocadas, Enter o Espacio selecciona y F2 permite renombrar. En Carts, Enter o Espacio dispara el audio asignado al botón enfocado.

La validación completa con VoiceOver en macOS, Narrador en Windows y Orca en Linux sigue pendiente. Consultá el [manual de usuario](RadioMaker/docs/manual-usuario.md) para conocer los atajos y comunicar barreras de acceso.

## 🚀 Uso

### Primer arranque

1. Extraer el `.zip` / `.tar.gz` en una carpeta local.
2. **Windows**: ejecutar `RadioMaker.exe` (SmartScreen → "Más información" →
"Ejecutar de todas formas").
3. **Linux**: ejecutar `./run.sh` (o `bash run.sh` si los permisos se
perdieron al pasar por el pendrive).
4. **macOS**: ejecutar **una vez** `bash first-run.sh` (hace `chmod +x` +
`codesign --force --sign -` + limpia cuarentena) y luego `./run.sh`.

RadioMaker, RMVoice, RMWave y RMCast permiten elegir **Español**, **English** o **Português (Brasil)**. El selector aparece una sola vez, antes de la pantalla de inicio de RadioMaker. Si lo cierra, la aplicación usa el idioma del sistema cuando está disponible y, en los demás casos, inicia en inglés. Puede cambiarlo en **Configuración → Idioma de la interfaz**.

Cada complemento guarda su propio idioma. RMVoice y RMWave toman inicialmente el del sistema. Hasta que elija un idioma en RMCast, este usa el de RadioMaker si se abre desde **Complementos** y el del sistema si se ejecuta por separado.

La presentación se reproduce una vez por perfil de usuario. Con la interfaz en portugués, la presentación y las locuciones predeterminadas de RMVoice se escuchan en español. Los perfiles personalizados usan sus propias grabaciones.

### Ver READMEs específicos por plataforma

Ver `distribution/README-WINDOWS.md`, `README-LINUX.md` y `README-MAC.md`
para guías detalladas de instalación y troubleshooting.

### Uso básico

1. **Configurar buses de salida**: Configuración → Buses de salida.
2. **Crear o abrir contenido**: use Archivo → Nuevo/Abrir o los botones de la
   barra de cada pestaña. También puede arrastrar archivos desde File Manager.
3. **Programar**: cree una pestaña Programados, agregue archivos, tandas,
   playlists o bloques, configure días y horas, y active la lista.
4. **Configurar Encadenadores**: cree una pestaña en el panel izquierdo o
   central, agregue audios, ajuste orden e intervalo y active la lista. El
   ruteo se hereda de la fuente de reproducción.
5. **Ajustar procesamiento y ruteo**: use Configuración para buses, ruteo por
   módulo, Fade, Silencios, Normalización, Ducking y otras opciones.
6. **Consultar registros**: use la pestaña Log del panel central inferior;
   desde allí puede exportar los registros.

Para instrucciones paso a paso de todos los módulos, consulte el
[Manual de usuario](RadioMaker/docs/manual-usuario.md).

---

## 📦 Librerías y licencias

### Frameworks base

| Librería ↕▾ | Versión ↕▾ | Licencia ↕▾ | Uso ↕▾ |
|---|---|---|---|
| −**.NET** | 8.0 | MIT | Runtime multiplataforma |
| **Avalonia UI** | 12.1.5 | MIT | Framework de UI |
| **Avalonia.Desktop** | 12.1.5 | MIT | Backend de escritorio |
| **Avalonia.Themes.Fluent** | 12.1.5 | MIT | Tema Fluent |
| **Avalonia.Fonts.Inter** | 12.1.5 | MIT | Tipografía Inter |
| **AvaloniaUI.DiagnosticsSupport** | 2.2.3 | MIT | DevTools (solo Debug) |
⚙

### Patrones y utilidades

| Librería ↕▾ | Versión ↕▾ | Licencia ↕▾ | Uso ↕▾ |
|---|---|---|---|
| −**CommunityToolkit.Mvvm** | 8.4.2 | MIT | MVVM helpers |
| **Material.Icons.Avalonia** | 3.0.2 | MIT | Iconografía Material Design |
⚙

### Motor de audio

| Librería ↕▾ | Versión ↕▾ | Licencia ↕▾ | Uso ↕▾ |
|---|---|---|---|
| −**BASS** | 2.4.x | ⚠️ Gratis solo en usos no comerciales | Motor de audio nativo; uso comercial sujeto a licencia |
| **ManagedBass** | 4.0.2 | MIT | Wrapper .NET de BASS |
| **ManagedBass.Fx** | 4.0.2 | MIT | Addon de efectos (EQ, reverb) |
| **ManagedBass.Mix** | 4.0.2 | MIT | Addon de mezcla multipista |
| **ManagedBass.Enc** | 4.0.2 | MIT | Addon de encoding (MP3) |
| **ManagedBass.Flac** | 4.0.2 | MIT | Decodificador FLAC |
| **ManagedBass.Aac** | 4.0.2 | MIT | Decodificador AAC/M4A |
| **ManagedBass.Ac3** | 4.0.2 | MIT | Decodificador AC-3 |
| **ManagedBass.Alac** | 4.0.2 | MIT | Decodificador ALAC |
| **ManagedBass.Ape** | 4.0.2 | MIT | Decodificador Monkey's Audio |
| **ManagedBass.Dsd** | 4.0.2 | MIT | Decodificador DSD |
| **ManagedBass.Hls** | 4.0.2 | MIT | Streaming HLS |
| **ManagedBass.Mpc** | 4.0.2 | MIT | Decodificador Musepack |
| **ManagedBass.Opus** | 4.0.2 | MIT | Decodificador Opus |
| **ManagedBass.Spx** | 4.0.2 | MIT | Decodificador Speex |
| **ManagedBass.Wma** | 4.0.2 | MIT | Decodificador Windows Media |
| **ManagedBass.Wv** | 4.0.2 | MIT | Decodificador WavPack |
⚙

### TAGs y metadatos

| Librería ↕▾ | Versión ↕▾ | Licencia ↕▾ | Uso ↕▾ |
|---|---|---|---|
| −**TagLib#** | 2.3.0 | LGPL-2.1 / MIT | Lectura/escritura de TAGs |
⚙

### Generación de documentos

| Librería | Versión | Licencia | Uso |
|---|---|---|---|
| **ClosedXML** | 0.105.1 | MIT | Generación de Excel (`.xlsx`) |
| **QuestPDF** | 2024.12.3 | ⚠️ Community License condicionada | Generación de PDF; algunos usuarios/organizaciones requieren licencia paga |

### APIs externas (sin librería, HTTP directo)

| Servicio | Uso | Licencia |
|---|---|---|
| **Open-Meteo** | Clima en tiempo real | API gratuita para uso no comercial; uso comercial requiere plan pago |

---

### ⚠️ Notas importantes sobre licenciamiento

RadioMaker, RMVoice, RMWave y RMCast son gratuitos para descargar y usar. Las
dependencias de terceros conservan sus propios términos: si un usuario final
elige un uso comercial que requiera una licencia o suscripción, deberá
obtenerla por su cuenta. Esta política no convierte las dependencias de
terceros en MIT ni reemplaza sus condiciones; RadioMaker debe informar esos
requisitos con claridad.

#### BASS (Un4seen Developments)

- Es **gratis para uso no comercial**.
- Sus términos requieren licencia comercial para uso comercial y las licencias son por plataforma.
- Ver un4seen.com para precios y condiciones.
- Los wrappers `ManagedBass.*` son MIT, pero **la librería nativa de BASS no
lo es**. La licencia de BASS prevalece sobre el wrapper.

#### QuestPDF

- Su Community License es gratuita solo para categorías elegibles y tiene
  condiciones; algunas empresas, entidades públicas y proyectos que no
  califican necesitan una licencia paga.
- Ver [questpdf.com/license](https://www.questpdf.com/license/) para detalles.
- El proyecto actual usa `LicenseType.Community` configurado en
`Program.Main`.

#### Open-Meteo

- El endpoint gratuito es para uso **no comercial**; sus términos indican que
  el uso comercial requiere un plan de API pago.
- Si el usuario activa el clima en un contexto comercial, debe cumplir las
  condiciones del proveedor o configurar otro proveedor compatible.

#### TagLib#

- Licencia dual **LGPL-2.1** y **MIT**.
- El proyecto lo usa bajo los términos de **LGPL-2.1**.

#### Avalonia UI y todo el ecosistema .NET

- **MIT** sin restricciones para uso comercial.

---

## 🗺️ Roadmap

### Features futuras

- □ **Transparencia de licencias**: mantener un inventario de dependencias, codecs, servicios y términos por plataforma; informar qué incluye RadioMaker gratis y qué licencias/suscripciones debe gestionar el usuario para su caso de uso.
- □ **Validación del motor de audio multiplataforma**: probar BASS y sus addons en Windows, macOS y Linux, cubrir formatos/dispositivos y documentar los requisitos de licencia aplicables al usuario final. Evaluar otro backend solo si aporta una ventaja técnica concreta o mejora compatibilidad, no como requisito de gratuidad.
- □ **Proveedores externos configurables**: permitir elegir/configurar servicios de clima y otros datos; mostrar sus requisitos y degradar con seguridad si el servicio no está disponible.
- □ **Perfiles de transmisión en RMCast** para guardar varias configuraciones de servidor y calidad.
- □ **Biblioteca musical y reglas anti-repetición**: catálogo central con metadatos, intro/outro/cues, búsqueda avanzada y separación por artista, título, género y período.
- □ **Voice tracking**: grabar, preescuchar y ubicar enlaces de locutor entre la salida de una pista y la entrada de la siguiente.
- □ **Auditoría de emisión y aircheck**: historial real de lo emitido con hora/duración y grabación continua o segmentada del bus de aire, con retención configurable.
- □ **Acceso remoto y API de control**: consultar estado, “al aire” y “siguiente”, y permitir controles remotos autenticados.
- □ **Entradas y retransmisión**: streams y entrada de línea como fuentes programables, incluyendo toma prioritaria y retorno automático a la programación.
- □ **Locución dinámica**: evaluar TTS local/offline y proveedores en nube como opciones; documentar licencias/costos de cada motor o voz y mantener disponible el flujo actual de RMVoice.
- □ **Comandos y eventos automatizables**: acciones programadas (volumen, iniciar/detener, cargar/generar listas, llamadas HTTP) y cola de eventos manuales.
- □ **Sincronización y recuperación**: importar automáticamente medios desde carpetas vigiladas, copias de seguridad/restauración y recuperación ante fallos.
- □ **Multiestación y multiusuario**: servicios distribuidos, permisos por operador y sincronización en red (etapa avanzada, orientada a grupos de emisoras).
- □ **Soporte de múltiples monitores** para la preescucha.

#### Priorización sugerida

0. **Transparencia y cumplimiento**: inventario de licencias por paquete, codec, servicio y plataforma; documentación clara para el usuario final y distribución gratuita del software propio.
1. **Base de emisión confiable**: matriz de compilación/validación en Windows, macOS y Linux, instaladores nativos, actualización y recuperación de configuración. La firma de código puede ser opcional si exige certificados o membresías pagas.
2. **Automatización musical**: biblioteca, reglas anti-repetición, relojes y AutoDJ.
3. **Producción y control al aire**: voice tracking, cues/marcas, eventos/comandos y entradas de audio.
4. **Auditoría e integración**: as-run log, aircheck, now-playing/API y acceso remoto seguro.
5. **Funciones de escala**: publicidad regional, sincronización multiestudio, multiestación, permisos e integración avanzada de consola.

Estas funciones son propuestas para evaluar; no implican que estén implementadas. RadioMaker y sus addons se distribuyen gratis; las licencias de terceros se respetan y, si el usuario final elige un uso que requiera una licencia o servicio pago, ese usuario deberá gestionarlo y pagarlo. Cada nueva dependencia debe revisarse para las tres plataformas, para su redistribución en el paquete y para que sus condiciones queden documentadas.

### Empaquetado

- ✓ **Instaladores nativos**
  - Instalador para Windows x64 generado con NSIS.
  - Imágenes `.dmg` separadas para Mac Intel y Apple Silicon, sin Developer ID.
  - Paquete `.deb` para Linux x64.
- □ AppImage para Linux.
- □  
**Firma de código** en Windows (certificado EV) y macOS (Apple Developer).
- □  
**CI/CD** con GitHub Actions (build matrix para las 3 plataformas).

---

## 🙏 Créditos

- **BASS** por [Un4seen Developments](https://www.un4seen.com/) — motor de
audio multiplataforma.
- **Avalonia UI** — el mejor framework de UI multiplataforma para .NET.
- **CommunityToolkit.Mvvm** — MVVM sin boilerplate.
- **Material.Icons.Avalonia** — iconografía moderna.
- **Open-Meteo** — API de clima libre y sin clave.
- **Comunidad .NET** en general, por hacer todo esto posible.

---

## 📄 Licencia

> **RadioMaker — Forever FREE Radio Automation Software**

Los cuatro proyectos (RadioMaker, RMVoice, RMWave y RMCast) se distribuyen bajo la
licencia **MIT** para el código propio.

**Las librerías de terceros mantienen sus propias licencias** (ver
Librerías y licencias). En particular:

- **BASS** es gratis para uso no comercial; el uso comercial puede requerir
  licencia según los términos de Un4seen, a cargo del usuario que lo necesite.
- **QuestPDF** usa una Community License condicionada; quienes no califican
  deben adquirir una licencia paga para producción.
- **Open-Meteo** reserva su endpoint gratuito al uso no comercial; el uso
  comercial requiere una suscripción a cargo del usuario.

RadioMaker no cobra por el software propio. El uso de dependencias y servicios
de terceros queda sujeto a sus condiciones; cada usuario final debe obtener y
pagar las licencias o suscripciones que correspondan a su uso en caso de utilizar
Radiomaker con fines comerciales.

Para detalles sobre la licencia MIT, ver LICENSE.

---

## 🤝 Contribución

Las contribuciones son bienvenidas. Para cambios grandes, abrí primero un
issue para discutir qué te gustaría cambiar.

### Cómo compilar y probar

1. Fork del repositorio `RadioMaker_2`.
2. Clonar ese fork. RadioMaker, RMVoice, RMWave y RMCast ya están organizados como
   carpetas dentro del repositorio.
3. Instalar .NET 8 SDK y las librerías nativas de BASS para tu plataforma.
4. `dotnet build RadioMaker/RadioMaker.sln` (o abrir la solución en VS / Rider).
5. Correr `build-{plataforma}.ps1` para generar un paquete distribuible.
6. Probar en Windows / Linux / macOS antes de enviar el PR.

### Estilo de código

- C# con `Nullable enable`.
- Nombres en español para el dominio (Programados, Tandas, Playlists, Carts).
- Comentarios XML en APIs públicas.
- Sin `ImplicitUsings` en proyectos que colisionan con `TagLib.File` (por eso
hay `using` explícitos en RadioMaker.Core y RMWave.Core).

---

## 💬 Soporte

- **Issues**: [github.com/ChristianDelMonte/RadioMaker_2/issues](https://github.com/ChristianDelMonte/RadioMaker_2/issues)
- **Discusiones**: [github.com/ChristianDelMonte/RadioMaker_2/discussions](https://github.com/ChristianDelMonte/RadioMaker_2/discussions)
- **Logs**: `%APPDATA%/RadioMaker/log/` (Windows) o
`~/.config/RadioMaker/log/` (Linux/macOS).

---
<p align="center">
<a href="https://www.producthunt.com/products/radiomaker?embed=true&amp;utm_source=badge-featured&amp;utm_medium=badge&amp;utm_campaign=badge-radiomaker" target="_blank" rel="noopener noreferrer"><img alt="RadioMaker - Free radio automation for Windows, macOS and Linux | Product Hunt" width="250" height="54" src="https://api.producthunt.com/widgets/embed-image/v1/featured.svg?post_id=1359977&amp;theme=neutral&amp;t=1797463761735"></a>
</p>
<p align="center">
<a href="https://alternativeto.net/software/radiomaker/about/?utm_source=badge&utm_medium=referral" target="_blank">
  <img src="https://alternativeto.net/static/badges/badge-wide-dark.svg"
       alt="RadioMaker | AlternativeTo"
       width="280" height="60"
       style="width: 280; height: 60px;" />
</a>
</p>	

<p align="center">
  <strong>🎙️ RadioMaker</strong><br>
  <strong>Copyright (c) 2020 / 2026 - Christian A. Del Monte</strong><br>
  <strong>creadig@gmail.com / creadig@hotmail.com</strong><br>
  <em>Forever FREE Radio Automation Software</em>
</p><p align="center">
  Hecho con ❤️ para la comunidad de radios libres y proyectos independientes.
</p>

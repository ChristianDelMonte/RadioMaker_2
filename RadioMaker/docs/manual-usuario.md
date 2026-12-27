# Manual de uso de RadioMaker

> Manual de usuario para RadioMaker y sus complementos RMVoice, RMWave y RMCast. La interfaz y las funciones pueden cambiar entre versiones.

[English version](user-manual.en.md)

## 1. ¿Qué es RadioMaker?

RadioMaker es la aplicación principal de automatización y reproducción. Permite organizar audio en playlists, botoneras Cart, tandas y listas de programación. También incluye el File Manager o Explorador de Archivos, el control de buses de salida y herramientas de audio.

![RadioMaker Main UI](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/Radiomaker_UI.jpg)

Los complementos incluidos en el paquete amplían sus funciones:

- **RMVoice** administra perfiles de voz y genera locuciones de hora y clima.
- **RMWave** permite editar proyectos multipista `.rmw` y exportar mezclas.
- **RMCast** transmite audio a un servidor Icecast o SHOUTcast 2. [Ver configuración](#12-rmcast-transmisión).

## 2. Primeros pasos

RadioMaker y sus tres complementos ofrecen **Español**, **English** y **Português (Brasil)**. RadioMaker solicita el idioma una sola vez, antes de mostrar la pantalla de inicio. Si cierra el selector, la aplicación usa el idioma del sistema cuando está disponible y, en los demás casos, inicia en inglés. Para cambiarlo después, abra **Configuración → Idioma de la interfaz**.

Cada complemento recuerda su propia selección.

- **RMVoice** inicia con el idioma del sistema. Use el selector situado junto al botón de tema, encima de los perfiles de voz.
- **RMWave** inicia con el idioma del sistema. Abra el menú **Idioma** y elija **Português (Brasil)**, **English** o **Español**.
- **RMCast** usa el idioma de RadioMaker al abrirse desde **Complementos** y el del sistema al ejecutarse por separado. El idioma que elija en la parte superior de RMCast tendrá prioridad en los próximos inicios.

La presentación se reproduce una vez por perfil de usuario. Con la interfaz en portugués, la presentación y las locuciones predeterminadas de hora y clima de RMVoice se escuchan en español. Los perfiles personalizados usan sus propias grabaciones.

### 2.1 Revisar la salida de audio

1. Abra **Configuración** desde el engranaje de la ventana principal.
2. Entre en **Buses de salida** y configure los dispositivos de audio disponibles.
3. En **Ruteo por módulo**, asigne un bus a cada módulo que tenga selector: Cart, Playlist, Programados y File Manager.
4. Compruebe el bus actual en la barra inferior de RadioMaker.

Las tandas y los Encadenadores no tienen un selector de bus propio. Heredan el ruteo del Scheduler (programados) o de la playlist donde se están reproduciendo. El volumen general se controla desde el panel superior.

![RadioMaker Buses de Salida](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Config_Buses.jpg)
![RadioMaker Ruteo por modulos](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Config_Ruteo.jpg)
![RadioMaker Configuracion de Politicas](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Config_Policy.jpg)

### 2.2 Familiarizarse con la ventana principal

La ventana se organiza en estas áreas:

- **Barra superior:** menús Archivo, Edición, Playlists, Configuración, Complementos y Ayuda, indicador de emisión y cambio de tema. El botón **VST3** aparece cuando hay una cadena cargada en Aire.
- **Panel informativo superior:** contenido en reproducción, siguiente contenido, tiempo, hora, control de volumen, locuciones, Ducking y acceso a emergencia.
- **Columna izquierda:** Eventos y pestañas de trabajo, como Programados, Tandas, Playlists, Encadenadores y Notas.
- **Columna central:** botoneras Cart y pestañas de trabajo. En la parte inferior están Spectrum, Ecualizador y Log.
- **Columna derecha:** File Manager (explorador de archivos) y carpetas favoritas.
- **Barra inferior:** estado de reproducción, mensajes, tips y bus seleccionado.

El contenido exacto de cada columna puede variar según las pestañas abiertas.

### 2.3 Pestañas de trabajo

- Use el botón **+** de la barra de pestañas para crear una pestaña del tipo disponible en esa columna.
- Haga doble clic en el nombre de una pestaña para renombrarla.
- Use la **X** para cerrar pestañas que se puedan cerrar.
- Arrastre archivos desde File Manager hasta una pestaña compatible para agregarlos.
- Cada editor tiene controles propios para crear, abrir y guardar sus archivos en sus respectivos formatos.

RadioMaker guarda el espacio de trabajo para recuperar pestañas y distribución en el próximo inicio. Los archivos de audio usados por playlists, tandas y otros proyectos se conservan en sus ubicaciones originales; mantenga accesibles esas rutas.

## 3. File Manager y carpetas favoritas

File Manager permite navegar por carpetas, filtrar por tipo, buscar por nombre y preescuchar archivos. El bus de preescucha se configura por separado desde el ruteo del módulo.

![RadioMaker Exporador de Archivos](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_FileManager.jpg)

Para trabajar con un archivo:

1. Navegue hasta la carpeta o use los accesos de carpeta personal, Escritorio y carpeta superior.
2. Seleccione el filtro deseado y escriba parte del nombre en el campo de búsqueda.
3. Use la preescucha para comprobar el audio. Puede detenerla desde el botón correspondiente.
4. Arrastre el archivo a una playlist, una tanda, un Cart u otra pestaña compatible.

El menú contextual de archivos permite, según el tipo de archivo, editar tags, abrir un proyecto en RMWave o cargar un proyecto nativo en una pestaña. También se pueden agregar carpetas a Favoritos y abrirlas desde sus pestañas dedicadas.

### Biblioteca de audio

Abra **+ > Biblioteca** en el panel izquierdo, central o derecho. En el panel central inferior, seleccione **Biblioteca** junto a Log. RadioMaker crea una biblioteca predeterminada. Para organizar otra emisora, pulse **+** dentro de la biblioteca, escriba un nombre y elija **Crear**. Cada pestaña recuerda su selección. Las pestañas que muestran la misma biblioteca comparten sus pistas.

1. Use el botón de carpeta para elegir las carpetas que desea incorporar, incluidas sus subcarpetas. También puede agregar archivos individuales o arrastrarlos desde el explorador.
2. Busque por título, artista, álbum, género o ruta. Use las flechas para recorrer los resultados en páginas de 200 pistas.
3. Compruebe el bus antes de escuchar. La biblioteca comparte el bus y los controles de preescucha del File Manager. Haga doble clic sobre una pista o selecciónela y pulse el botón de reproducción.
4. Arrastre el audio al módulo de destino, por ejemplo una playlist o un Cart.
5. Pulse **Actualizar** para volver a revisar las ubicaciones elegidas. Al cancelar, se conservan los lotes ya guardados. Los archivos ausentes permanecen en el catálogo.

La base de datos local `RadioMaker/Database/RadioMaker.db` está en la carpeta de datos del usuario. Al importar se registran las rutas y los metadatos. Los audios permanecen en su ubicación original.

#### Categorías y colores

1. Abra **Administrar categorías** con el botón de carpeta con engranaje. Escriba un nombre, elija **Categoría principal** o una categoría superior y seleccione un color de la paleta o escriba un valor como `#3182F6`. Pulse **Guardar**. Para crear otra, pulse **Nueva categoría**. Para editar una existente, selecciónela en la lista.
2. Seleccione una o varias pistas de la página actual. Abra **Asignar categorías** desde el botón de etiquetas o con el botón derecho. Marque las categorías deseadas y guarde. Una marca parcial indica que solo algunas pistas tienen esa categoría. Si la deja intacta, cada pista conserva su asignación.
3. Combine la búsqueda con el filtro de categorías. Una categoría principal incluye sus subcategorías. **Sin categoría** muestra los audios pendientes de clasificar. Cada fila muestra hasta tres marcas de color. Pase el puntero sobre ellas para ver todos los nombres.

Cada biblioteca conserva su propia clasificación al actualizar los archivos. Las categorías no modifican el género ni las etiquetas del audio. Antes de eliminar una categoría principal, mueva o elimine sus subcategorías. Al confirmar la eliminación se quitan las asignaciones de esa categoría y se conservan los audios.

### Navegación por teclado y lectores de pantalla

Para las pruebas con VoiceOver, consulte también la [guía en portugués brasileño](guia-acessibilidade.pt-BR.md).

- F10 abre el primer menú.
- Ctrl+Mayús+P (Cmd+Mayús+P en Mac) enfoca una playlist; repita para recorrer las abiertas. No inicia audio.
- Ctrl+Mayús+Enter (Cmd+Mayús+Enter en Mac) reproduce la playlist elegida con ese atajo. Ctrl+Mayús+X (Cmd+Mayús+X en Mac) la detiene.
- Ctrl+Mayús+C (Cmd+Mayús+C en Mac) abre RMCast.
- En una pestaña enfocada, las flechas izquierda/derecha cambian de pestaña e Inicio/Fin van a la primera/última.

Enfocá el volumen global y usá las flechas para ajustar un paso, Page Up/Down para pasos mayores e Inicio/Fin para los límites. Los mensajes de estado solicitan anuncios de prioridad moderada al lector de pantalla. La disponibilidad del anuncio depende del lector y del sistema.

Para agregar varios archivos a una playlist sin arrastrarlos, use el botón **Agregar archivos** de la barra. En RMWave, Tab permite enfocar clips y seleccionar el clip enfocado. En las perillas enfocadas, las flechas ajustan el valor, Page Up y Page Down aplican pasos mayores, e Inicio y Fin eligen los extremos.

En Configuración, los controles revisados de idioma, comportamiento y buses incluyen nombres accesibles. RMVoice identifica las rutas y los botones para buscar archivos. RMWave etiqueta los controles de transporte, posición y campos de edición de clips. La lectura de controles gráficos personalizados sigue pendiente de validación con lectores reales.

En File Manager, recorra las carpetas con las flechas y pulse Enter para navegar a la carpeta seleccionada. En la lista de archivos, Enter ejecuta la acción del archivo seleccionado. El filtro de búsqueda, la lista y los botones de navegación tienen nombres accesibles. El editor de tags identifica los campos de título, artistas, álbum, géneros, año, pista, disco y comentario. Los botones de Eventos incluyen nombres accesibles.

Use Tab y Mayús+Tab para mover el foco. En las listas de biblioteca, playlists, programados y encadenadores, use las flechas para seleccionar una fila. El nombre accesible identifica la pista y la información adicional incluye su duración, según el lector de pantalla.

- En la biblioteca, Enter preescucha la pista seleccionada.
- En playlists, programados y encadenadores, Enter abre el editor de la pista o elemento seleccionado.
- En una pestaña enfocada, Enter o Espacio la selecciona. F2 inicia el cambio de nombre.
- En Carts, enfoque un botón y pulse Enter o Espacio para reproducir el audio asignado.
- En RMCast, los campos de conexión tienen nombres accesibles en el idioma de la interfaz.

La compatibilidad completa con lectores de pantalla requiere pruebas adicionales. Para informar una barrera, indique el sistema operativo, lector y versión, idioma, control afectado y pasos para reproducirla. Evite incluir contraseñas o datos privados.

## 4. Playlists

Una playlist reúne pistas de audio y, si RMVoice está disponible, comandos de locución. Se guarda en un archivo **`.rmf`**.

![RadioMaker Playlist](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Playlist.jpg)

### Crear y editar

1. Cree una pestaña **Playlist** con el botón **+**, o abra un `.rmf` existente.
2. Agregue pistas con el botón **+** o arrastrándolas desde File Manager.
3. Reordene las pistas con los controles de subir/bajar. Desactive una pista con su control de habilitación si no quiere incluirla en la reproducción actual.
4. Abra **Editar** desde el menú contextual para cambiar las propiedades de la pista. Puede ajustar volumen, fades, mixado y, para comandos de locución, el tipo de anuncio.
5. Guarde con los botones de la barra de herramientas. Use **Guardar como** para crear otro archivo.

La playlist permite los modos **Una vez**, **Repetir** y **Aleatorio**. Los controles de reproducción incluyen pista anterior, reproducir, reanudar, pausar, detener y pista siguiente. La pausa de una locución RMVoice la detiene; al reanudar, la locución comienza nuevamente.

Los fades y crossfades se configuran desde **Configuración > Fade**. Las locuciones de RMVoice se insertan como comandos, no como archivos de audio ordinarios.

También se pueden importar playlists **M3U/M3U8** y **PLS**, y exportar la lista a esos formatos. Estos formatos externos pueden no conservar todas las propiedades específicas de RadioMaker.

Desde **Edición > Playlists > Generador Automático** se puede crear una playlist a partir de una carpeta y sus opciones. El generador también permite guardar y cargar presets de configuración.

## 5. Programados y Eventos

Una pestaña **Programados** contiene elementos que el Scheduler dispara según los días y horarios configurados. Cada lista se guarda en un archivo **`.rms`** y tiene un switch para activarla o desactivarla. Una lista desactivada no se dispara.

![RadioMaker Programados](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Programados.jpg)
![RadioMaker Eventos](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Events.jpg)

### Tipos de elemento que pueden ser contenidos en un Programado

- **Archivo:** reproduce un archivo de audio suelto.
- **Tanda:** reproduce una tanda `.tnd`.
- **Playlist:** reproduce una playlist `.rmf`.
- **Bloque:** es un grupo que encadena playlists, tandas y archivos en el orden definido para luego reproducirla.

Para programar un elemento, agréguelo a la lista, abra su editor y configure el contenido, los días, la hora, la prioridad y las demás opciones disponibles. Guarde el `.rms` y active la lista cuando quiera que el Scheduler la procese. Use el selector de bus de la pestaña para elegir la salida de Programados.

![RadioMaker Edit Programado](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Programados_Edit.jpg)

El panel **Eventos** muestra los próximos disparos de las listas activas, con su horario y duración; también incluye el estado y el registro del Scheduler.

Los controles de la pestaña Programados permiten iniciar o detener la reproducción de la lista y avanzar, pausar o reanudar elementos. Una programación de prioridad **Alta** puede adelantarse a una playlist manual; al terminar, la playlist continúa desde donde quedó.

## 6. Tandas

Una tanda es una secuencia ordenada de pistas que se reproduce como una unidad. Se edita en una pestaña **Tanda** y se guarda en un archivo **`.tnd`**.

![RadioMaker Tanda](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Tanda.jpg)

1. Cree una tanda o abra un `.tnd` existente.
2. Agregue archivos de audio y ordénelos con los controles de cada pista.
3. Use la casilla de habilitación para incluir o excluir una pista.
4. Ajuste el volumen individual y la espera entre pistas si hace falta.
5. Guarde el archivo y agréguelo a una lista de Programados.

La pestaña de edición de tandas no tiene controles de reproducción. La tanda sale a través del ruteo heredado del Scheduler y no se interrumpe para insertar Encadenadores.

## 7. Encadenadores

Los Encadenadores intercalan audios entre pistas de una playlist o una secuencia del Scheduler. No se aplican a Cart ni a tandas. Se configuran en una pestaña propia y se guardan en un archivo **`.rme`**.

![RadioMaker Encadenador](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Encadenadores.jpg)

1. Cree una pestaña Encadenadores en la columna izquierda o central.
2. Arrastre audios desde File Manager y ordénelos en la lista.
3. Active la pestaña con su switch. Solo puede haber una lista de Encadenadores activa; al activar otra, la anterior se desactiva.
4. Elija reproducción en orden o aleatoria.
5. Configure cada cuántos audios insertar un Encadenador.
6. Decida si el contador se reinicia al cambiar de fuente, por ejemplo al pasar de playlist a Programados.
7. Guarde la configuración en `.rme`.

Los Encadenadores se reproducen sin fades propios y respetan el volumen global. Si los fades están habilitados, se acoplan a las transiciones de los audios de playlist o Scheduler: el fade de salida del audio actual y el fade de entrada del siguiente se aplican según la duración configurada. El ruteo se hereda de la fuente que los inserta.

La pestaña solo configura la lista; no incluye botones de reproducción.

## 8. Carts

Cart es una botonera para disparar audios directamente. Cada botón puede tener un archivo asignado, etiqueta y atajo de teclado. La botonera se guarda como **`.rcb`**.

![RadioMaker Carts](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Carts.jpg)

El número de la esquina superior izquierda identifica cada botón. La numeración empieza en 1 y avanza de izquierda a derecha, fila por fila. Los botones vacíos muestran **+** y no tienen ayuda emergente.

1. Arrastre un archivo desde el **Explorador de archivos** hasta un botón o haga clic derecho y elija **Editar**. Si arrastra otro archivo al mismo botón, reemplazará el audio.
2. Consulte la duración en la esquina inferior izquierda, ahora con letra más grande. Pase el puntero sobre el botón para ver la ruta del archivo.
3. Haga doble clic en el botón para reproducir o detener el audio. También puede seleccionarlo y usar **Reproducir el botón seleccionado**. Use **Detener todos los botones** para detener toda la botonera.
4. Para limpiar un Cart, pulse la **X** de la esquina superior derecha o haga clic derecho y elija **Limpiar botón**. Se quitan la asignación y la etiqueta, y el archivo original se conserva en el disco. Vuelve a aparecer el **+** y desaparece la ayuda emergente.
5. Guarde la botonera como archivo `.rcb` para conservar los cambios.

El menú contextual también permite editar los tags del audio o abrir un proyecto `.rmw` en RMWave. Active o desactive el crossfade entre Carts desde la barra de herramientas o desde **Configuración**. Elija la salida con el selector de bus de la botonera.

Puede mantener más de una botonera abierta en pestañas. Los Carts no reciben inserciones de Encadenadores.

## 9. Spectrum, VU y procesamiento de audio

En el panel central inferior:

- **Spectrum** ofrece vistas de FFT, bandas, waterfall y forma de onda; haga clic en el visualizador para cambiar de modo.
- **Ecualizador** permite ajustar el EQ de RadioMaker para archivos de audio comunes.
- **Log** muestra mensajes de reproducción y del sistema.

![RadioMaker Spectrum Modo 1](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_1.jpg)
![RadioMaker Spectrum Modo 2](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_2.jpg)
![RadioMaker Spectrum Modo 3](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_3.jpg)
![RadioMaker Spectrum Modo 4](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_4.jpg)

El panel superior muestra el audio actual y el siguiente. El mini visualizador y el VU siguen la fuente activa, incluidas las locuciones RMVoice cuando hay un stream disponible.

Haga clic derecho sobre el **VU Meter** del panel superior para cambiar de vista. El menú marca la vista activa y RadioMaker la recuerda al reiniciar.

- **Vista clásica** muestra dos barras, una encima de la otra. Ambas crecen de izquierda a derecha.
- **Vista centrada** muestra ambos canales en una sola fila. Desde el centro, el izquierdo crece hacia la izquierda y el derecho hacia la derecha. Los niveles más altos quedan en los extremos.

En **Configuración → VU Meter → Orientación**, seleccione **Vista centrada** para probarla con los estilos **Console**, **LedSegments** o **Minimal**. La opción **Vertical** se aplica a la vista previa. El panel superior muestra la vista clásica al elegir **Vertical** u **Horizontal**.

Abra **Configuración** para ajustar:

- **Fade:** fades de entrada/salida y crossfade.
- **Silencios:** opciones para detección/recorte de silencios en los casos compatibles.
- **Normalización:** tratamiento de nivel en los casos compatibles.
- **Ducking:** atenuación automática del audio cuando se detecta señal en el micrófono.
- **Buses de salida:** dispositivos y buses disponibles.
- **Ruteo por módulo:** bus para Cart, Playlist, Programados y File Manager.
- **VU Meter:** apariencia y comportamiento del medidor.
- **Plugins de formato:** pestaña **BASS** para los formatos disponibles y pestaña **VST3 de aire** para los efectos de la salida de Aire.
- **Apariencia:** opciones visuales.
- **Datos climáticos:** ajustes asociados a las locuciones del clima.
- **Comportamiento:** políticas de coexistencia entre módulos cuando dos fuentes quieren usar recursos de reproducción al mismo tiempo.

Los cambios de configuración se aplican en vivo cuando corresponda. La configuración de buses se guarda desde su sección.

### Efectos VST3 en Aire

RadioMaker acepta plugins **VST3** con entrada y salida estéreo, compilados para
el sistema y la arquitectura de RadioMaker. Si un fabricante distribuye el mismo
efecto en VST2 y VST3, elija la versión VST3.

1. Abra **Configuración → Plugins de formato → VST3 de aire**. El panel muestra la carpeta de plugins dentro de los datos de usuario de RadioMaker (`RadioMaker/Plugins/VST3`).
2. Copie allí el archivo o la carpeta completa `.vst3`. RadioMaker verifica los plugins al arrancar. Si ya está abierto, pulse **Volver a escanear**.
3. Elija un plugin y pulse **Agregar a la cadena**. Puede agregar hasta ocho efectos y ordenarlos con **Subir** y **Bajar**. La señal pasa por ellos de arriba hacia abajo.
4. Pulse **Guardar y aplicar**. RadioMaker restaura esa cadena en los siguientes arranques. Para preparar un efecto que todavía no está en Aire, selecciónelo, abra **Parámetros…** y pulse **Guardar parámetros** antes de aplicar la cadena.
5. Durante la reproducción, abra el menú **VST3** junto al indicador de Aire y elija un efecto. RadioMaker abre el editor del plugin si es compatible. También ofrece sus propios controles para los parámetros que publica el efecto. Los ajustes se escuchan mientras edita y se guardan al cerrar el editor.

Elija el **Bus de AIRE** en **Configuración → Ruteo por módulo**. La cadena
recibe toda la mezcla estéreo que RadioMaker envía al dispositivo físico de ese
bus. Incluye otros buses que usen la misma salida. Seleccione el
dispositivo por nombre en esos buses para compartir el procesamiento. La salida
**Sistema predeterminado** puede tener su propia mezcla.

Para comparar con el audio original, marque **Bypass de cadena** y pulse
**Guardar y aplicar**. Para retirar la cadena del dispositivo, quite todos los
efectos y vuelva a guardar. Con la cadena conectada, el audio tiene alrededor de
100 ms de retardo, además de la latencia de los plugins. Si un bloque procesado
no llega a tiempo o falla el proceso auxiliar, RadioMaker sigue enviando el audio
original. En Linux con Wayland directo, puede editar los parámetros desde los
controles de RadioMaker.

### Tags de audio y registro

Use **Edición > Editar tags** o el menú contextual de un archivo para modificar sus metadatos cuando el formato lo permita. Los proyectos `.rmw` se abren en RMWave en vez de tratarse como archivos con tags de audio.

![RadioMaker Tag Editor](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Tags.jpg)

El panel **Log** muestra el registro de reproducción. Desde sus opciones de exportación se puede guardar el registro en uno de los formatos ofrecidos por la aplicación.

### Notas

Use **Archivo > Nuevo > Nota** para abrir un editor de texto plano. Las notas se guardan automáticamente como borrador mientras escribe y se pueden abrir o guardar como archivos **`.txt`**. Si todavía no las guardó en una ruta elegida, el borrador permanece asociado a la pestaña del espacio de trabajo.

## 10. RMVoice: locuciones de hora y clima

RMVoice proporciona los audios y perfiles que RadioMaker usa para anunciar la hora y el clima. Se puede abrir desde **Complementos > RM Voice** o desde las opciones del panel superior.

![RadioMaker RMVOice addon](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Voice_Addon.jpg)

### Configurar un perfil

1. Abra RMVoice y seleccione un perfil de voz.
2. En **Reproducción**, asigne el audio y la tabla correspondientes a horas, minutos, temperatura y humedad.
3. Use **Recargar perfil** para volver a cargar los recursos y **Guardar perfiles** para guardar los cambios.
4. Pruebe la configuración con **Reproducir selección** o con los botones de anuncio rápido.
5. Configure ubicación y actualización del clima desde las opciones de clima.

RadioMaker ofrece botones rápidos para anunciar hora y clima. También se pueden añadir comandos de locución a pistas de playlist y a secuencias compatibles del Scheduler. Si RMVoice no está disponible o el perfil no tiene sus recursos configurados, la locución no podrá reproducirse.

## 11. RMWave: edición y exportación de audio

RMWave es un editor multipista. Se abre desde **Complementos > RM Wave**, desde el menú contextual de algunos archivos o desde botones **Editar en RMWave**.

![RadioMaker RMWave addon](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Wave_Addon.jpg)

### Crear un proyecto

1. Use **Archivo > Nuevo** o el botón de proyecto nuevo.
2. Agregue una pista y coloque clips de audio en la línea de tiempo.
3. Seleccione un clip para editar inicio, offset, duración, ganancia, fade in y fade out.
4. Use los comandos de edición para duplicar, cortar en el cursor, eliminar o normalizar clips.
5. Guarde el proyecto como **`.rmw`**.

El proyecto conserva referencias a los archivos fuente; no mueva ni elimine esos audios si quiere volver a abrirlo correctamente.

### Reproducir, grabar y exportar

- Use **Reproducir**, **Pausa** y **Detener** en la barra de transporte. La barra espaciadora reproduce/pausa.
- Configure el dispositivo desde **Dispositivos**.
- Para grabar, use **Grabar audio** y seleccione la entrada y el destino en el diálogo.
- Puede agregar, administrar e importar marcadores de regiones.
- Use **Exportar mezcla** para renderizar el proyecto completo y **Exportar selección** para renderizar un rango seleccionado.

RMWave puede generar `.rmw` para usarlos como fuente dentro de RadioMaker. La reproducción de esos proyectos en RadioMaker utiliza el motor de RMWave integrado.

Atajos de teclado principales de RMWave:

| Atajo | Acción |
| --- | --- |
| `Ctrl+N` | Nuevo proyecto |
| `Ctrl+O` | Abrir proyecto |
| `Ctrl+S` | Guardar proyecto |
| `Ctrl+E` | Exportar mezcla |
| `Ctrl+Shift+E` | Exportar selección |
| `Ctrl+D` | Duplicar clip seleccionado |
| `Ctrl+B` | Cortar clip en el cursor |
| `Ctrl+R` | Abrir grabación de audio |
| `Espacio` | Reproducir o pausar |
| `Delete` | Eliminar clip o rango seleccionado |

## 12. RMCast: transmisión

![RadioMaker RMCast addon](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Cast_Addon.jpg)

### Elegir la fuente de audio

- **Desde RadioMaker**, abra **Complementos > RMCast**. Se transmite la mezcla del dispositivo de **Aire** después de aplicar los efectos. Si la preescucha u otro bus comparte ese dispositivo, también se escuchará en la transmisión.
- **Como aplicación independiente**, ejecute `RMCast.exe` en Windows o `RMCast` en Linux o macOS. Seleccione la entrada de audio del sistema que desea transmitir.

### Configurar el servidor e iniciar la transmisión

1. Elija **Icecast** o **SHOUTcast 2**. Ingrese el nombre del servidor o su dirección IP, sin `http://` ni `https://`, y el puerto de origen indicado por su proveedor.
2. Para **Icecast**, indique el punto de montaje, por ejemplo `/live.mp3`. Para **SHOUTcast 2**, ingrese el ID de transmisión asignado por el servidor, por ejemplo `1`.
3. Ingrese la contraseña de origen y, si corresponde, el usuario. Indique el nombre de la emisora y elija una tasa de bits MP3 admitida por el servidor, por ejemplo **128 kbps**.
4. Pulse **Conectar**. Reproduzca audio y compruebe que el medidor VU de RMCast muestre actividad. Para confirmar qué recibe la audiencia, abra la URL de escucha en otro dispositivo.

> Esta versión envía el audio y las credenciales al servidor sin cifrado TLS. Consulte con su proveedor qué puerto admite este tipo de conexión.

### Supervisar y detener la transmisión

Al abrir RMCast desde RadioMaker, el indicador de la barra principal se pone **verde** durante la transmisión y **rojo** si ocurre un error o se está intentando restablecer la conexión. El **gris** indica que no hay transmisión activa. Pase el puntero sobre el indicador para consultar el estado exacto.

Si la conexión se interrumpe, RMCast intenta restablecerla automáticamente. Pulse **Desconectar** para detener el envío y cancelar los reintentos.

Puede cambiar el idioma y el tema en la parte superior de la ventana. RMCast guarda las preferencias entre sesiones. Al volver a abrirlo, deberá ingresar de nuevo la contraseña.

### Consultar la audiencia

El panel derecho muestra los oyentes actuales, el pico observado durante la sesión, la capacidad que informa el servidor y el tiempo efectivo de transmisión. La barra indica el porcentaje de ocupación cuando hay un límite conocido.

RMCast consulta las estadísticas públicas del servidor cada 15 segundos para el punto de montaje o ID seleccionado. **0** significa que el servidor informó cero conexiones. **—** indica que el dato no está disponible. Si el proveedor restringe las estadísticas o las publica en otro puerto, la transmisión puede continuar sin mostrar audiencia.

En RadioMaker, el número junto a Icecast o SHOUTcast indica los oyentes actuales. Pase el puntero sobre el indicador para ver los demás datos. Durante una reconexión automática se conserva el pico y se pausa el contador de tiempo. Al desconectar se reinician ambos.

## 13. Emergencia

El control de emergencia se configura desde **Configuración > Emergencia**. Configure la fuente o playlist prevista y sus opciones antes de utilizarlo al aire. El botón de emergencia inicia el modo configurado; el banner superior indica que está activo y ofrece **Detener emergencia**.

Realice una prueba controlada fuera del aire para verificar la fuente, el volumen y el bus antes de depender de esta función en una situación real.

![RadioMaker Emergencia Activada](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Emergency.jpg)

## 14. Formatos de RadioMaker

| Extensión | Contenido |
| --- | --- |
| `.rmf` | Playlist |
| `.rms` | Lista de Programados |
| `.tnd` | Tanda |
| `.rme` | Lista de Encadenadores |
| `.rcb` | Botonera Cart |
| `.rmw` | Proyecto multipista de RMWave |
| `.txt` | Nota de texto plano |

El generador de playlists utiliza presets **`.rpg`**; estos guardan opciones del generador y no son playlists.

Los formatos nativos de RadioMaker guardan configuración y rutas de medios. Para trasladar proyectos a otra computadora, copie también los archivos de audio referenciados o asegúrese de que estén disponibles en las mismas rutas.

## 15. Solución de problemas

### No se escucha audio

1. Compruebe que el dispositivo esté disponible en **Buses de salida**.
2. Revise el bus asignado al módulo que reproduce el audio.
3. Compruebe el volumen global y el volumen del elemento.
4. Verifique que el archivo exista y que el formato esté soportado por los plugins disponibles.

### Una locución no suena

1. Compruebe que RMVoice esté disponible desde el panel o el menú Complementos.
2. Revise que exista un perfil seleccionado y que sus audios y tablas estén configurados.
3. Compruebe ubicación y datos climáticos para los anuncios de clima.
4. Pruebe un anuncio manual desde RMVoice.

### Un VST3 no aparece o no se escucha

Si el panel indica que falta el puente VST3, los controles quedan deshabilitados.
Para habilitarlos, restaure el puente de su plataforma junto al ejecutable de
RadioMaker y reinicie la aplicación. La reproducción normal sigue disponible.

1. Compruebe que el plugin sea VST3 estéreo para su plataforma y que el archivo o la carpeta `.vst3` esté completo. Pulse **Volver a escanear** y consulte el recuento de rechazados.
2. Verifique que el efecto esté en la cadena aplicada y que **Bypass de cadena** esté desactivado. Pruebe con audio que salga por el dispositivo de Aire.
3. Si el panel indica que el proceso VST3 se detuvo, pulse **Guardar y aplicar** para reintentar y consulte el **Log** para ver el error.

### Un proyecto no encuentra sus audios

Los proyectos guardan rutas a medios externos. Restaure los audios a su ubicación original o vuelva a asignar los archivos faltantes desde el editor correspondiente.

### El audio sale por otro dispositivo

Revise **Configuración > Ruteo por módulo** y el selector de bus de la pestaña. Recuerde que Tandas y Encadenadores heredan el ruteo de Programados o de la playlist que los reproduce.

## 16. Glosario

- **Bus de salida:** ruta de audio asociada a un dispositivo de reproducción.
- **Playlist:** secuencia de pistas que puede ejecutarse manualmente.
- **Programado/Scheduler:** reproducción automatizada por día y horario.
- **Tanda:** secuencia de audios que se reproduce como unidad.
- **Cart:** botón de disparo directo de audio.
- **Encadenador:** audio insertado entre pistas de playlists o Programados.
- **Mixado:** audio o locución asociado a una pista de playlist según su configuración.
- **Fade/Crossfade:** transición gradual entre audios.

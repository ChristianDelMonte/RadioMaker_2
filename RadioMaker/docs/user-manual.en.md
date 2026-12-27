# RadioMaker User Manual

> User manual for RadioMaker and its RMVoice, RMWave, and RMCast add-ons. The interface and features may change between releases.

[Versión en español](manual-usuario.md) · **English**

## 1. What is RadioMaker?

RadioMaker is the main automation and playback application. It lets you organize audio into playlists, Cart boards, sequences, and scheduled lists. It also includes the File Manager, output-bus controls, and audio tools.

![RadioMaker Main UI](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/Radiomaker_UI.jpg)

The add-ons included in the package extend its features:

- **RMVoice** manages voice profiles and creates time and weather announcements.
- **RMWave** edits multitrack `.rmw` projects and exports mixes.
- **RMCast** streams audio to an Icecast or SHOUTcast 2 server. [See setup](#12-rmcast-streaming).

## 2. Getting started

RadioMaker and all three add-ons support **English**, **Español**, and **Português (Brasil)**. RadioMaker asks once before the splash screen. Closing the picker selects the system language when supported and English otherwise. To switch later, go to **Settings → Interface language**.

Each add-on remembers its own language.

- **RMVoice** starts in the system language. Use the selector next to the theme button above the voice profiles.
- **RMWave** starts in the system language. Open **Language** and choose **Português (Brasil)**, **English**, or **Español**.
- **RMCast** uses RadioMaker’s language when opened from **Add-ons** and the system language when run separately. The language you choose at the top of the RMCast window takes precedence on subsequent launches.

The welcome presentation plays once per user profile. With Portuguese selected, the welcome recording and the default RMVoice time and weather announcements play in Spanish. Custom profiles use their own recordings.

### 2.1 Check the audio output

1. Open **Settings** from the gear icon in the main window.
2. Open **Output Buses** and configure the available audio devices.
3. Under **Module Routing**, assign a bus to each module that has a selector: Cart, Playlist, Scheduled, and File Manager.
4. Check the current bus in RadioMaker's bottom bar.

Sequences and Chainers do not have their own bus selector. They inherit routing from the Scheduler (Scheduled) or the playlist that is playing them. Overall volume is controlled from the top panel.

![RadioMaker Output Buses](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Config_Buses.jpg)
![RadioMaker Module Routing](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Config_Ruteo.jpg)
![RadioMaker Policy Settings](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Config_Policy.jpg)

### 2.2 Get familiar with the main window

The window is organized into these areas:

- **Top bar:** File, Edit, Playlists, Settings, Add-ons, and Help menus, plus the on-air indicator and theme selector. The **VST3** button appears when an on-air chain is loaded.
- **Top information panel:** current and next content, time, clock, volume control, voice announcements, Ducking, and Emergency access.
- **Left column:** Events and work tabs such as Scheduled, Sequences, Playlists, Chainers, and Notes.
- **Center column:** Cart boards and work tabs. Spectrum, Equalizer, and Log are at the bottom.
- **Right column:** File Manager and favorite folders.
- **Bottom bar:** playback status, messages, tips, and selected bus.

The exact contents of each column may vary depending on the open tabs.

### 2.3 Work tabs

- Use the **+** button on a tab bar to create a tab type available in that column.
- Double-click a tab name to rename it.
- Use **X** to close tabs that can be closed.
- Drag files from File Manager to a compatible tab to add them.
- Each editor has its own controls for creating, opening, and saving files in the corresponding formats.

RadioMaker saves the workspace so it can restore the tabs and layout at the next startup. Audio files used by playlists, sequences, and other projects remain at their original locations; make sure those paths stay available.

## 3. File Manager and favorite folders

File Manager lets you browse folders, filter by type, search by name, and preview files. The preview bus is configured separately from module routing.

![RadioMaker File Manager](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_FileManager.jpg)

To work with a file:

1. Browse to the folder or use the shortcuts for your personal folder, Desktop, and parent folder.
2. Select the desired filter and enter part of the name in the search field.
3. Preview the audio. Stop it with the corresponding button.
4. Drag the file to a playlist, sequence, Cart, or another compatible tab.

Depending on the file type, the context menu lets you edit tags, open a project in RMWave, or load a native project into a tab. You can also add folders to Favorites and open them from their dedicated tabs.

### Audio library

Open **+ > Library** in the left, center or right panel. In the lower center panel, select **Library** next to Log. RadioMaker creates a default library. To organize another station, click **+** inside the library, enter a name and select **Create**. Each tab remembers its selection. Tabs displaying the same library share their tracks.

1. Use the folder button to select folders, including their subfolders. You can also add individual files or drag them from File Manager.
2. Search by title, artist, album, genre or path. Use the arrows to browse results in pages of 200 tracks.
3. Check the output bus before listening. The library shares the File Manager preview bus and playback controls. Double-click a track or select it and press Play.
4. Drag audio to a destination such as a playlist or a Cart.
5. Click **Refresh** to rescan selected locations. Cancelling keeps batches already saved. Missing files remain in the catalog.

The local database `RadioMaker/Database/RadioMaker.db` is in the user’s application data directory. Importing stores paths and metadata. Audio files stay in their original location.

#### Categories and colors

1. Open **Manage categories** with the folder and gear button. Enter a name, choose **Top-level category** or a parent category, and pick a color from the palette or enter a value such as `#3182F6`. Click **Save**. Click **New category** to create another one, or select an existing entry to edit it.
2. Select one or more tracks on the current page. Click the tags button or right-click and choose **Assign categories**. Check the categories you want and save. A partial check means only some tracks have that category. Leave it unchanged to keep each track’s assignment.
3. Combine the category filter with a text search. A parent category includes its subcategories. Choose **Uncategorized** to find tracks awaiting classification. Each row shows up to three color markers. Hover over them to see all assigned names.

Each library keeps its own assignments when files are rescanned. Categories leave audio tags and genre unchanged. Move or delete subcategories before removing a parent. Confirming deletion removes that category’s assignments and keeps the audio files.

### Keyboard navigation and screen readers

The [Brazilian Portuguese guide](guia-acessibilidade.pt-BR.md) also covers VoiceOver testing.

- F10 opens the first menu.
- Ctrl+Shift+P (Cmd+Shift+P on Mac) focuses a playlist. Repeat to cycle through open playlists without starting audio.
- Ctrl+Shift+Enter (Cmd+Shift+Enter on Mac) plays the playlist chosen with that shortcut. Ctrl+Shift+X (Cmd+Shift+X on Mac) stops it.
- Ctrl+Shift+C (Cmd+Shift+C on Mac) opens RMCast.
- On a focused tab, Left/Right move between tabs and Home/End select the first/last.

Focus the global volume and use arrows for small adjustments, Page Up/Down for larger steps and Home/End for the limits. Status messages request polite screen reader announcements. Actual announcements depend on the reader and operating system.

Use the playlist toolbar's **Add files** button to add multiple files without dragging. In RMWave, Tab can focus clips and select the focused clip. On a focused knob, arrow keys adjust the value, Page Up and Page Down make larger changes, and Home and End select the limits.

In Settings, the reviewed language, behavior and bus controls have accessible names. RMVoice labels file paths and browse buttons. RMWave labels transport, playback position and clip editing fields. Custom graphical controls still require testing with actual screen readers.

In File Manager, use arrow keys to browse folders and Enter to navigate to the selected folder. In the file list, Enter activates the selected file. The search filter, list and navigation buttons have accessible names. The tag editor labels title, artists, album, genres, year, track, disc and comment fields. Events buttons have accessible names.

Use Tab and Shift+Tab to move focus. In library, playlist, scheduled and chainer lists, use the arrow keys to select a row. The accessible name identifies the track and additional information includes its duration, depending on the screen reader.

- In the library, Enter previews the selected track.
- In playlists, scheduled items and chainers, Enter opens the selected item's editor.
- On a focused tab, Enter or Space selects it. F2 starts renaming.
- In Carts, focus a button and press Enter or Space to trigger its assigned audio.
- RMCast connection fields have accessible names in the interface language.

Full screen reader compatibility requires further testing. To report a barrier, include the operating system, screen reader and version, interface language, affected control and steps to reproduce. Avoid sharing passwords or private data.

## 4. Playlists

A playlist contains audio tracks and, when RMVoice is available, voice-announcement commands. It is saved as a **`.rmf`** file.

![RadioMaker Playlist](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Playlist.jpg)

### Create and edit

1. Create a **Playlist** tab with **+**, or open an existing `.rmf` file.
2. Add tracks with **+** or by dragging them from File Manager.
3. Reorder tracks with the move-up/move-down controls. Disable a track with its enable control if you do not want it included in the current playback.
4. Choose **Edit** from the context menu to change track properties. You can adjust volume, fades, mixing, and the announcement type for voice commands.
5. Save with the toolbar buttons. Use **Save As** to create another file.

Playlists support **Once**, **Repeat**, and **Shuffle** modes. Playback controls include previous track, play, resume, pause, stop, and next track. Pausing an RMVoice announcement stops it; when resumed, the announcement starts again from the beginning.

Fades and crossfades are configured under **Settings > Fade**. RMVoice announcements are inserted as commands, not as ordinary audio files.

You can also import **M3U/M3U8** and **PLS** playlists and export a list to these formats. These external formats may not preserve all RadioMaker-specific properties.

Use **Edit > Playlists > Automatic Generator** to create a playlist from a folder and its options. The generator also lets you save and load configuration presets.

## 5. Scheduled and Events

A **Scheduled** tab contains items that the Scheduler triggers according to configured days and times. Each list is saved as a **`.rms`** file and has a switch to enable or disable it. A disabled list will not trigger.

![RadioMaker Scheduled](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Programados.jpg)
![RadioMaker Events](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Events.jpg)

### Item types that can be scheduled

- **File:** plays a single audio file.
- **Sequence:** plays a `.tnd` sequence.
- **Playlist:** plays a `.rmf` playlist.
- **Block:** a group that chains playlists, sequences, and files in the order you define, then plays them.

To schedule an item, add it to the list, open its editor, and configure the content, days, time, priority, and other available options. Save the `.rms` file and enable the list when you want the Scheduler to process it. Use the tab's bus selector to choose the Scheduled output.

![RadioMaker Scheduled Item Editor](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Programados_Edit.jpg)

The **Events** panel shows upcoming triggers from enabled lists, including their times and durations. It also shows Scheduler status and logs.

Scheduled tab controls let you start or stop list playback and move between, pause, or resume items. A **High** priority scheduled item can take precedence over a manually playing playlist; when it finishes, the playlist continues from where it stopped.

## 6. Sequences

A sequence is an ordered set of tracks that plays as a unit. Edit it in a **Sequence** tab and save it as a **`.tnd`** file.

![RadioMaker Sequence](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Tanda.jpg)

1. Create a sequence or open an existing `.tnd` file.
2. Add audio files and order them with each track's controls.
3. Use the enable checkbox to include or exclude a track.
4. Adjust individual volume and the delay between tracks if needed.
5. Save the file and add it to a Scheduled list.

The sequence editor has no playback controls. A sequence uses routing inherited from the Scheduler and is not interrupted to insert Chainers.

## 7. Chainers

Chainers insert audio between tracks in a playlist or a Scheduler sequence. They do not apply to Cart or sequences. Configure them in their own tab and save them in a **`.rme`** file.

![RadioMaker Chainer](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Encadenadores.jpg)

1. Create a Chainers tab in the left or center column.
2. Drag audio from File Manager and order it in the list.
3. Enable the tab with its switch. Only one Chainer list can be active; enabling another disables the previous one.
4. Choose sequential or random playback.
5. Set how many audio tracks play between Chainers.
6. Choose whether the counter resets when the source changes, for example when switching from a playlist to Scheduled playback.
7. Save the configuration as `.rme`.

Chainers play without their own fades and respect global volume. When fades are enabled, they fit into playlist or Scheduler transitions: the current audio fades out and the next track fades in according to the configured duration. Routing is inherited from the source that inserts them.

The tab only configures the list; it has no playback buttons.

## 8. Carts

Cart is a soundboard for triggering audio directly. Each button can have an assigned file, label, and keyboard shortcut. The board is saved as **`.rcb`**.

![RadioMaker Carts](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Carts.jpg)

The number in the upper-left corner identifies the button. Numbers start at 1 and increase from left to right, row by row. Empty carts show **+** and have no tooltip.

1. Drag a file from **File Manager** onto a button, or right-click and choose **Edit**. Dropping another file on the same button replaces its audio.
2. Check the duration in the lower-left corner. It now uses larger text. Hover over the button to see the file path.
3. Double-click the button to play or stop its audio. You can also select it and choose **Play selected cart**. Use **Stop all carts** to stop the entire board.
4. To clear a cart, click **X** in the upper-right corner or right-click and choose **Clear cart**. This removes the audio assignment and label, leaving the original file on disk. The **+** returns and the tooltip disappears.
5. Save the board as a `.rcb` file to keep your changes.

The context menu also lets you edit audio tags or open an assigned `.rmw` project in RMWave. Use the toolbar or **Settings** to toggle crossfade between carts. Choose the output with the board’s bus selector.

You can keep more than one Cart board open in tabs. Chainers are not inserted into Cart playback.

## 9. Spectrum, VU, and audio processing

In the lower center panel:

- **Spectrum** offers FFT, bands, waterfall, and waveform views. Click the visualizer to change modes.
- **Equalizer** adjusts RadioMaker's EQ for common audio files.
- **Log** displays playback and system messages.

![RadioMaker Spectrum Mode 1](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_1.jpg)
![RadioMaker Spectrum Mode 2](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_2.jpg)
![RadioMaker Spectrum Mode 3](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_3.jpg)
![RadioMaker Spectrum Mode 4](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Spectrum_4.jpg)

The top panel shows the current and next audio. The mini visualizer and VU meter follow the active source, including RMVoice announcements when a stream is available.

Right-click the **VU meter** in the top panel to select a view. A check mark identifies the active view. RadioMaker remembers it between sessions.

- **Classic view** shows two rows. Both channels grow from left to right.
- **Centered view** shows both channels on one row. From the center, the left channel grows to the left and the right channel to the right. The loudest levels are at the outer edges.

Under **Settings → VU meter → Orientation**, select **Centered view** to preview it with **Console**, **LedSegments**, or **Minimal**. The **Vertical** option applies to the preview. The top panel uses the classic view when you select **Vertical** or **Horizontal**.

Open **Settings** to adjust:

- **Fade:** fade-in/out and crossfade.
- **Silence:** silence detection/trimming options where supported.
- **Normalization:** level processing where supported.
- **Ducking:** automatic audio attenuation when microphone signal is detected.
- **Output Buses:** available devices and buses.
- **Module Routing:** buses for Cart, Playlist, Scheduled, and File Manager.
- **VU Meter:** meter appearance and behavior.
- **Format plugins:** the **BASS** tab lists available audio formats, and the **On-air VST3** tab manages effects for the on-air output.
- **Appearance:** visual options.
- **Weather Data:** settings associated with weather announcements.
- **Behavior:** coexistence policies for situations where two sources compete for playback resources.

Settings take effect immediately where applicable. Bus configuration is saved from its section.

### On-air VST3 effects

RadioMaker accepts **VST3** effects with stereo input and output, built for
RadioMaker's operating system and architecture. If a vendor distributes the same
effect in VST2 and VST3, choose the VST3 version.

1. Open **Settings → Format plugins → On-air VST3**. The panel shows the plugin folder within RadioMaker's user data directory (`RadioMaker/Plugins/VST3`).
2. Copy the complete `.vst3` file or bundle there. RadioMaker checks plugins at startup. If it's already open, click **Scan again**.
3. Select a plugin and click **Add to chain**. Add up to eight effects and arrange them with **Move up** and **Move down**. The signal runs through them from top to bottom.
4. Click **Save and apply**. RadioMaker restores this chain at future launches. To prepare an effect that is still off air, select it, open **Parameters…**, and click **Save parameters** before applying the chain.
5. During playback, open the **VST3** menu next to the on-air indicator and choose an effect. RadioMaker opens the plugin's editor when compatible. It also provides controls for the parameters the effect exposes. Adjustments take effect while you edit and are saved when you close the editor.

Select the **ON-AIR bus** under **Settings → Module routing**. The chain receives
the full stereo mix that RadioMaker sends to that bus's physical device,
including other buses that use the same output. Select the
device by name on those buses to share processing. The **System default**
output can have its own mix.

To compare with the original audio, enable **Chain bypass** and click
**Save and apply**. To remove the chain from the device, remove all effects and
save again. An attached chain adds about 100 ms of delay, plus any plugin
latency. If a processed block misses its deadline or the worker process fails,
RadioMaker keeps sending the original audio. On Linux with native Wayland, you
can edit parameters using RadioMaker's controls.

### Audio tags and logging

Use **Edit > Edit Tags** or a file's context menu to change metadata when the format allows it. `.rmw` projects open in RMWave rather than being treated as audio files with tags.

![RadioMaker Tag Editor](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Tags.jpg)

The **Log** panel displays playback records. Its export options let you save the log in one of the formats offered by the application.

### Notes

Use **File > New > Note** to open a plain-text editor. Notes are automatically saved as drafts while you type and can be opened or saved as **`.txt`** files. Until you save to a chosen location, the draft remains associated with the workspace tab.

## 10. RMVoice: time and weather announcements

RMVoice provides the audio and profiles RadioMaker uses to announce the time and weather. Open it from **Add-ons > RM Voice** or from the options in the top panel.

![RadioMaker RMVoice add-on](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Voice_Addon.jpg)

### Configure a profile

1. Open RMVoice and select a voice profile.
2. Under **Playback**, assign the audio and corresponding tables for hours, minutes, temperature, and humidity.
3. Use **Reload Profile** to reload the resources and **Save Profiles** to save changes.
4. Test the setup with **Play Selection** or the quick-announcement buttons.
5. Configure the location and weather updates in the weather options.

RadioMaker provides quick buttons to announce the time and weather. Voice commands can also be added to playlist tracks and compatible Scheduler sequences. If RMVoice is unavailable or the profile does not have its resources configured, the announcement cannot play.

## 11. RMWave: audio editing and export

RMWave is a multitrack editor. Open it from **Add-ons > RM Wave**, a file's context menu, or an **Edit in RMWave** button.

![RadioMaker RMWave add-on](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Wave_Addon.jpg)

### Create a project

1. Choose **File > New** or the new-project button.
2. Add a track and place audio clips on the timeline.
3. Select a clip to edit its start, offset, duration, gain, fade-in, and fade-out.
4. Use editing commands to duplicate, split at the playhead, delete, or normalize clips.
5. Save the project as **`.rmw`**.

The project retains references to source files; do not move or delete those audio files if you want to reopen it correctly.

### Play, record, and export

- Use **Play**, **Pause**, and **Stop** on the transport bar. The space bar toggles play/pause.
- Configure the device under **Devices**.
- To record, choose **Record Audio** and select the input and destination in the dialog.
- You can add, manage, and import region markers.
- Use **Export Mix** to render the full project and **Export Selection** to render a selected range.

RMWave can create `.rmw` files for use as sources in RadioMaker. RadioMaker plays these projects with the integrated RMWave engine.

Main RMWave keyboard shortcuts:

| Shortcut | Action |
| --- | --- |
| `Ctrl+N` | New project |
| `Ctrl+O` | Open project |
| `Ctrl+S` | Save project |
| `Ctrl+E` | Export mix |
| `Ctrl+Shift+E` | Export selection |
| `Ctrl+D` | Duplicate selected clip |
| `Ctrl+B` | Split clip at playhead |
| `Ctrl+R` | Open audio recording |
| `Space` | Play or pause |
| `Delete` | Delete selected clip or range |

## 12. RMCast: streaming

![RadioMaker RMCast addon](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Cast_Addon.jpg)

### Choose the audio source

- **From RadioMaker**, open **Add-ons > RMCast**. RMCast streams the **Air** device mix after effects. If the preview bus or any other bus shares that device, listeners will hear it too.
- **As a standalone application**, run `RMCast.exe` on Windows or `RMCast` on Linux or macOS. Select the system audio input you want to stream.

### Set up the server and start streaming

1. Choose **Icecast** or **SHOUTcast 2**. Enter the server hostname or IP address without `http://` or `https://`, then enter the source port provided by your host.
2. For **Icecast**, enter a mount point such as `/live.mp3`. For **SHOUTcast 2**, enter the stream ID assigned by the server, such as `1`.
3. Enter the source password and, if required, the username. Enter the station name and choose an MP3 bitrate supported by the server, such as **128 kbps**.
4. Click **Connect**. Play audio and check for activity on the RMCast VU meter. To confirm what listeners hear, open the listening URL on another device.

> This version sends audio and credentials to the server without TLS encryption. Ask your provider which source port supports this connection type.

### Monitor and stop the stream

When you open RMCast from RadioMaker, the indicator on the main toolbar turns **green** while streaming and **red** if an error occurs or RMCast is trying to reconnect. **Gray** means there is no active stream. Hover over the indicator for the exact status.

If the connection drops, RMCast automatically tries to reconnect. Click **Disconnect** to stop streaming and cancel further attempts.

You can change the language and theme at the top of the window. RMCast saves your preferences between sessions. You will need to enter the password again when you reopen it.

### Check your audience

The right panel shows current listeners, the highest count observed during the session, the capacity reported by the server, and time spent streaming. The bar shows the percentage of capacity in use when a limit is available.

RMCast checks public server statistics every 15 seconds for the selected mount point or stream ID. **0** means the server reported zero connections. **—** means the figure is unavailable. If your provider restricts statistics or publishes them on a different port, streaming can continue without audience data.

In RadioMaker, the number next to Icecast or SHOUTcast shows current listeners. Hover over the indicator for more details. During automatic reconnection, the session peak is retained and the timer pauses. Disconnecting resets both.

## 13. Emergency

Configure Emergency under **Settings > Emergency**. Set up the intended source or playlist and its options before using it on air. The Emergency button starts the configured mode; the top banner indicates that it is active and offers **Stop Emergency**.

Run a controlled test off air to verify the source, volume, and bus before relying on this feature in a real situation.

![RadioMaker Emergency Active](https://github.com/ChristianDelMonte/RadioMaker_2/blob/main/imagenes/RM_Emergency.jpg)

## 14. RadioMaker file formats

| Extension | Contents |
| --- | --- |
| `.rmf` | Playlist |
| `.rms` | Scheduled list |
| `.tnd` | Sequence |
| `.rme` | Chainer list |
| `.rcb` | Cart Board |
| `.rmw` | RMWave multitrack project |
| `.txt` | Plain-text note |

The playlist generator uses **`.rpg`** presets; these store generator options and are not playlists.

RadioMaker native formats store configuration and media paths. To move projects to another computer, also copy the referenced audio files or make sure they are available at the same paths.

## 15. Troubleshooting

### There is no audio

1. Check that the device is available under **Output Buses**.
2. Check the bus assigned to the module playing the audio.
3. Check global volume and the item's volume.
4. Verify that the file exists and its format is supported by the available plugins.

### A voice announcement is silent

1. Check that RMVoice is available from the panel or the **Add-ons** menu.
2. Make sure a profile is selected and its audio and tables are configured.
3. Check the location and weather data for weather announcements.
4. Test an announcement manually in RMVoice.

### A VST3 effect is missing or has no audible effect

If the panel reports a missing VST3 bridge, its controls are disabled. To
enable them, restore your platform's bridge next to the RadioMaker executable
and restart the application. Normal playback remains available.

1. Check that the effect is a stereo VST3 for your platform and that the complete `.vst3` file or bundle is present. Click **Scan again** and check the rejected count.
2. Make sure the effect is in the applied chain and **Chain bypass** is off. Test with audio routed to the on-air device.
3. If the panel reports that the VST3 process stopped, click **Save and apply** to retry and check the **Log** for the error.

### A project cannot find its audio files

Projects store paths to external media. Restore the audio files to their original locations or reassign the missing files in the corresponding editor.

### Audio plays through another device

Check **Settings > Module Routing** and the tab's bus selector. Remember that Sequences and Chainers inherit routing from Scheduled playback or the playlist that plays them.

## 16. Glossary

- **Output bus:** an audio route associated with a playback device.
- **Playlist:** a sequence of tracks that can be played manually.
- **Scheduled/Scheduler:** playback automated by day and time.
- **Sequence:** a set of audio tracks played as one unit.
- **Cart:** a button that directly triggers audio.
- **Chainer:** audio inserted between playlist or Scheduled tracks.
- **Mix:** audio or a voice announcement associated with a playlist track according to its settings.
- **Fade/Crossfade:** a gradual transition between audio items.

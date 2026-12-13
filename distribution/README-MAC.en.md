# RadioMaker — Installing on macOS

[Versión en español](README-MAC.md)

Requires macOS 12 or later. The package includes .NET, RMVoice, RMWave, and RMCast.
The libraries for exporting logs to PDF require macOS 14 or later.

## Install from the DMG

1. Choose `RadioMaker-<version>-mac-arm64.dmg` for Apple Silicon or `RadioMaker-<version>-mac-x64.dmg` for Intel. Check **Apple menu → About This Mac** if you are unsure.
2. Open the DMG, drag **RadioMaker.app** to **Applications**, and eject the disk image.
3. Open **RadioMaker** from **Applications**. The three add-ons are available from RadioMaker’s **Add-ons** menu.

The application is ad-hoc signed. If macOS blocks the first launch because it cannot verify the developer, use **System Settings → Privacy & Security → Open Anyway** to authorize that copy. On macOS 12, look under **System Preferences → Security & Privacy → General**. [Apple Support](https://support.apple.com/en-us/102445)

To update, close RadioMaker and its add-ons, then replace `RadioMaker.app` in Applications. To uninstall, move it to the Trash. Saved settings and projects stored outside the app are preserved.

## Build the DMGs

Run this command from the repository root with PowerShell 7 and the .NET SDK:

```powershell
pwsh -File ./build-mac-installer.ps1
```

On Windows, the command writes both publish directories and TAR.GZ archives to `publish/`. On macOS, it also creates the two DMGs using the Xcode Command Line Tools and the macOS packaging tools. Pass `-RuntimeIdentifier osx-x64` or `-RuntimeIdentifier osx-arm64` to select one target. On macOS, combine that option with `-PublishedDirectory` to package an existing publish output. The VST3 bridge is included when the publication also contains its license notice.

To finish on a Mac after publishing on Windows, open Terminal in the repository root and run the following. The packager reads the version from each publish directory and writes the DMGs to Downloads:

```bash
bash ./distribution/macos/create-dmg.sh osx-x64 ./publish/RadioMaker-mac-x64 "" "$HOME/Downloads"
bash ./distribution/macos/create-dmg.sh osx-arm64 ./publish/RadioMaker-mac-arm64 "" "$HOME/Downloads"
```

## Portable package

If you downloaded the `.tar.gz`, extract it to a local folder. From that folder, run `bash first-run.sh` once, then use `./run.sh` to start RadioMaker.

## Language and playback controls

On first launch, choose **English**, **Español**, or **Português (Brasil)**. If you close the picker, RadioMaker uses the system language when supported and defaults to English otherwise. To change it later, open **Settings → Interface language**. RMVoice, RMWave, and RMCast each save their own language preference. With Portuguese selected, the welcome recording and the default RMVoice announcements play in Spanish.

- **Carts** are numbered from 1, starting at the top left. Drag audio onto a **+** to assign it. The button shows the duration in larger text. Hover over it to see the file path. Click **X** in the upper right or right-click and choose **Clear cart** to remove the assignment. Empty carts have no tooltip.
- Right-click the **VU meter** in the top panel to choose **Classic view** or **Centered view**. In centered view, both channels start in the middle and extend toward their respective edges. RadioMaker remembers the view.

## Troubleshooting

- For audio issues, check the output device under **System Settings → Sound**.
- Logs are available in `~/Library/Application Support/RadioMaker/log/` or `~/.config/RadioMaker/log/`, depending on the environment.
- When reporting a problem, include your architecture, macOS version, and any relevant log messages. [GitHub issues](https://github.com/ChristianDelMonte/RadioMaker_2/issues)

BASS is free for non-commercial use. The [Un4seen](https://www.un4seen.com/) terms apply to commercial use.
